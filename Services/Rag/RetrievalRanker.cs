using ConfluenceRetrievalApi.Models.Rag;
using ConfluenceRetrievalApi.Options;
using ConfluenceRetrievalApi.Services.Embeddings;
using Microsoft.Extensions.Options;

namespace ConfluenceRetrievalApi.Services.Rag;

public sealed class RetrievalRanker : IRetrievalRanker
{
    private readonly RetrievalOptions _options;

    public RetrievalRanker(IOptions<RetrievalOptions> options)
    {
        _options = options.Value;
    }

    public IReadOnlyList<SearchHitDto> Rank(
        RetrievalQuery query,
        ReadOnlySpan<float> queryVector,
        IReadOnlyList<SearchDocument> documents,
        IReadOnlyDictionary<int, FtsCandidate> ftsCandidates,
        int take)
    {
        if (documents.Count == 0 || take <= 0)
            return [];

        var queryVectorArray = queryVector.ToArray();
        var hits = new List<SearchHitDto>(documents.Count);

        foreach (var document in documents)
        {
            var hit = BuildHit(query, queryVectorArray, document, ftsCandidates);
            if (hit.Score >= _options.MinCombinedScore)
                hits.Add(hit);
        }

        var ordered = hits
            .OrderByDescending(static hit => hit.Score)
            .ThenByDescending(static hit => hit.SemanticScore)
            .ThenByDescending(static hit => hit.FtsScore ?? double.MinValue)
            .ThenBy(static hit => hit.ChunkIndex)
            .ToArray();

        return ApplyPageDiversity(ordered, take);
    }

    private SearchHitDto BuildHit(
        RetrievalQuery query,
        ReadOnlySpan<float> queryVector,
        SearchDocument document,
        IReadOnlyDictionary<int, FtsCandidate> ftsCandidates)
    {
        var vector = VectorMath.Deserialize(document.VectorBlob);
        var semanticScore = Math.Max(0d, VectorMath.Dot(queryVector, vector));

        ftsCandidates.TryGetValue(document.ChunkId, out var ftsCandidate);
        var ftsScore = ftsCandidate?.Score ?? 0d;

        var titleCoverage = SearchTextTools.CalculateCoverage(document.Title, query.Terms);
        var contextCoverage = SearchTextTools.CalculateCoverage(document.ContextPrefix, query.Terms);
        var contentCoverage = SearchTextTools.CalculateCoverage(document.Content, query.Terms);
        var exactPhraseMatched = query.Terminology.PhraseCandidates.Any(phrase =>
            SearchTextTools.ContainsExactPhrase(document.Title, phrase) ||
            SearchTextTools.ContainsExactPhrase(document.ContextPrefix, phrase) ||
            SearchTextTools.ContainsExactPhrase(document.Content, phrase));
        var strongTerminologyScore = CalculateTerminologyCoverage(document, query.Terminology.StrongTerms);
        var relatedTerminologyScore = CalculateTerminologyCoverage(document, query.Terminology.RelatedTerms);

        var score =
            semanticScore * _options.SemanticWeight +
            ftsScore * _options.FtsWeight +
            titleCoverage * _options.TitleCoverageBoost +
            contextCoverage * _options.ContextCoverageBoost +
            contentCoverage * _options.ContentCoverageBoost +
            strongTerminologyScore * _options.StrongTerminologyWeight +
            relatedTerminologyScore * _options.RelatedTerminologyWeight +
            (exactPhraseMatched ? _options.ExactPhraseBoost : 0d) +
            (ftsCandidate?.AllTermsMatched == true ? _options.AllTermsMatchBoost : 0d) +
            (ftsCandidate?.PhraseMatched == true ? _options.FtsPhraseMatchBoost : 0d);

        return new SearchHitDto(
            document.ChunkId,
            document.PageId,
            document.ChunkIndex,
            document.Title,
            document.Url,
            document.SpaceKey,
            document.AncestorsPath,
            document.VersionNumber,
            document.LastModified,
            document.ContextPrefix,
            SearchTextTools.BuildSnippet(document.Content, query, _options.SnippetLength),
            score,
            semanticScore,
            ftsCandidate?.Score);
    }

    private static double CalculateTerminologyCoverage(
        SearchDocument document,
        IReadOnlyList<string> terms)
    {
        if (terms.Count == 0)
            return 0d;

        return
            SearchTextTools.CalculateCoverage(document.Title, terms) * 0.5d +
            SearchTextTools.CalculateCoverage(document.ContextPrefix, terms) * 0.3d +
            SearchTextTools.CalculateCoverage(document.Content, terms) * 0.2d;
    }

    private IReadOnlyList<SearchHitDto> ApplyPageDiversity(
        IReadOnlyList<SearchHitDto> orderedHits,
        int take)
    {
        if (_options.MaxHitsPerPage <= 0)
            return orderedHits.Take(take).ToArray();

        var selected = new List<SearchHitDto>(take);
        var pageCounts = new Dictionary<string, int>(StringComparer.Ordinal);

        foreach (var hit in orderedHits)
        {
            if (pageCounts.GetValueOrDefault(hit.PageId) >= _options.MaxHitsPerPage)
                continue;

            selected.Add(hit);
            pageCounts[hit.PageId] = pageCounts.GetValueOrDefault(hit.PageId) + 1;

            if (selected.Count == take)
                return selected;
        }

        if (selected.Count == take)
            return selected;

        foreach (var hit in orderedHits)
        {
            if (selected.Any(existing => existing.ChunkId == hit.ChunkId))
                continue;

            selected.Add(hit);
            if (selected.Count == take)
                break;
        }

        return selected;
    }
}
