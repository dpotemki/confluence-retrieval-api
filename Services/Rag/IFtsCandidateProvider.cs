using ConfluenceRetrievalApi.Models.Rag;

namespace ConfluenceRetrievalApi.Services.Rag;

public interface IFtsCandidateProvider
{
    Task<IReadOnlyList<FtsCandidate>> GetCandidatesAsync(
        RetrievalQuery query,
        int take,
        CancellationToken cancellationToken = default);
}
