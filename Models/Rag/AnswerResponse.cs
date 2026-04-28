namespace ConfluenceRetrievalApi.Models.Rag;

public sealed record AnswerResponse(
    string Query,
    string? Summary,
    string RetrievalMode,
    int RequestedTake,
    IReadOnlyList<SearchHitDto> Hits);
