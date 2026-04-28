namespace ConfluenceRetrievalApi.Options;

public sealed class ChunkingOptions
{
    public const string SectionName = "Chunking";

    public int MaxChunkSize { get; init; } = 2000;

    public int Overlap { get; init; } = 300;

    public int MinChunkSize { get; init; } = 200;
}
