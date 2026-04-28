using ConfluenceRetrievalApi.Models.Confluence;

namespace ConfluenceRetrievalApi.Services.Parsing;

public interface IDocsParserService
{
    Task<ConfluenceDocument> ParseAsync(CancellationToken cancellationToken = default);
}
