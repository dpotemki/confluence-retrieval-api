namespace ConfluenceRetrievalApi.Services.Indexing;

public interface IRagBootstrapper
{
    Task EnsureReadyAsync(CancellationToken cancellationToken = default);
}
