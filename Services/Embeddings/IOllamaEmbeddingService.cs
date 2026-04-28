namespace ConfluenceRetrievalApi.Services.Embeddings;

public interface IOllamaEmbeddingService
{
    Task<float[]> GenerateAsync(string text, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<float[]>> GenerateBatchAsync(
        IReadOnlyList<string> texts,
        CancellationToken cancellationToken = default);
}
