using JbtiEvolution.OraklLearn.Catalog.Dto.Models;
using JbtiEvolution.OraklLearn.Types.Models;
using System.Text;
using System.Globalization;
using System.Text.RegularExpressions;

namespace JbtiEvolution.OraklLearn.Catalog.Processors;

/// <summary>Phase 1 catalog search: metadata filters are applied before paging and lexical ranking.</summary>
public sealed class CatalogSearchProcessor(BookCacheProcessor books, ExamCacheProcessor exams)
{
    private const int MaxPageSize = 100;

    public CatalogSearchResponse Search(CatalogSearchRequest request)
    {
        int pageSize = Math.Clamp(request.PageSize <= 0 ? 10 : request.PageSize, 1, MaxPageSize);
        string query = request.Query ?? request.Keywords ?? "";
        int offset = DecodeCursor(request.Cursor);
        HashSet<string> kinds = Set(request.Kinds);
        HashSet<string> languages = Set(request.Languages).Select(CanonicalLanguage).ToHashSet();
        HashSet<string> authors = Set(request.Authors);
        HashSet<string> tags = Set(request.Tags);

        IEnumerable<(CatalogSearchItem Item, DateTime Date, int Score, string Title)> candidates =
            books.Snapshot().Where(b => kinds.Count == 0 || kinds.Contains("book"))
                .Where(b => authors.Count == 0 || authors.Contains(Normalize(b.Author)))
                .Where(b => request.PublishedFrom is null || b.Date >= request.PublishedFrom)
                .Where(b => request.PublishedTo is null || b.Date <= request.PublishedTo)
                .Where(b => request.HasAudio is null || (b.AudioTime.HasValue == request.HasAudio))
                .Where(b => request.MinReadingMinutes is null || b.ReadingTime.TotalMinutes >= request.MinReadingMinutes)
                .Where(b => request.MaxReadingMinutes is null || b.ReadingTime.TotalMinutes <= request.MaxReadingMinutes)
                .Where(b => tags.Count == 0 || b.Tags.Any(t => tags.Contains(Normalize(t))))
                .Select(b => Book(b, query, languages))
            .Concat(exams.Snapshot().Where(e => kinds.Count == 0 || kinds.Contains("exam"))
                .Where(e => request.PublishedFrom is null || e.Date >= request.PublishedFrom)
                .Where(e => request.PublishedTo is null || e.Date <= request.PublishedTo)
                .Where(e => request.MinReadingMinutes is null && request.MaxReadingMinutes is null)
                .Where(e => tags.Count == 0 || e.QuestionTypes.Any(t => tags.Contains(Normalize(t))))
                .Select(e => Exam(e, query, languages)));

        candidates = candidates.Where(x => string.IsNullOrWhiteSpace(query) || x.Score > 0);

        // Apply language last among the search filters, after the lexical and
        // metadata candidate set has been built, but before sorting and paging.
        if (languages.Count > 0)
        {
            candidates = candidates.Where(x => LanguageMatches(languages, x.Item.Value));
        }

        candidates = request.Sort?.ToLowerInvariant() switch
        {
            "newest" => candidates.OrderByDescending(x => x.Date).ThenBy(x => x.Title).ThenBy(x => x.Item.Id),
            "title" => candidates.OrderBy(x => x.Title).ThenBy(x => x.Item.Id),
            "popularity" => candidates.OrderByDescending(x => x.Score).ThenBy(x => x.Title).ThenBy(x => x.Item.Id),
            _ => candidates.OrderByDescending(x => x.Score).ThenByDescending(x => x.Date).ThenBy(x => x.Title).ThenBy(x => x.Item.Id)
        };

        var all = candidates.ToArray();
        var page = all.Skip(offset).Take(pageSize).ToArray();

        return new CatalogSearchResponse
        {
            Items = page.Select(x => x.Item).ToArray(),
            NextCursor = offset + page.Length < all.Length ? EncodeCursor(offset + page.Length) : null,
            ApproximateTotal = all.Length,
            Facets = BuildFacets(all),
            AppliedQuery = request
        };
    }

    private static (CatalogSearchItem Item, DateTime Date, int Score, string Title) Book(BookIndexEntry b, string query, ISet<string> requestedLanguages)
    {
        return Result("book", b.BID, b, b.Date, new SearchFields(
            b.Title,
            b.Summary,
            b.Tags ?? [],
            b.Chapters ?? [],
            b.Language), query, requestedLanguages);
    }

    private static (CatalogSearchItem Item, DateTime Date, int Score, string Title) Exam(ExamIndexEntry e, string query, ISet<string> requestedLanguages)
    {
        return Result("exam", e.EID, e, e.Date, new SearchFields(
            e.Title,
            e.Description,
            e.QuestionTypes ?? [],
            [],
            e.Language), query, requestedLanguages);
    }

    private static (CatalogSearchItem, DateTime, int, string) Result(string kind, Guid id, object value, DateTime date, SearchFields fields, string query, ISet<string> requestedLanguages)
    {
        List<string> reasons = [];
        string title = fields.Title ?? "";

        if (string.IsNullOrWhiteSpace(query))
        {
            AddLanguageReason(reasons, requestedLanguages, fields.Language);
            return (new CatalogSearchItem { Kind = kind, Id = id, Title = title, Value = value, MatchReasons = reasons.ToArray() }, date, 1, title);
        }

        string queryPhrase = Phrase(query);
        HashSet<string> queryTerms = MeaningfulWords(query).ToHashSet(StringComparer.Ordinal);
        string titlePhrase = Phrase(title);
        string[] queryTitleWords = SignificantWords(query).ToArray();
        string[] titleSignificantWords = SignificantWords(title).ToArray();
        string summaryPhrase = Phrase(fields.Summary);
        string[] metadataPhrases = fields.Metadata.Select(Phrase).Where(x => x.Length > 0).ToArray();
        string[] sectionPhrases = fields.Sections.Select(Phrase).Where(x => x.Length > 0).ToArray();

        bool phraseMatch = false;
        int score = 0;
        bool normalizedTitleMatch = titlePhrase.Equals(queryPhrase, StringComparison.Ordinal);
        bool phoneticTitleMatch = !normalizedTitleMatch
            && SoundexPhraseEquals(titleSignificantWords, queryTitleWords);
        if (normalizedTitleMatch)
        {
            score += 1_200;
            phraseMatch = true;
            reasons.Add(CatalogMessages.Match_Title_Exact);
        }
        else if (phoneticTitleMatch)
        {
            score += 1_100;
            phraseMatch = true;
            reasons.Add(CatalogMessages.Match_Title_Similar);
        }
        else if (ContainsPhrase(titlePhrase, queryPhrase))
        {
            score += 450;
            phraseMatch = true;
            reasons.Add(CatalogMessages.Match_Title_Corresponding);
        }

        if (metadataPhrases.Any(x => x.Equals(queryPhrase, StringComparison.Ordinal)))
        {
            score += 600;
            phraseMatch = true;
            reasons.Add(CatalogMessages.Match_Keywords_Exact);
        }
        else if (metadataPhrases.Any(x => ContainsPhrase(x, queryPhrase)))
        {
            score += 240;
            phraseMatch = true;
            reasons.Add(CatalogMessages.Match_Keywords_Corresponding);
        }

        if (ContainsPhrase(summaryPhrase, queryPhrase))
        {
            score += 120;
            phraseMatch = true;
            reasons.Add(CatalogMessages.Match_Resume_Corresponding);
        }

        if (sectionPhrases.Any(x => ContainsPhrase(x, queryPhrase)))
        {
            score += 80;
            phraseMatch = true;
            reasons.Add(CatalogMessages.Match_Chapter_Corresponding);
        }

        HashSet<string> titleWords = WordSet(title);
        HashSet<string> metadataWords = WordSet(fields.Metadata);
        HashSet<string> summaryWords = WordSet(fields.Summary);
        HashSet<string> sectionWords = WordSet(fields.Sections);
        HashSet<string> titleSoundexCodes = SoundexCodes(SignificantWords(title));
        HashSet<string> titleSoundexTerms = queryTerms
            .Where(term => titleSoundexCodes.Contains(ToSoundex(term)))
            .ToHashSet(StringComparer.Ordinal);
        HashSet<string> directTerms = new(metadataWords, StringComparer.Ordinal);
        directTerms.UnionWith(summaryWords);
        directTerms.UnionWith(sectionWords);
        directTerms.UnionWith(titleWords);
        HashSet<string> matchedTerms = queryTerms.Where(directTerms.Contains).ToHashSet(StringComparer.Ordinal);
        matchedTerms.UnionWith(titleSoundexTerms);

        int matchedTermCount = matchedTerms.Count;
        if (!phraseMatch && (queryTerms.Count == 0 || matchedTermCount < MinimumTermMatches(queryTerms.Count)))
            return (new CatalogSearchItem { Kind = kind, Id = id, Title = title, Value = value, MatchReasons = [] }, date, 0, title);

        int titleExactTermMatches = queryTerms.Count(titleWords.Contains);
        int titleSoundexOnlyMatches = titleSoundexTerms.Except(titleWords).Count();
        int metadataTermMatches = queryTerms.Count(metadataWords.Contains);
        int summaryTermMatches = queryTerms.Count(summaryWords.Contains);
        int sectionTermMatches = queryTerms.Count(sectionWords.Contains);

        AddTermReason(reasons, titleExactTermMatches, CatalogMessages.Match_Title_ExactTerm);
        AddTermReason(reasons, titleSoundexOnlyMatches, CatalogMessages.Match_Title_WordsSimilarity);
        AddTermReason(reasons, metadataTermMatches, CatalogMessages.Match_Metadata_ExactTerm);
        AddTermReason(reasons, summaryTermMatches, CatalogMessages.Match_Resume_Terms);
        AddTermReason(reasons, sectionTermMatches, CatalogMessages.Match_Section_Terms);
        AddLanguageReason(reasons, requestedLanguages, fields.Language);

        score += (titleExactTermMatches * 100)
            + (titleSoundexOnlyMatches * 70)
            + (metadataTermMatches * 75)
            + (summaryTermMatches * 25)
            + (sectionTermMatches * 15);

        return (new CatalogSearchItem { Kind = kind, Id = id, Title = title, Value = value, MatchReasons = reasons.Distinct().ToArray() }, date, score, title);
    }

    private sealed record SearchFields(string Title, string Summary, IEnumerable<string> Metadata, IEnumerable<string> Sections, string Language);

    private static Dictionary<string, CatalogFacet[]> BuildFacets(IEnumerable<(CatalogSearchItem Item, DateTime Date, int Score, string Title)> all)
    {
        var entries = all.ToArray();
        Dictionary<string, CatalogFacet[]> facets = new()
        {
            ["kind"] = entries.GroupBy(x => x.Item.Kind).Select(g => new CatalogFacet { Value = g.Key, Count = g.Count() }).ToArray()
        };

        facets["language"] = entries
            .Select(x => x.Item.Value)
            .Select(x => x switch { BookIndexEntry b => b.Language, ExamIndexEntry e => e.Language, _ => "" })
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .GroupBy(x => x, StringComparer.OrdinalIgnoreCase)
            .Select(g => new CatalogFacet { Value = g.Key, Count = g.Count() }).ToArray();

        facets["tags"] = entries
            .SelectMany(x => x.Item.Value switch { BookIndexEntry b => b.Tags, ExamIndexEntry e => e.QuestionTypes, _ => [] })
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .GroupBy(x => x, StringComparer.OrdinalIgnoreCase)
            .Select(g => new CatalogFacet { Value = g.Key, Count = g.Count() }).ToArray();
        return facets;
    }

    private static HashSet<string> Set(IEnumerable<string>? values) => values is null ? [] : values.Select(Normalize).Where(x => x.Length > 0).ToHashSet();

    private static bool LanguageMatches(ISet<string> requested, object value)
    {
        string? actual = value switch
        {
            BookIndexEntry book => book.Language,
            ExamIndexEntry exam => exam.Language,
            _ => null
        };
        string normalized = Normalize(actual ?? "");
        if (normalized.Length == 0) return false;
        return requested.Contains(CanonicalLanguage(normalized));
    }

    private static string CanonicalLanguage(string value)
    {
        string normalized = Normalize(value).Replace('_', '-');
        if (normalized is "french" or "francais" || normalized.StartsWith("francais-", StringComparison.Ordinal)) return "fr";
        if (normalized is "english" || normalized.StartsWith("english-", StringComparison.Ordinal)) return "en";
        int separator = normalized.IndexOf('-');
        return separator > 0 ? normalized[..separator] : normalized;
    }

    private static readonly Regex SearchWord = new("[\\p{L}\\p{N}]+(?:[#+][\\p{L}\\p{N}#+]*)?", RegexOptions.Compiled);

    private static readonly HashSet<string> StopWords = new(StringComparer.Ordinal)
    {
        "a", "an", "and", "are", "as", "at", "au", "aux", "avec", "be", "been", "but", "by", "can", "car", "ce", "ces", "cet", "cette",
        "could", "dans", "de", "des", "did", "do", "does", "du", "elle", "elles", "en", "est", "et", "etre", "for", "from", "had", "has", "have",
        "he", "her", "here", "hers", "him", "his", "how", "however", "if", "il", "ils", "in", "into", "is", "it", "its", "je", "just", "la", "le",
        "les", "leur", "leurs", "mais", "may", "might", "more", "most", "must", "ne", "ni", "no", "non", "not", "nous", "of", "on", "or", "ou", "our",
        "out", "over", "par", "pas", "plus", "pour", "que", "qui", "se", "ses", "she", "should", "so", "some", "son", "sont", "such", "sur", "than",
        "that", "the", "their", "them", "then", "there", "these", "they", "this", "those", "through", "to", "too", "un", "under", "une", "up", "vous",
        "was", "we", "were", "what", "when", "where", "which", "while", "who", "why", "will", "with", "would", "you", "your"
    };

    private static string Phrase(string? value) => string.Join(' ', SignificantWords(value));

    private static IEnumerable<string> SearchWords(string? value) =>
        SearchWord.Matches(value ?? "")
            .Select(match => Normalize(match.Value))
            .Where(word => word.Length > 0);

    private static IEnumerable<string> SignificantWords(string? value) =>
        SearchWord.Matches(value ?? "")
            .Select(match => match.Value.ToLowerInvariant())
            .Select(Normalize)
            .Where(word => word.Length >= 2 && !StopWords.Contains(word));

    private static IEnumerable<string> MeaningfulWords(string? value) =>
        SignificantWords(value)
            .Distinct(StringComparer.Ordinal);

    private static HashSet<string> WordSet(string? value) => SearchWords(value).ToHashSet(StringComparer.Ordinal);

    private static HashSet<string> WordSet(IEnumerable<string> values) =>
        values.SelectMany(SearchWords).ToHashSet(StringComparer.Ordinal);

    private static HashSet<string> SoundexCodes(IEnumerable<string> words) =>
        words.Select(ToSoundex).Where(code => code.Length > 0).ToHashSet(StringComparer.Ordinal);

    private static bool SoundexPhraseEquals(IReadOnlyList<string> titleWords, IReadOnlyList<string> queryWords)
    {
        if (titleWords.Count == 0 || titleWords.Count != queryWords.Count)
            return false;

        for (int index = 0; index < titleWords.Count; index++)
        {
            if (!ToSoundex(titleWords[index]).Equals(ToSoundex(queryWords[index]), StringComparison.Ordinal))
                return false;
        }

        return true;
    }

    private static string ToSoundex(string word)
    {
        string value = Normalize(word);
        if (value.Length == 0)
            return "";

        if (value.Length > 3 && (value.EndsWith('s') || value.EndsWith('x')))
            value = value[..^1];

        StringBuilder code = new(4);
        char firstLetter = value[0];
        char previousDigit = SoundexDigit(firstLetter);
        code.Append(firstLetter);

        foreach (char character in value.Skip(1))
        {
            char digit = SoundexDigit(character);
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

    private static char SoundexDigit(char character) => character switch
    {
        'b' or 'f' or 'p' or 'v' => '1',
        'c' or 'g' or 'j' or 'k' or 'q' or 's' or 'x' or 'z' => '2',
        'd' or 't' => '3',
        'l' => '4',
        'm' or 'n' => '5',
        'r' => '6',
        _ => '0'
    };

    private static bool ContainsPhrase(string field, string queryPhrase) =>
        queryPhrase.Length > 0 && (field.Equals(queryPhrase, StringComparison.Ordinal)
            || field.StartsWith(queryPhrase + " ", StringComparison.Ordinal)
            || field.EndsWith(" " + queryPhrase, StringComparison.Ordinal)
            || field.Contains(" " + queryPhrase + " ", StringComparison.Ordinal));

    private static int MinimumTermMatches(int termCount) => termCount switch
    {
        <= 1 => 1,
        2 => 2,
        _ => (int)Math.Ceiling(termCount * 0.6)
    };

    private static void AddTermReason(List<string> reasons, int matchedTermCount, string reason)
    {
        if (matchedTermCount > 0)
            reasons.Add(reason);
    }

    private static void AddLanguageReason(List<string> reasons, ISet<string> requestedLanguages, string language)
    {
        if (requestedLanguages.Count > 0 && requestedLanguages.Contains(CanonicalLanguage(language)))
            reasons.Add("langue demandée");
    }

    private static string Normalize(string value) => new(value.ToLowerInvariant().Normalize(NormalizationForm.FormD).Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark).ToArray());
    private static string EncodeCursor(int value) => Convert.ToBase64String(Encoding.UTF8.GetBytes(value.ToString(System.Globalization.CultureInfo.InvariantCulture)));
    private static int DecodeCursor(string? cursor)
    {
        try { return int.TryParse(cursor is null ? null : Encoding.UTF8.GetString(Convert.FromBase64String(cursor)), out int value) && value >= 0 ? value : 0; }
        catch (FormatException) { return 0; }
    }
}
