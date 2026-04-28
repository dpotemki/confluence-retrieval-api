namespace ConfluenceRetrievalApi.Models.Rag;

public sealed record SearchResponse(
    string Query,
    string RetrievalMode,
    int RequestedTake,
    int TotalChunkCount,
    int IndexedChunkCount,
    IReadOnlyList<SearchHitDto> Hits);
