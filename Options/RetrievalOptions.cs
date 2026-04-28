namespace ConfluenceRetrievalApi.Options;

public sealed class RetrievalOptions
{
    public const string SectionName = "Retrieval";

    public int DefaultTake { get; init; } = 8;

    public int MaxTake { get; init; } = 20;

    public int HybridCandidateCount { get; init; } = 30;

    public int EmbeddingBatchSize { get; init; } = 16;

    public int SnippetLength { get; init; } = 320;

    public int MaxHitsPerPage { get; init; } = 2;

    public double SemanticWeight { get; init; } = 0.55d;

    public double FtsWeight { get; init; } = 0.25d;

    public double TitleCoverageBoost { get; init; } = 0.14d;

    public double ContextCoverageBoost { get; init; } = 0.10d;

    public double ContentCoverageBoost { get; init; } = 0.06d;

    public double StrongTerminologyWeight { get; init; } = 0.18d;

    public double RelatedTerminologyWeight { get; init; } = 0.06d;

    public double ExactPhraseBoost { get; init; } = 0.08d;

    public double AllTermsMatchBoost { get; init; } = 0.05d;

    public double FtsPhraseMatchBoost { get; init; } = 0.05d;

    public double MinCombinedScore { get; init; } = 0.10d;

    public bool AutoIndexOnStartup { get; init; } = true;
}
