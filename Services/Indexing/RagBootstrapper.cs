using ConfluenceRetrievalApi.Data;
using ConfluenceRetrievalApi.Options;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace ConfluenceRetrievalApi.Services.Indexing;

public sealed class RagBootstrapper : IRagBootstrapper
{
    private readonly AppDbContext _dbContext;
    private readonly RetrievalOptions _retrievalOptions;
    private readonly IChunkIndexingService _chunkIndexingService;
    private readonly ILogger<RagBootstrapper> _logger;

    public RagBootstrapper(
        AppDbContext dbContext,
        IOptions<RetrievalOptions> retrievalOptions,
        IChunkIndexingService chunkIndexingService,
        ILogger<RagBootstrapper> logger)
    {
        _dbContext = dbContext;
        _retrievalOptions = retrievalOptions.Value;
        _chunkIndexingService = chunkIndexingService;
        _logger = logger;
    }

    public async Task EnsureReadyAsync(CancellationToken cancellationToken = default)
    {
        await _dbContext.Database.EnsureCreatedAsync(cancellationToken);
        await EnsureAdditionalSchemaAsync(cancellationToken);

        if (!_retrievalOptions.AutoIndexOnStartup)
            return;

        var chunkCount = await _dbContext.Chunks.CountAsync(cancellationToken);
        if (chunkCount == 0)
            return;

        var embeddingCount = await _dbContext.ChunkEmbeddings.CountAsync(cancellationToken);
        var ftsCount = await CountFtsDocumentsAsync(cancellationToken);

        if (embeddingCount == chunkCount && ftsCount == chunkCount)
            return;

        _logger.LogInformation(
            "Retrieval indexes are out of sync. Chunks={ChunkCount}, Embeddings={EmbeddingCount}, Fts={FtsCount}",
            chunkCount,
            embeddingCount,
            ftsCount);

        await _chunkIndexingService.RebuildAsync(cancellationToken);
    }

    private async Task EnsureAdditionalSchemaAsync(CancellationToken cancellationToken)
    {
        await _dbContext.Database.ExecuteSqlRawAsync(
            """
            CREATE TABLE IF NOT EXISTS "ChunkEmbeddings" (
                "ChunkId" INTEGER NOT NULL CONSTRAINT "PK_ChunkEmbeddings" PRIMARY KEY,
                "Model" TEXT NOT NULL,
                "Dimensions" INTEGER NOT NULL,
                "VectorBlob" BLOB NOT NULL,
                "CreatedUtc" TEXT NOT NULL,
                CONSTRAINT "FK_ChunkEmbeddings_Chunks_ChunkId" FOREIGN KEY ("ChunkId") REFERENCES "Chunks" ("Id") ON DELETE CASCADE
            );
            """,
            cancellationToken);

        await _dbContext.Database.ExecuteSqlRawAsync(
            "CREATE INDEX IF NOT EXISTS \"IX_ChunkEmbeddings_Model\" ON \"ChunkEmbeddings\" (\"Model\");",
            cancellationToken);

        await _dbContext.Database.ExecuteSqlRawAsync(
            """
            CREATE VIRTUAL TABLE IF NOT EXISTS ChunksFts
            USING fts5(
                ChunkId UNINDEXED,
                PageId UNINDEXED,
                Title,
                Content,
                ContextPrefix,
                Url UNINDEXED,
                SpaceKey UNINDEXED,
                AncestorsPath UNINDEXED,
                tokenize='unicode61'
            );
            """,
            cancellationToken);
    }

    private async Task<int> CountFtsDocumentsAsync(CancellationToken cancellationToken)
    {
        await using var connection = new SqliteConnection(_dbContext.Database.GetConnectionString());
        await connection.OpenAsync(cancellationToken);

        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM ChunksFts;";
        var value = await command.ExecuteScalarAsync(cancellationToken);

        return Convert.ToInt32(value);
    }
}
