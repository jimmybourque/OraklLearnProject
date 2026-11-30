using JbtiEvolution.OraklLearn.Catalog.Configuration;
using Microsoft.Extensions.Options;
using System.Globalization;
using System.Text;

namespace JbtiEvolution.OraklLearn.Catalog.Processors
{
    public abstract class CacheBase<TCache>(IOptions<CatalogSettings> settings)
        where TCache : class
    {
        protected TCache? Cache = null;
        protected readonly ReaderWriterLock CacheLock = new();
        protected readonly CatalogSettings Settings = settings.Value;
        private CancellationTokenSource? _syncCancellation;
        private Task? _syncTask;

        private static readonly HashSet<string> _stopWords = new(StringComparer.OrdinalIgnoreCase)
        {
            "a", "an", "and", "are", "as", "at", "be", "been", "but", "by", "can", "could",
            "did", "do", "does", "for", "from", "had", "has", "have", "he", "her", "here",
            "hers", "him", "his", "how", "however", "i", "if", "in", "into", "is", "it",
            "its", "just", "may", "might", "more", "most", "must", "not", "of", "on", "or",
            "our", "out", "over", "she", "should", "so", "some", "such", "than", "that",
            "the", "their", "them", "then", "there", "these", "they", "this", "those",
            "through", "to", "too", "under", "up", "was", "we", "were", "what", "when",
            "where", "which", "while", "who", "why", "will", "with", "would", "you", "your",
            "au", "aux", "avec", "car", "ce", "ces", "dans", "de", "des", "du", "elle", "elles",
            "en", "est", "et", "etre", "il", "ils", "je", "la", "le", "les", "leur", "leurs",
            "mais", "ne", "ni", "no", "non", "nous", "ou", "par", "pas", "plus", "pour", "que", "qui", "se",
            "ses", "son", "sont", "sur", "un", "une", "vous"
        };

        public Task StartAsync(CancellationToken stoppingToken)
        {
            if (Settings.CacheSyncInterval <= 0)
                throw new InvalidOperationException("CacheSyncInterval must be greater than zero.");

            if (_syncTask is not null)
                return Task.CompletedTask;

            _syncCancellation = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
            _syncTask = SyncLoopAsync(_syncCancellation.Token);
            return Task.CompletedTask;
        }

        public async Task StopAsync(CancellationToken cancellationToken)
        {
            CancellationTokenSource? syncCancellation = _syncCancellation;
            Task? syncTask = _syncTask;

            if (syncCancellation is null || syncTask is null)
                return;

            syncCancellation.Cancel();

            try
            {
                await syncTask.WaitAsync(cancellationToken);
            }
            finally
            {
                syncCancellation.Dispose();
                _syncCancellation = null;
                _syncTask = null;
            }
        }

        private async Task SyncLoopAsync(CancellationToken cancellationToken)
        {
            try
            {
                while (true)
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    try
                    {
                        await SyncCacheFromStorage();
                    }
                    catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                    {
                        break;
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Cache synchronization failed: {ex.Message}");
                    }

                    await Task.Delay(
                        TimeSpan.FromSeconds(Settings.CacheSyncInterval),
                        cancellationToken);
                }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                // Expected during service shutdown.
            }
        }

        protected abstract Task SyncCacheFromStorage();

        protected static string[] GetSearchWords(string? input) =>
            GetImportantWords(input)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();

        protected static string[] GetSoundexCodes(IEnumerable<string> words) =>
            words
                .Select(ToSoundex)
                .Where(code => !string.IsNullOrWhiteSpace(code))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();

        protected static HashSet<string> BuildWordSet(IEnumerable<string>? values)
        {
            HashSet<string> words = new(StringComparer.OrdinalIgnoreCase);

            if (values == null)
                return words;

            foreach (string value in values)
                words.UnionWith(GetImportantWords(value));

            return words;
        }

        protected static HashSet<string> BuildWordSet(string? value) =>
            new(GetImportantWords(value), StringComparer.OrdinalIgnoreCase);

        protected static HashSet<string> BuildSoundexSet(IEnumerable<string> words)
        {
            HashSet<string> codes = new(StringComparer.OrdinalIgnoreCase);

            foreach (string word in words)
            {
                string code = ToSoundex(word);

                if (!string.IsNullOrWhiteSpace(code))
                    codes.Add(code);
            }

            return codes;
        }

        protected static string ToSearchPhrase(string? input) =>
            string.Join(' ', GetImportantWords(input));

        protected static IEnumerable<string> GetImportantWords(string? input)
        {
            if (string.IsNullOrWhiteSpace(input))
                yield break;

            StringBuilder word = new();

            foreach (char c in SimpleText(input))
            {
                if (char.IsLetterOrDigit(c) || c == '#' || c == '+')
                {
                    word.Append(c);
                    continue;
                }

                foreach (string importantWord in FlushImportantWord(word))
                    yield return importantWord;
            }

            foreach (string importantWord in FlushImportantWord(word))
                yield return importantWord;
        }

        private static IEnumerable<string> FlushImportantWord(StringBuilder word)
        {
            if (word.Length == 0)
                yield break;

            string value = word.ToString();

            word.Clear();

            if (!_stopWords.Contains(value))
                yield return value;
        }

        protected static string ToSoundex(string? input)
        {
            string? word = GetImportantWords(input).FirstOrDefault();

            if (string.IsNullOrWhiteSpace(word))
                return "";

            word = NormalizeSoundexWord(word);

            char firstLetter = word[0];
            StringBuilder code = new(4);
            char previousDigit = SoundexDigit(firstLetter);

            code.Append(firstLetter);

            foreach (char c in word.Skip(1))
            {
                char digit = SoundexDigit(c);

                if (digit == '0')
                {
                    previousDigit = digit;
                    continue;
                }

                if (digit != previousDigit)
                    code.Append(digit);

                previousDigit = digit;

                if (code.Length == 4)
                    break;
            }

            while (code.Length < 4)
                code.Append('0');

            return code.ToString();
        }

        private static string NormalizeSoundexWord(string word)
        {
            if (word.Length > 3 && (word.EndsWith('s') || word.EndsWith('x')))
                return word[..^1];

            return word;
        }

        private static char SoundexDigit(char c) =>
            c switch
            {
                'b' or 'f' or 'p' or 'v' => '1',
                'c' or 'g' or 'j' or 'k' or 'q' or 's' or 'x' or 'z' => '2',
                'd' or 't' => '3',
                'l' => '4',
                'm' or 'n' => '5',
                'r' => '6',
                _ => '0'
            };

        /// <summary>
        /// Convert the text to lowercase, without accents, and without special markings.
        /// </summary>
        protected static string SimpleText(string input)
        {
            return new string(input
                .ToLowerInvariant()
                .Normalize(NormalizationForm.FormD)
                .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                .ToArray())
                .Normalize(NormalizationForm.FormC);
        }
    }
}
