namespace ConfluenceRetrievalApi.Models.Rag;

public sealed class TerminologyDictionary
{
    public IReadOnlyList<TerminologyEntry> Entries { get; init; } = [];
}

public sealed class TerminologyEntry
{
    public string Canonical { get; init; } = string.Empty;

    public string Kind { get; init; } = string.Empty;

    public string[] Aliases { get; init; } = [];

    public string[] RelatedTerms { get; init; } = [];
}

public sealed record TerminologyMatch(
    string Canonical,
    string Kind,
    string MatchedPhrase);

public sealed record TerminologyExpansion(
    IReadOnlyList<string> ExpandedTerms,
    IReadOnlyList<string> PhraseCandidates,
    IReadOnlyList<string> StrongTerms,
    IReadOnlyList<string> RelatedTerms,
    IReadOnlyList<TerminologyMatch> Matches)
{
    public static TerminologyExpansion Empty(IReadOnlyList<string> baseTerms, string normalizedText)
    {
        var phraseCandidates =
            baseTerms.Count > 1 && !string.IsNullOrWhiteSpace(normalizedText)
                ? new[] { normalizedText }
                : [];

        return new TerminologyExpansion(baseTerms, phraseCandidates, [], [], []);
    }
}
