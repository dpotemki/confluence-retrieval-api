namespace ConfluenceRetrievalApi.Services.Cleaning;

public interface IContentCleanerService
{
    string Clean(string confluenceStorageHtml);
}
