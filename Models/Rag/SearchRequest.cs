namespace ConfluenceRetrievalApi.Models.Rag;

public sealed class SearchRequest
{
    public string Query { get; init; } = string.Empty;

    public int? Take { get; init; }

    public bool UseHybrid { get; init; } = true;
}
