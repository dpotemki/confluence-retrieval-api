using ConfluenceRetrievalApi.Models.Rag;

namespace ConfluenceRetrievalApi.Services.Rag;

public interface IRetrievalRanker
{
    IReadOnlyList<SearchHitDto> Rank(
        RetrievalQuery query,
        ReadOnlySpan<float> queryVector,
        IReadOnlyList<SearchDocument> documents,
        IReadOnlyDictionary<int, FtsCandidate> ftsCandidates,
        int take);
}
