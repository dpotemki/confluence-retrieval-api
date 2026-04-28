namespace ConfluenceRetrievalApi.Services.Chunking;

public interface IChunkingService
{
    IReadOnlyList<string> Split(string cleanedText);
}
