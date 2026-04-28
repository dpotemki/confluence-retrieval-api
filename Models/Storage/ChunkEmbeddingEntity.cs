namespace ConfluenceRetrievalApi.Models.Storage;

public sealed class ChunkEmbeddingEntity
{
    public int ChunkId { get; set; }

    public string Model { get; set; } = string.Empty;

    public int Dimensions { get; set; }

    public byte[] VectorBlob { get; set; } = [];

    public DateTime CreatedUtc { get; set; }
}
