using ConfluenceRetrievalApi.Data;
using ConfluenceRetrievalApi.Models.Confluence;
using ConfluenceRetrievalApi.Models.Storage;
using ConfluenceRetrievalApi.Services.Chunking;
using ConfluenceRetrievalApi.Services.Cleaning;
using Microsoft.EntityFrameworkCore;

namespace ConfluenceRetrievalApi.Services.Storage;

public sealed class DocumentStorageService : IDocumentStorageService
{
    private const string ConfluenceBaseUrl = "https://portal.hq.bc";

    private readonly AppDbContext _dbContext;
    private readonly IContentCleanerService _cleaner;
    private readonly IChunkingService _chunker;
    private readonly ILogger<DocumentStorageService> _logger;

    public DocumentStorageService(
        AppDbContext dbContext,
        IContentCleanerService cleaner,
        IChunkingService chunker,
        ILogger<DocumentStorageService> logger)
    {
        _dbContext = dbContext;
        _cleaner = cleaner;
        _chunker = chunker;
        _logger = logger;
    }

    public async Task ProcessAndStoreAsync(ConfluenceDocument document, CancellationToken cancellationToken = default)
    {
        await _dbContext.Database.EnsureCreatedAsync(cancellationToken);
        await ClearRetrievalArtifactsAsync(cancellationToken);

        // Clear previous data
        _dbContext.Chunks.RemoveRange(_dbContext.Chunks);
        _dbContext.Pages.RemoveRange(_dbContext.Pages);
        await _dbContext.SaveChangesAsync(cancellationToken);

        var totalChunks = 0;
        var skippedPages = 0;

        foreach (var page in document.Results)
        {
            var rawHtml = page.Body?.Storage?.Value ?? string.Empty;
            var cleanedText = _cleaner.Clean(rawHtml);

            if (string.IsNullOrWhiteSpace(cleanedText))
            {
                skippedPages++;
                _logger.LogDebug("Skipped page {PageId} '{Title}' � empty content after cleaning", page.Id, page.Title);
                continue;
            }

            var ancestorsPath = BuildAncestorsPath(page);
            var url = BuildPageUrl(page);
            var contextPrefix = BuildContextPrefix(ancestorsPath, page.Title);

            var pageEntity = new PageEntity
            {
                Id = page.Id,
                Title = page.Title,
                SpaceKey = page.Space?.Key ?? string.Empty,
                AncestorsPath = ancestorsPath,
                Url = url,
                VersionNumber = page.Version?.Number ?? 0,
                LastModified = page.Version?.When ?? string.Empty
            };

            var textChunks = _chunker.Split(cleanedText);

            for (var i = 0; i < textChunks.Count; i++)
            {
                pageEntity.Chunks.Add(new ChunkEntity
                {
                    PageId = page.Id,
                    ChunkIndex = i,
                    Content = textChunks[i],
                    ContextPrefix = contextPrefix
                });
            }

            _dbContext.Pages.Add(pageEntity);
            totalChunks += textChunks.Count;

            _logger.LogDebug("Page {PageId} '{Title}' ? {ChunkCount} chunks", page.Id, page.Title, textChunks.Count);
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Storage complete: {PageCount} pages, {ChunkCount} chunks, {Skipped} skipped (empty)",
            document.Results.Count - skippedPages, totalChunks, skippedPages);
    }

    private static string BuildAncestorsPath(ConfluencePage page)
    {
        if (page.Ancestors.Count == 0)
            return string.Empty;

        return string.Join(" > ", page.Ancestors.Select(a => a.Title));
    }

    private static string BuildPageUrl(ConfluencePage page)
    {
        if (page.Links.TryGetValue("webui", out var webui) && !string.IsNullOrWhiteSpace(webui))
            return ConfluenceBaseUrl + webui;

        return $"{ConfluenceBaseUrl}/pages/viewpage.action?pageId={page.Id}";
    }

    private static string BuildContextPrefix(string ancestorsPath, string title)
    {
        if (string.IsNullOrWhiteSpace(ancestorsPath))
            return $"[{title}]";

        return $"[{ancestorsPath} > {title}]";
    }

    private async Task ClearRetrievalArtifactsAsync(CancellationToken cancellationToken)
    {
        await _dbContext.Database.ExecuteSqlRawAsync("DELETE FROM \"ChunkEmbeddings\";", cancellationToken);
        await _dbContext.Database.ExecuteSqlRawAsync("DELETE FROM ChunksFts;", cancellationToken);
    }
}

