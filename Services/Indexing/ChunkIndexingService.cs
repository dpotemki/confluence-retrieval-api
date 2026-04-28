using ConfluenceRetrievalApi.Data;
using ConfluenceRetrievalApi.Models.Rag;
using ConfluenceRetrievalApi.Models.Storage;
using ConfluenceRetrievalApi.Options;
using ConfluenceRetrievalApi.Services.Embeddings;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace ConfluenceRetrievalApi.Services.Indexing;

public sealed class ChunkIndexingService : IChunkIndexingService
{
    private readonly AppDbContext _dbContext;
    private readonly IOllamaEmbeddingService _embeddingService;
    private readonly RetrievalOptions _retrievalOptions;
    private readonly OllamaOptions _ollamaOptions;
    private readonly ILogger<ChunkIndexingService> _logger;

    public ChunkIndexingService(
        AppDbContext dbContext,
        IOllamaEmbeddingService embeddingService,
        IOptions<RetrievalOptions> retrievalOptions,
        IOptions<OllamaOptions> ollamaOptions,
        ILogger<ChunkIndexingService> logger)
    {
        _dbContext = dbContext;
        _embeddingService = embeddingService;
        _retrievalOptions = retrievalOptions.Value;
        _ollamaOptions = ollamaOptions.Value;
        _logger = logger;
    }

    public async Task<IndexingResult> RebuildAsync(CancellationToken cancellationToken = default)
    {
        var startedUtc = DateTime.UtcNow;
        _logger.LogInformation("Rebuilding retrieval indexes");

        var chunks = await (from chunk in _dbContext.Chunks.AsNoTracking()
                            join page in _dbContext.Pages.AsNoTracking() on chunk.PageId equals page.Id
                            orderby chunk.Id
                            select new ChunkIndexSource(
                                chunk.Id,
                                chunk.PageId,
                                chunk.ChunkIndex,
                                chunk.Content,
                                chunk.ContextPrefix,
                                page.Title,
                                page.Url,
                                page.SpaceKey,
                                page.AncestorsPath))
            .ToListAsync(cancellationToken);

        await _dbContext.Database.ExecuteSqlRawAsync("DELETE FROM \"ChunkEmbeddings\";", cancellationToken);
        await ClearFtsAsync(cancellationToken);
        await RebuildFtsAsync(cancellationToken);

        if (chunks.Count == 0)
        {
            _logger.LogInformation("No chunks found. Retrieval indexes are empty.");

            return new IndexingResult(
                0,
                0,
                0,
                _ollamaOptions.EmbeddingModel,
                DateTime.UtcNow);
        }

        var batchSize = Math.Max(1, _retrievalOptions.EmbeddingBatchSize);
        var embeddedChunkCount = 0;

        for (var i = 0; i < chunks.Count; i += batchSize)
        {
            var batch = chunks.Skip(i).Take(batchSize).ToArray();
            var inputs = batch
                .Select(static chunk => BuildEmbeddingInput(chunk.ContextPrefix, chunk.Content))
                .ToArray();

            var vectors = await _embeddingService.GenerateBatchAsync(inputs, cancellationToken);

            var entities = new List<ChunkEmbeddingEntity>(batch.Length);
            for (var index = 0; index < batch.Length; index++)
            {
                var vector = vectors[index];
                entities.Add(new ChunkEmbeddingEntity
                {
                    ChunkId = batch[index].ChunkId,
                    Model = _ollamaOptions.EmbeddingModel,
                    Dimensions = vector.Length,
                    VectorBlob = VectorMath.Serialize(vector),
                    CreatedUtc = DateTime.UtcNow
                });
            }

            await _dbContext.ChunkEmbeddings.AddRangeAsync(entities, cancellationToken);
            await _dbContext.SaveChangesAsync(cancellationToken);
            embeddedChunkCount += entities.Count;

            _logger.LogInformation(
                "Indexed embeddings for {Indexed}/{Total} chunks",
                embeddedChunkCount,
                chunks.Count);
        }

        var ftsDocumentCount = await CountFtsDocumentsAsync(cancellationToken);
        _logger.LogInformation(
            "Retrieval indexes rebuilt in {ElapsedMs} ms",
            (DateTime.UtcNow - startedUtc).TotalMilliseconds);

        return new IndexingResult(
            chunks.Count,
            embeddedChunkCount,
            ftsDocumentCount,
            _ollamaOptions.EmbeddingModel,
            DateTime.UtcNow);
    }

    private async Task ClearFtsAsync(CancellationToken cancellationToken)
    {
        await using var connection = new SqliteConnection(_dbContext.Database.GetConnectionString());
        await connection.OpenAsync(cancellationToken);

        await using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM ChunksFts;";
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private async Task RebuildFtsAsync(CancellationToken cancellationToken)
    {
        await using var connection = new SqliteConnection(_dbContext.Database.GetConnectionString());
        await connection.OpenAsync(cancellationToken);

        await using var command = connection.CreateCommand();
        command.CommandText =
            """
            INSERT INTO ChunksFts (ChunkId, PageId, Title, Content, ContextPrefix, Url, SpaceKey, AncestorsPath)
            SELECT c.Id, c.PageId, p.Title, c.Content, c.ContextPrefix, p.Url, p.SpaceKey, p.AncestorsPath
            FROM Chunks c
            INNER JOIN Pages p ON p.Id = c.PageId;
            """;

        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private async Task<int> CountFtsDocumentsAsync(CancellationToken cancellationToken)
    {
        await using var connection = new SqliteConnection(_dbContext.Database.GetConnectionString());
        await connection.OpenAsync(cancellationToken);

        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM ChunksFts;";
        var count = await command.ExecuteScalarAsync(cancellationToken);

        return Convert.ToInt32(count);
    }

    private static string BuildEmbeddingInput(string contextPrefix, string content)
        => string.IsNullOrWhiteSpace(contextPrefix)
            ? content
            : $"{contextPrefix}\n{content}";

    private sealed record ChunkIndexSource(
        int ChunkId,
        string PageId,
        int ChunkIndex,
        string Content,
        string ContextPrefix,
        string Title,
        string Url,
        string SpaceKey,
        string AncestorsPath);
}
