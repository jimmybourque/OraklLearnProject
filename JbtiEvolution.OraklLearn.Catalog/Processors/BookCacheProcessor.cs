using JbtiEvolution.OraklLearn.Catalog.Configuration;
using JbtiEvolution.OraklLearn.Catalog.Services;
using JbtiEvolution.OraklLearn.Core;
using JbtiEvolution.OraklLearn.Types;
using JbtiEvolution.OraklLearn.Types.Models;
using JbtiEvolution.OraklLearn.Types.Tracing;
using Microsoft.Extensions.Options;

namespace JbtiEvolution.OraklLearn.Catalog.Processors
{
    public class BookCacheProcessor(CatalogStorageService catalogStorage, IOptions<CatalogSettings> settings)
        : CacheBase<BookCacheProcessor.MemoryIndexes>(settings)
    {
        public class MemoryIndexes(int bucketSize, int lockingMaxDuration, string eTag)
        {
            public string ETag { get; private set; } = eTag;
            public Guid BID { get; set; }
            public List<BookIndexEntry> Entries { get; private set; } = [];
            public List<BookSearchEntry> SearchEntries { get; private set; } = [];
            public BucketCollection<string, BookIndexEntry> Tags { get; private set; } = new(bucketSize, lockingMaxDuration);
            public BucketCollection<string, BookIndexEntry> TitleWords { get; private set; } = new(bucketSize, lockingMaxDuration);
            public BucketCollection<string, BookIndexEntry> SummaryWords { get; private set; } = new(bucketSize, lockingMaxDuration);
            public BucketCollection<string, BookIndexEntry> ChapterWords { get; private set; } = new(bucketSize, lockingMaxDuration);
        }

        public sealed class BookSearchEntry
        {
            public required BookIndexEntry Entry { get; init; }
            public required string[] TagPhrases { get; init; }
            public required string TitlePhrase { get; init; }
            public required string SummaryPhrase { get; init; }
            public required string[] ChapterPhrases { get; init; }
            public required HashSet<string> TagWords { get; init; }
            public required HashSet<string> TitleWords { get; init; }
            public required HashSet<string> SummaryWords { get; init; }
            public required HashSet<string> ChapterWords { get; init; }
            public required HashSet<string> TagSoundexCodes { get; init; }
            public required HashSet<string> TitleSoundexCodes { get; init; }
            public required HashSet<string> SummarySoundexCodes { get; init; }
            public required HashSet<string> ChapterSoundexCodes { get; init; }
        }

        public BookIndexEntry[] Search(string keywords)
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
                    GuidMatchRank = GetGuidMatchRank(searchEntry.Entry.BID, guidQueryTerms),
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

        public BookIndexEntry[] Snapshot()
        {
            CacheLock.AcquireReaderLock(Settings.BucketLockingMaxDuration);
            try { return Cache?.Entries.ToArray() ?? []; }
            finally { CacheLock.ReleaseReaderLock(); }
        }

        protected override async Task SyncCacheFromStorage()
        {
            LogTracer tracer = new();

            string? eTag = await catalogStorage.ReadETag(tracer, Settings.BookIndexBlobName);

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


            (BookIndex index, eTag) = await catalogStorage.ReadIndex<BookIndex>(tracer, Settings.BookIndexBlobName);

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

        private MemoryIndexes BuildCache(BookIndex index, string eTag)
        {
            MemoryIndexes cache = new(2048, Settings.BucketLockingMaxDuration, eTag);

            index.Items.ForEach(item =>
            {
                cache.Entries.Add(item);
                cache.SearchEntries.Add(BuildSearchEntry(item));

                item.Tags
                    .ForEach(tag =>
                    {
                        string tagPhrase = ToSearchPhrase(tag);

                        if (!string.IsNullOrWhiteSpace(tagPhrase))
                            cache.Tags.Add(tagPhrase, item);

                        GetImportantWords(tag)
                            .ToList()
                            .ForEach(word => cache.Tags.Add(word, item));
                    });

                GetImportantWords(item.Title)
                    .ToList()
                    .ForEach(word => cache.TitleWords.Add(word, item));

                GetImportantWords(item.Summary)
                    .ToList()
                    .ForEach(word => cache.SummaryWords.Add(word, item));

                item.Chapters.ForEach(chapter =>
                {
                    GetImportantWords(chapter)
                        .ToList()
                        .ForEach(word => cache.ChapterWords.Add(word, item));
                });
            });

            return cache;
        }

        private static BookSearchEntry BuildSearchEntry(BookIndexEntry entry)
        {
            string[] tagPhrases = entry.Tags
                .Select(ToSearchPhrase)
                .Where(phrase => !string.IsNullOrWhiteSpace(phrase))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();
            string titlePhrase = ToSearchPhrase(entry.Title);
            string summaryPhrase = ToSearchPhrase(entry.Summary);
            string[] chapterPhrases = entry.Chapters
                .Select(ToSearchPhrase)
                .Where(phrase => !string.IsNullOrWhiteSpace(phrase))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();

            HashSet<string> tagWords = BuildWordSet(entry.Tags);
            HashSet<string> titleWords = BuildWordSet(entry.Title);
            HashSet<string> summaryWords = BuildWordSet(entry.Summary);
            HashSet<string> chapterWords = BuildWordSet(entry.Chapters);

            return new BookSearchEntry
            {
                Entry = entry,
                TagPhrases = tagPhrases,
                TitlePhrase = titlePhrase,
                SummaryPhrase = summaryPhrase,
                ChapterPhrases = chapterPhrases,
                TagWords = tagWords,
                TitleWords = titleWords,
                SummaryWords = summaryWords,
                ChapterWords = chapterWords,
                TagSoundexCodes = BuildSoundexSet(tagWords),
                TitleSoundexCodes = BuildSoundexSet(titleWords),
                SummarySoundexCodes = BuildSoundexSet(summaryWords),
                ChapterSoundexCodes = BuildSoundexSet(chapterWords)
            };
        }

        private static int ScoreEntry(BookSearchEntry searchEntry, string[] queryWords, string[] querySoundexCodes)
        {
            string queryPhrase = string.Join(' ', queryWords);
            int score = 0;

            if (queryWords.Length > 1)
            {
                if (searchEntry.TagPhrases.Any(tag => tag.Contains(queryPhrase, StringComparison.OrdinalIgnoreCase)))
                    score += 12;

                if (searchEntry.TitlePhrase.Contains(queryPhrase, StringComparison.OrdinalIgnoreCase))
                    score += 8;

                if (searchEntry.SummaryPhrase.Contains(queryPhrase, StringComparison.OrdinalIgnoreCase))
                    score += 5;

                if (searchEntry.ChapterPhrases.Any(chapter => chapter.Contains(queryPhrase, StringComparison.OrdinalIgnoreCase)))
                    score += 4;
            }

            foreach (string word in queryWords)
            {
                if (searchEntry.TagWords.Contains(word))
                    score += 5;

                if (searchEntry.TitleWords.Contains(word))
                    score += 4;

                if (searchEntry.SummaryWords.Contains(word))
                    score += 2;

                if (searchEntry.ChapterWords.Contains(word))
                    score += 1;
            }

            foreach (string code in querySoundexCodes)
            {
                if (searchEntry.TagSoundexCodes.Contains(code))
                    score += 2;

                if (searchEntry.TitleSoundexCodes.Contains(code))
                    score += 2;

                if (searchEntry.SummarySoundexCodes.Contains(code))
                    score += 1;

                if (searchEntry.ChapterSoundexCodes.Contains(code))
                    score += 1;
            }

            return score;
        }

        private static int CountMatchedWords(BookSearchEntry searchEntry, string[] queryWords)
        {
            HashSet<string> words = new(searchEntry.TagWords, StringComparer.OrdinalIgnoreCase);

            words.UnionWith(searchEntry.TitleWords);
            words.UnionWith(searchEntry.SummaryWords);
            words.UnionWith(searchEntry.ChapterWords);

            return queryWords.Count(words.Contains);
        }

        private static int CountSoundexMatchedWords(BookSearchEntry searchEntry, string[] querySoundexCodes)
        {
            HashSet<string> soundexCodes = new(searchEntry.TagSoundexCodes, StringComparer.OrdinalIgnoreCase);

            soundexCodes.UnionWith(searchEntry.TitleSoundexCodes);
            soundexCodes.UnionWith(searchEntry.SummarySoundexCodes);
            soundexCodes.UnionWith(searchEntry.ChapterSoundexCodes);

            return querySoundexCodes.Count(soundexCodes.Contains);
        }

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
