namespace ConfluenceRetrievalApi.Options;

public sealed class ConfluenceCrawlerOptions
{
    public const string SectionName = "ConfluenceCrawler";

    public string InitialUrl { get; init; } = string.Empty;

    public string JSessionId { get; init; } = string.Empty;
}
