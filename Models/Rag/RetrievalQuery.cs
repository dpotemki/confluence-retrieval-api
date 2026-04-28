namespace ConfluenceRetrievalApi.Models.Rag;

public sealed record RetrievalQuery(
    string RawText,
    string NormalizedText,
    IReadOnlyList<string> Terms,
    TerminologyExpansion Terminology)
{
    public IReadOnlyList<string> HighlightTerms =>
        Terminology.ExpandedTerms.Count > 0 ? Terminology.ExpandedTerms : Terms;
}
