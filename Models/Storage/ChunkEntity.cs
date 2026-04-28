namespace ConfluenceRetrievalApi.Models.Storage;

public sealed class ChunkEntity
{
    public int Id { get; set; }

    public string PageId { get; set; } = string.Empty;

    public int ChunkIndex { get; set; }

    public string Content { get; set; } = string.Empty;

    public string ContextPrefix { get; set; } = string.Empty;

    public PageEntity Page { get; set; } = null!;
}
