namespace ConfluenceRetrievalApi.Models.Rag;

public sealed record IngestionResponse(
    int PageCount,
    int ChunkCount,
    string SnapshotPath,
    IndexingResult Indexing);
