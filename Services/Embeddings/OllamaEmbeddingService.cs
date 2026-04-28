using Microsoft.Extensions.AI;

namespace ConfluenceRetrievalApi.Services.Embeddings;

public sealed class OllamaEmbeddingService : IOllamaEmbeddingService
{
    private readonly IEmbeddingGenerator<string, Embedding<float>> _generator;

    public OllamaEmbeddingService(IEmbeddingGenerator<string, Embedding<float>> generator)
    {
        _generator = generator;
    }

    public async Task<float[]> GenerateAsync(string text, CancellationToken cancellationToken = default)
    {
        var vector = await _generator.GenerateVectorAsync(text, cancellationToken: cancellationToken);
        return VectorMath.Normalize(vector.ToArray());
    }

    public async Task<IReadOnlyList<float[]>> GenerateBatchAsync(
        IReadOnlyList<string> texts,
        CancellationToken cancellationToken = default)
    {
        if (texts.Count == 0)
            return [];

        var embeddings = await _generator.GenerateAsync(texts, cancellationToken: cancellationToken);

        return embeddings
            .Select(static embedding => VectorMath.Normalize(embedding.Vector.ToArray()))
            .ToArray();
    }
}
