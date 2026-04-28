using System.Text.Json;
using ConfluenceRetrievalApi.Models.Rag;
using Microsoft.Extensions.Hosting;

namespace ConfluenceRetrievalApi.Services.Rag;

public sealed class TerminologyService : ITerminologyService
{
    private readonly IReadOnlyList<LoadedTerminologyEntry> _entries;

    public TerminologyService(
        IHostEnvironment environment,
        ILogger<TerminologyService> logger)
    {
        var dictionaryPath = Path.Combine(environment.ContentRootPath, "terminology.json");
        _entries = LoadEntries(dictionaryPath, logger);
    }

    public RetrievalQuery Expand(RetrievalQuery query)
    {
        if (query.Terms.Count == 0 || _entries.Count == 0)
            return query;

        var normalizedSearchText = string.Join(' ', query.Terms);
        var matches = new List<TerminologyMatch>();
        var expandedTerms = CreateOrderedSet(query.Terms);
        var phraseCandidates = CreateOrderedSet(query.Terminology.PhraseCandidates);
        var strongTerms = CreateOrderedSet();
        var relatedTerms = CreateOrderedSet();

        foreach (var entry in _entries)
        {
            var matchedPhrase = entry.StrongPhrases.FirstOrDefault(phrase => ContainsNormalizedPhrase(query.NormalizedText, phrase))
                ?? entry.StrongSearchPhrases.FirstOrDefault(phrase => ContainsNormalizedPhrase(normalizedSearchText, phrase));
            if (matchedPhrase is null)
                continue;

            matches.Add(new TerminologyMatch(entry.Canonical, entry.Kind, matchedPhrase));

            AppendDistinct(expandedTerms, entry.StrongPhrases);
            AppendDistinct(expandedTerms, entry.RelatedPhrases);
            AppendDistinct(phraseCandidates, entry.StrongPhrases);
            AppendDistinct(strongTerms, entry.StrongPhrases);
            AppendDistinct(relatedTerms, entry.RelatedPhrases);
        }

        if (matches.Count == 0)
            return query;

        return query with
        {
            Terminology = new TerminologyExpansion(
                expandedTerms,
                phraseCandidates,
                strongTerms,
                relatedTerms,
                matches)
        };
    }

    private static IReadOnlyList<LoadedTerminologyEntry> LoadEntries(
        string path,
        ILogger<TerminologyService> logger)
    {
        if (!File.Exists(path))
        {
            logger.LogWarning("Terminology dictionary was not found at {Path}", path);
            return [];
        }

        try
        {
            var json = File.ReadAllText(path);
            if (string.IsNullOrWhiteSpace(json))
            {
                logger.LogWarning("Terminology dictionary at {Path} is empty. Terminology expansion is disabled.", path);
                return [];
            }

            var dictionary = JsonSerializer.Deserialize<TerminologyDictionary>(
                json,
                new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

            if (dictionary?.Entries is null || dictionary.Entries.Count == 0)
            {
                logger.LogWarning("Terminology dictionary at {Path} is empty", path);
                return [];
            }

            var entries = dictionary.Entries
                .Select(static entry => LoadedTerminologyEntry.Create(entry))
                .Where(static entry => entry is not null)
                .Cast<LoadedTerminologyEntry>()
                .ToArray();

            logger.LogInformation("Loaded {Count} terminology entries from {Path}", entries.Length, path);
            return entries;
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Failed to load terminology dictionary from {Path}", path);
            return [];
        }
    }

    private static bool ContainsNormalizedPhrase(string normalizedText, string normalizedPhrase)
    {
        if (string.IsNullOrWhiteSpace(normalizedText) || string.IsNullOrWhiteSpace(normalizedPhrase))
            return false;

        return (" " + normalizedText + " ").Contains(" " + normalizedPhrase + " ", StringComparison.Ordinal);
    }

    private static List<string> CreateOrderedSet(IEnumerable<string>? values = null)
    {
        var results = new List<string>();
        if (values is not null)
            AppendDistinct(results, values);

        return results;
    }

    private static void AppendDistinct(List<string> target, IEnumerable<string> values)
    {
        foreach (var value in values)
        {
            if (string.IsNullOrWhiteSpace(value))
                continue;

            if (!target.Contains(value, StringComparer.Ordinal))
                target.Add(value);
        }
    }

    private sealed record LoadedTerminologyEntry(
        string Canonical,
        string Kind,
        IReadOnlyList<string> StrongPhrases,
        IReadOnlyList<string> StrongSearchPhrases,
        IReadOnlyList<string> RelatedPhrases)
    {
        public static LoadedTerminologyEntry? Create(TerminologyEntry entry)
        {
            var strongPhrases = NormalizeDistinct([entry.Canonical, .. entry.Aliases]);
            if (strongPhrases.Length == 0)
                return null;

            var relatedPhrases = NormalizeDistinct(entry.RelatedTerms)
                .Where(term => !strongPhrases.Contains(term, StringComparer.Ordinal))
                .ToArray();

            return new LoadedTerminologyEntry(
                strongPhrases[0],
                entry.Kind.Trim(),
                strongPhrases,
                NormalizeDistinctForSearch([entry.Canonical, .. entry.Aliases]),
                relatedPhrases);
        }

        private static string[] NormalizeDistinct(IEnumerable<string> values)
            => values
                .Select(SearchTextTools.NormalizePhrase)
                .Where(static value => !string.IsNullOrWhiteSpace(value))
                .Distinct(StringComparer.Ordinal)
                .ToArray();

        private static string[] NormalizeDistinctForSearch(IEnumerable<string> values)
            => values
                .Select(SearchTextTools.NormalizeSearchPhrase)
                .Where(static value => !string.IsNullOrWhiteSpace(value))
                .Distinct(StringComparer.Ordinal)
                .ToArray();
    }
}
