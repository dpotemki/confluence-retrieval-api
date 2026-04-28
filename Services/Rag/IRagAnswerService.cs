using ConfluenceRetrievalApi.Models.Rag;

namespace ConfluenceRetrievalApi.Services.Rag;

public interface IRagAnswerService
{
    Task<AnswerResponse> AnswerAsync(AnswerRequest request, CancellationToken cancellationToken = default);
}
