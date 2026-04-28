namespace ConfluenceRetrievalApi.Models.Rag;

public sealed record SearchHitDto(
    int ChunkId,
    string PageId,
    int ChunkIndex,
    string Title,
    string Url,
    string SpaceKey,
    string AncestorsPath,
    int VersionNumber,
    string LastModified,
    string ContextPrefix,
    string Snippet,
    double Score,
    double SemanticScore,
    double? FtsScore);
