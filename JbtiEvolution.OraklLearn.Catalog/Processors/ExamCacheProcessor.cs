using JbtiEvolution.OraklLearn.Catalog.Configuration;
using JbtiEvolution.OraklLearn.Catalog.Services;
using JbtiEvolution.OraklLearn.Core;
using JbtiEvolution.OraklLearn.Types;
using JbtiEvolution.OraklLearn.Types.Models;
using JbtiEvolution.OraklLearn.Types.Tracing;
using Microsoft.Extensions.Options;

namespace JbtiEvolution.OraklLearn.Catalog.Processors
{
    public class ExamCacheProcessor(CatalogStorageService catalogStorage, IOptions<CatalogSettings> settings)
        : CacheBase<ExamCacheProcessor.MemoryIndexes>(settings)
    {
        public class MemoryIndexes(int bucketSize, int lockingMaxDuration, string eTag)
        {
            public string ETag { get; private set; } = eTag;
            public List<ExamIndexEntry> Entries { get; private set; } = [];
            public List<ExamSearchEntry> SearchEntries { get; private set; } = [];
            public BucketCollection<string, ExamIndexEntry> TitleWords { get; private set; } = new(bucketSize, lockingMaxDuration);
        }

        public sealed class ExamSearchEntry
        {
            public required ExamIndexEntry Entry { get; init; }
            public required string TitlePhrase { get; init; }
            public required HashSet<string> TitleWords { get; init; }
            public required HashSet<string> TitleSoundexCodes { get; init; }
        }

        public ExamIndexEntry[] Search(string keywords)
        {
            string[] queryWords = GetSearchWords(keywords);
            string[] querySoundexCodes = GetSoundexCodes(queryWords);
            string[] guidQueryTerms = GetGuidQueryTerms(keywords);

            if (queryWords.Length == 0 && guidQueryTerms.Length == 0)
                return [];

            MemoryIndexes? cache;

            CacheLock.AcquireReaderLock(Settings.BucketLockingMaxDuration);

            try
            {
                cache = Cache;
            }
            finally
            {
                CacheLock.ReleaseReaderLock();
            }

            if (cache == null)
                return [];

            return cache.SearchEntries
                .Select(searchEntry => new
                {
                    searchEntry.Entry,
                    GuidMatchRank = GetGuidMatchRank(searchEntry.Entry.EID, guidQueryTerms),
                    Score = ScoreEntry(searchEntry, queryWords, querySoundexCodes),
                    MatchedWords = CountMatchedWords(searchEntry, queryWords),
                    SoundexMatchedWords = CountSoundexMatchedWords(searchEntry, querySoundexCodes)
                })
                .Where(match => match.Score > 0 || match.GuidMatchRank > 0)
                .OrderByDescending(match => match.GuidMatchRank)
                .ThenByDescending(match => match.Score)
                .ThenByDescending(match => match.MatchedWords)
                .ThenByDescending(match => match.SoundexMatchedWords)
                .ThenByDescending(match => match.Entry.Date)
                .ThenBy(match => match.Entry.Title)
                .Take(10)
                .Select(match => match.Entry)
                .ToArray();
        }

        public ExamIndexEntry[] Snapshot()
        {
            CacheLock.AcquireReaderLock(Settings.BucketLockingMaxDuration);
            try { return Cache?.Entries.ToArray() ?? []; }
            finally { CacheLock.ReleaseReaderLock(); }
        }

        protected override async Task SyncCacheFromStorage()
        {
            LogTracer tracer = new();

            string? eTag = await catalogStorage.ReadETag(tracer, Settings.ExamIndexBlobName);

            if (tracer.HasError)
            {
                Console.WriteLine(JsonTool.From(tracer.Logs.Where(log => log.Severity == Severity.Error).ToList()));
                return;
            }

            if (string.IsNullOrWhiteSpace(eTag))
            {
                Console.WriteLine(CatalogMessages.MissingETag);
                return;
            }

            if (Cache?.ETag?.Equals(eTag) == true)
                return; // No change reported


            (ExamIndex index, eTag) = await catalogStorage.ReadIndex<ExamIndex>(tracer, Settings.ExamIndexBlobName);

            MemoryIndexes newCache = BuildCache(index, eTag);

            CacheLock.AcquireWriterLock(Settings.BucketLockingMaxDuration);

            try
            {
                Cache = newCache;
            }
            finally
            {
                CacheLock.ReleaseWriterLock();
            }
        }

        private MemoryIndexes BuildCache(ExamIndex index, string eTag)
        {
            MemoryIndexes cache = new(2048, Settings.BucketLockingMaxDuration, eTag);

            index.Items.ForEach(item =>
            {
                cache.Entries.Add(item);
                cache.SearchEntries.Add(BuildSearchEntry(item));

                GetImportantWords(item.Title)
                    .ToList()
                    .ForEach(word => cache.TitleWords.Add(word, item));
            });

            return cache;
        }

        private static ExamSearchEntry BuildSearchEntry(ExamIndexEntry entry)
        {
            HashSet<string> titleWords = BuildWordSet(entry.Title);

            return new ExamSearchEntry
            {
                Entry = entry,
                TitlePhrase = ToSearchPhrase(entry.Title),
                TitleWords = titleWords,
                TitleSoundexCodes = BuildSoundexSet(titleWords)
            };
        }

        private static int ScoreEntry(ExamSearchEntry searchEntry, string[] queryWords, string[] querySoundexCodes)
        {
            string queryPhrase = string.Join(' ', queryWords);
            int score = 0;

            if (queryWords.Length > 1
                && searchEntry.TitlePhrase.Contains(queryPhrase, StringComparison.OrdinalIgnoreCase))
            {
                score += 8;
            }

            foreach (string word in queryWords)
            {
                if (searchEntry.TitleWords.Contains(word))
                    score += 4;
            }

            foreach (string code in querySoundexCodes)
            {
                if (searchEntry.TitleSoundexCodes.Contains(code))
                    score += 2;
            }

            return score;
        }

        private static int CountMatchedWords(ExamSearchEntry searchEntry, string[] queryWords) =>
            queryWords.Count(searchEntry.TitleWords.Contains);

        private static int CountSoundexMatchedWords(ExamSearchEntry searchEntry, string[] querySoundexCodes) =>
            querySoundexCodes.Count(searchEntry.TitleSoundexCodes.Contains);

        private static string[] GetGuidQueryTerms(string? keywords) =>
            (keywords ?? string.Empty)
                .Split([' ', '\t', '\r', '\n', ',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(NormalizeGuidTerm)
                .Where(term => term.Length >= 4)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();

        private static int GetGuidMatchRank(Guid guid, string[] queryTerms)
        {
            string normalizedGuid = NormalizeGuidTerm(guid.ToString());

            foreach (string term in queryTerms)
            {
                if (term.Equals(normalizedGuid, StringComparison.OrdinalIgnoreCase))
                    return 3;

                if (term.Length >= 8 && normalizedGuid.StartsWith(term, StringComparison.OrdinalIgnoreCase))
                    return 2;

                if (term.Length >= 8 && normalizedGuid.Contains(term, StringComparison.OrdinalIgnoreCase))
                    return 1;
            }

            return 0;
        }

        private static string NormalizeGuidTerm(string value) =>
            new(value
                .Trim()
                .Where(char.IsLetterOrDigit)
                .Select(char.ToLowerInvariant)
                .ToArray());
    }
}
