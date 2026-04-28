namespace ConfluenceRetrievalApi.Models.Rag;

public sealed record IndexingResult(
    int ChunkCount,
    int EmbeddedChunkCount,
    int FtsDocumentCount,
    string EmbeddingModel,
    DateTime CompletedUtc);
