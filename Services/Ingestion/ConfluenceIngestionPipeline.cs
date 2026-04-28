using System.Text.Json;
using ConfluenceRetrievalApi.Data;
using ConfluenceRetrievalApi.Models.Rag;
using ConfluenceRetrievalApi.Services.Crawling;
using ConfluenceRetrievalApi.Services.Indexing;
using ConfluenceRetrievalApi.Services.Storage;
using Microsoft.EntityFrameworkCore;

namespace ConfluenceRetrievalApi.Services.Ingestion;

public sealed class ConfluenceIngestionPipeline : IConfluenceIngestionPipeline
{
    private readonly IConfluenceCrawlerService _crawler;
    private readonly IDocumentStorageService _storageService;
    private readonly IChunkIndexingService _chunkIndexingService;
    private readonly AppDbContext _dbContext;
    private readonly IWebHostEnvironment _environment;
    private readonly ILogger<ConfluenceIngestionPipeline> _logger;

    public ConfluenceIngestionPipeline(
        IConfluenceCrawlerService crawler,
        IDocumentStorageService storageService,
        IChunkIndexingService chunkIndexingService,
        AppDbContext dbContext,
        IWebHostEnvironment environment,
        ILogger<ConfluenceIngestionPipeline> logger)
    {
        _crawler = crawler;
        _storageService = storageService;
        _chunkIndexingService = chunkIndexingService;
        _dbContext = dbContext;
        _environment = environment;
        _logger = logger;
    }

    public async Task<IngestionResponse> RunAsync(CancellationToken cancellationToken = default)
    {
        // Step 1: Crawl
        _logger.LogInformation("Step 1: Crawling Confluence documentation...");
        var document = await _crawler.CrawlAsync(cancellationToken);
        _logger.LogInformation("Crawled {Count} pages from Confluence", document.Results.Count);

        //store document as file
        var snapshotPath = Path.Combine(_environment.ContentRootPath, "docs2.txt");
        var documentText = JsonSerializer.Serialize(document);
        await File.WriteAllTextAsync(snapshotPath, documentText, cancellationToken);

        // Step 2: Clean, Chunk, Store
        _logger.LogInformation("Step 2: Cleaning, chunking and storing to SQLite...");
        await _storageService.ProcessAndStoreAsync(document, cancellationToken);

        // Step 3: Index
        _logger.LogInformation("Step 3: Rebuilding FTS and embeddings indexes...");
        var indexing = await _chunkIndexingService.RebuildAsync(cancellationToken);

        var pageCount = await _dbContext.Pages.CountAsync(cancellationToken);
        var chunkCount = await _dbContext.Chunks.CountAsync(cancellationToken);

        return new IngestionResponse(pageCount, chunkCount, snapshotPath, indexing);
    }
}
