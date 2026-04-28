namespace ConfluenceRetrievalApi.Models.Storage;

public sealed class PageEntity
{
    public string Id { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;

    public string SpaceKey { get; set; } = string.Empty;

    public string AncestorsPath { get; set; } = string.Empty;

    public string Url { get; set; } = string.Empty;

    public int VersionNumber { get; set; }

    public string LastModified { get; set; } = string.Empty;

    public ICollection<ChunkEntity> Chunks { get; set; } = [];
}
