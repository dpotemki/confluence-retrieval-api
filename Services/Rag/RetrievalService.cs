using ConfluenceRetrievalApi.Data;
using ConfluenceRetrievalApi.Models.Rag;
using ConfluenceRetrievalApi.Options;
using ConfluenceRetrievalApi.Services.Embeddings;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace ConfluenceRetrievalApi.Services.Rag;

public sealed class RetrievalService : IRetrievalService
{
    private readonly AppDbContext _dbContext;
    private readonly IOllamaEmbeddingService _embeddingService;
    private readonly RetrievalOptions _options;
    private readonly ITerminologyService _terminologyService;
    private readonly IFtsCandidateProvider _ftsCandidateProvider;
    private readonly IRetrievalRanker _retrievalRanker;

    public RetrievalService(
        AppDbContext dbContext,
        IOllamaEmbeddingService embeddingService,
        IOptions<RetrievalOptions> options,
        ITerminologyService terminologyService,
        IFtsCandidateProvider ftsCandidateProvider,
        IRetrievalRanker retrievalRanker)
    {
        _dbContext = dbContext;
        _embeddingService = embeddingService;
        _options = options.Value;
        _terminologyService = terminologyService;
        _ftsCandidateProvider = ftsCandidateProvider;
        _retrievalRanker = retrievalRanker;
    }

    public async Task<SearchResponse> SearchAsync(SearchRequest request, CancellationToken cancellationToken = default)
    {
        var analyzedQuery = _terminologyService.Expand(SearchTextTools.Analyze(request.Query));
        if (string.IsNullOrWhiteSpace(analyzedQuery.RawText))
            return new SearchResponse(string.Empty, "none", 0, 0, 0, []);

        var take = NormalizeTake(request.Take);
        var totalChunkCount = await _dbContext.Chunks.CountAsync(cancellationToken);
        var indexedChunkCount = await _dbContext.ChunkEmbeddings.CountAsync(cancellationToken);
        var queryVector = await _embeddingService.GenerateAsync(analyzedQuery.RawText, cancellationToken);
        var candidateLookup = new Dictionary<int, FtsCandidate>();

        if (request.UseHybrid)
        {
            var ftsCandidates = await _ftsCandidateProvider.GetCandidatesAsync(
                analyzedQuery,
                Math.Max(take, _options.HybridCandidateCount),
                cancellationToken);

            if (ftsCandidates.Count > 0)
            {
                candidateLookup = ftsCandidates.ToDictionary(static candidate => candidate.ChunkId);
                var hits = await RankAsync(analyzedQuery, queryVector, take, candidateLookup, cancellationToken);
                return new SearchResponse(analyzedQuery.RawText, "hybrid-fts-rerank", take, totalChunkCount, indexedChunkCount, hits);
            }
        }

        var semanticHits = await RankAsync(analyzedQuery, queryVector, take, candidateLookup, cancellationToken);
        return new SearchResponse(analyzedQuery.RawText, "semantic", take, totalChunkCount, indexedChunkCount, semanticHits);
    }

    private int NormalizeTake(int? requestedTake)
    {
        var take = requestedTake.GetValueOrDefault(_options.DefaultTake);
        return Math.Clamp(take, 1, _options.MaxTake);
    }

    private async Task<IReadOnlyList<SearchHitDto>> RankAsync(
        RetrievalQuery query,
        float[] queryVector,
        int take,
        IReadOnlyDictionary<int, FtsCandidate> ftsCandidates,
        CancellationToken cancellationToken)
    {
        var candidateIds = ftsCandidates.Count > 0
            ? ftsCandidates.Keys.ToArray()
            : null;

        var documents = await LoadDocumentsAsync(candidateIds, cancellationToken);
        if (documents.Count == 0)
            return [];

        return _retrievalRanker.Rank(query, queryVector, documents, ftsCandidates, take);
    }

    private async Task<List<SearchDocument>> LoadDocumentsAsync(int[]? candidateIds, CancellationToken cancellationToken)
    {
        var query =
            from embedding in _dbContext.ChunkEmbeddings.AsNoTracking()
            join chunk in _dbContext.Chunks.AsNoTracking() on embedding.ChunkId equals chunk.Id
            join page in _dbContext.Pages.AsNoTracking() on chunk.PageId equals page.Id
            select new { embedding, chunk, page };

        if (candidateIds is { Length: > 0 })
            query = query.Where(row => candidateIds.Contains(row.chunk.Id));

        return await query
            .Select(row => new SearchDocument(
                row.chunk.Id,
                row.chunk.PageId,
                row.chunk.ChunkIndex,
                row.chunk.Content,
                row.chunk.ContextPrefix,
                row.page.Title,
                row.page.Url,
                row.page.SpaceKey,
                row.page.AncestorsPath,
                row.page.VersionNumber,
                row.page.LastModified,
                row.embedding.VectorBlob))
            .ToListAsync(cancellationToken);
    }
}
