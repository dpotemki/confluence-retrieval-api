using ConfluenceRetrievalApi.Models.Confluence;

namespace ConfluenceRetrievalApi.Services.Storage;

public interface IDocumentStorageService
{
    Task ProcessAndStoreAsync(ConfluenceDocument document, CancellationToken cancellationToken = default);
}
