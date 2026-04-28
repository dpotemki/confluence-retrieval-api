namespace ConfluenceRetrievalApi.Models.Rag;

public sealed record SearchDocument(
    int ChunkId,
    string PageId,
    int ChunkIndex,
    string Content,
    string ContextPrefix,
    string Title,
    string Url,
    string SpaceKey,
    string AncestorsPath,
    int VersionNumber,
    string LastModified,
    byte[] VectorBlob);
