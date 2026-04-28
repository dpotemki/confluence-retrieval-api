using ConfluenceRetrievalApi.Models.Confluence;

namespace ConfluenceRetrievalApi.Services.Crawling;

public interface IConfluenceCrawlerService
{
    Task<ConfluenceDocument> CrawlAsync(CancellationToken cancellationToken = default);
}
