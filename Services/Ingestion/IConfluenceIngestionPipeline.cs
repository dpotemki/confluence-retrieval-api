using ConfluenceRetrievalApi.Models.Rag;

namespace ConfluenceRetrievalApi.Services.Ingestion;

public interface IConfluenceIngestionPipeline
{
    Task<IngestionResponse> RunAsync(CancellationToken cancellationToken = default);
}
