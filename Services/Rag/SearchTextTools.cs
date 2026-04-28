using System.Globalization;
using System.Text.RegularExpressions;
using ConfluenceRetrievalApi.Models.Rag;

namespace ConfluenceRetrievalApi.Services.Rag;

internal static partial class SearchTextTools
{
    private static readonly HashSet<string> StopWords = new(StringComparer.Ordinal)
    {
        "как",
        "какой",
        "какая",
        "какие",
        "какое",
        "где",
        "куда",
        "откуда",
        "когда",
        "зачем",
        "почему",
        "что",
        "это",
        "эта",
        "этот",
        "эти",
        "для",
        "при",
        "про",
        "или",
        "ли",
        "нужно",
        "надо",
        "можно"
    };

    public static RetrievalQuery Analyze(string query)
    {
        var rawText = query.Trim();
        var rawTerms = RemoveStopWords(Tokenize(rawText))
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        if (rawTerms.Length == 0)
        {
            rawTerms = Tokenize(rawText)
                .Distinct(StringComparer.Ordinal)
                .ToArray();
        }

        var terms = rawTerms
            .Select(NormalizeSearchToken)
            .Where(static term => term.Length >= 2)
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        var normalizedText = string.Join(' ', rawTerms);
        return new RetrievalQuery(
            rawText,
            normalizedText,
            terms,
            TerminologyExpansion.Empty(terms, normalizedText));
    }

    public static string BuildSnippet(string content, RetrievalQuery query, int maxLength)
    {
        var normalized = NormalizeForDisplay(content);
        if (normalized.Length <= maxLength)
            return normalized;

        var bestIndex = -1;
        foreach (var term in query.HighlightTerms)
        {
            var index = CultureInfo.InvariantCulture.CompareInfo.IndexOf(
                normalized,
                term,
                CompareOptions.IgnoreCase);

            if (index >= 0)
            {
                bestIndex = index;
                break;
            }
        }

        if (bestIndex < 0)
            return normalized[..maxLength] + "...";

        var start = Math.Max(0, bestIndex - maxLength / 3);
        if (start + maxLength > normalized.Length)
            start = Math.Max(0, normalized.Length - maxLength);

        var snippet = normalized.Substring(start, Math.Min(maxLength, normalized.Length - start)).Trim();

        if (start > 0)
            snippet = "..." + snippet;

        if (start + maxLength < normalized.Length)
            snippet += "...";

        return snippet;
    }

    public static double CalculateCoverage(string text, IReadOnlyList<string> terms)
    {
        if (terms.Count == 0 || string.IsNullOrWhiteSpace(text))
            return 0d;

        return CountMatchedTerms(text, terms) / (double)terms.Count;
    }

    public static bool ContainsExactPhrase(string text, string normalizedPhrase)
    {
        if (string.IsNullOrWhiteSpace(normalizedPhrase) || string.IsNullOrWhiteSpace(text))
            return false;

        var normalizedText = NormalizeForPhrase(text);
        return normalizedText.Contains(normalizedPhrase, StringComparison.OrdinalIgnoreCase);
    }

    public static int CountMatchedTerms(string text, IReadOnlyList<string> terms)
    {
        if (terms.Count == 0 || string.IsNullOrWhiteSpace(text))
            return 0;

        var normalizedText = NormalizeForSearch(text);
        var matched = 0;

        foreach (var term in terms)
        {
            if (normalizedText.Contains(term, StringComparison.OrdinalIgnoreCase))
                matched++;
        }

        return matched;
    }

    public static string BuildPhraseQuery(RetrievalQuery query)
    {
        var phrases = query.Terminology.PhraseCandidates
            .Where(static phrase => Tokenize(phrase).Length > 1)
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        if (phrases.Length == 0)
            return string.Empty;

        return string.Join(" OR ", phrases.Select(static phrase => $"\"{phrase}\""));
    }

    public static string BuildAllTermsPrefixQuery(RetrievalQuery query)
    {
        if (query.Terms.Count == 0)
            return string.Empty;

        return string.Join(" AND ", query.Terms.Select(static term => $"{term}*"));
    }

    public static string BuildAnyTermsPrefixQuery(RetrievalQuery query)
    {
        var terms = query.Terminology.ExpandedTerms.Count > 0
            ? query.Terminology.ExpandedTerms
            : query.Terms;

        if (terms.Count == 0)
            return string.Empty;

        return string.Join(" OR ", terms.Select(BuildAnyTermClause));
    }

    public static string[] Tokenize(string text)
        => TokenRegex()
            .Matches(text)
            .Select(static match => match.Value.ToLowerInvariant())
            .ToArray();

    public static string NormalizePhrase(string text)
        => string.Join(' ', Tokenize(text));

    public static string NormalizeSearchPhrase(string text)
    {
        var rawTerms = RemoveStopWords(Tokenize(text));
        if (rawTerms.Length == 0)
            rawTerms = Tokenize(text);

        return string.Join(' ',
            rawTerms
                .Select(NormalizeSearchToken)
                .Where(static term => term.Length >= 2)
                .Distinct(StringComparer.Ordinal));
    }

    public static bool IsStopWord(string token)
        => StopWords.Contains(token);

    private static string NormalizeForDisplay(string text)
        => text.ReplaceLineEndings(" ").Trim();

    private static string NormalizeForSearch(string text)
        => NormalizeSearchPhrase(text);

    private static string NormalizeForPhrase(string text)
        => string.Join(' ', RemoveStopWords(Tokenize(text)));

    private static string BuildAnyTermClause(string term)
        => term.Contains(' ', StringComparison.Ordinal)
            ? $"\"{term}\""
            : $"{term}*";

    private static string[] RemoveStopWords(string[] tokens)
        => tokens
            .Where(static token => !IsStopWord(token))
            .ToArray();

    private static string NormalizeSearchToken(string token)
    {
        if (string.IsNullOrWhiteSpace(token))
            return token;

        var normalized = token.ToLowerInvariant();
        normalized = StripRussianDerivationalSuffix(normalized);
        normalized = StripRussianInflection(normalized);
        normalized = StripEnglishSuffix(normalized);

        return normalized.Length >= 2 ? normalized : token.ToLowerInvariant();
    }

    private static string StripRussianDerivationalSuffix(string token)
    {
        if (token.Length <= 5)
            return token;

        string[] suffixes =
        [
            "ироваться",
            "ировать",
            "ациями",
            "ацией",
            "ациях",
            "ациям",
            "ациями",
            "ация",
            "ации",
            "ацию",
            "аций",
            "ение",
            "ений",
            "ения",
            "ению",
            "ироватьcя",
            "ироватьsя"
        ];

        foreach (var suffix in suffixes)
        {
            if (token.EndsWith(suffix, StringComparison.Ordinal) &&
                token.Length - suffix.Length >= 4)
            {
                return token[..^suffix.Length];
            }
        }

        return token;
    }

    private static string StripRussianInflection(string token)
    {
        if (token.Length <= 4)
            return token;

        string[] suffixes =
        [
            "иями",
            "ями",
            "ами",
            "иях",
            "ях",
            "ах",
            "ого",
            "ему",
            "ому",
            "ыми",
            "ими",
            "ией",
            "ией",
            "ией",
            "ией",
            "ия",
            "ья",
            "ию",
            "ью",
            "ой",
            "ый",
            "ий",
            "ое",
            "ее",
            "ые",
            "ие",
            "ую",
            "юю",
            "ом",
            "ем",
            "ам",
            "ям",
            "ов",
            "ев",
            "ей",
            "иям",
            "иях",
            "ию",
            "ия",
            "а",
            "я",
            "у",
            "ю",
            "ы",
            "и",
            "е",
            "о"
        ];

        foreach (var suffix in suffixes)
        {
            if (token.EndsWith(suffix, StringComparison.Ordinal) &&
                token.Length - suffix.Length >= 4)
            {
                return token[..^suffix.Length];
            }
        }

        return token;
    }

    private static string StripEnglishSuffix(string token)
    {
        if (token.Length <= 5)
            return token;

        string[] suffixes =
        [
            "ation",
            "ing",
            "ed",
            "es",
            "s"
        ];

        foreach (var suffix in suffixes)
        {
            if (token.EndsWith(suffix, StringComparison.Ordinal) &&
                token.Length - suffix.Length >= 4)
            {
                return token[..^suffix.Length];
            }
        }

        return token;
    }

    [GeneratedRegex(@"[\p{L}\p{N}]{2,}", RegexOptions.Compiled)]
    private static partial Regex TokenRegex();
}
