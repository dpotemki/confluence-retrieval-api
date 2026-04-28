using ConfluenceRetrievalApi.Models.Rag;

namespace ConfluenceRetrievalApi.Services.Indexing;

public interface IChunkIndexingService
{
    Task<IndexingResult> RebuildAsync(CancellationToken cancellationToken = default);
}
