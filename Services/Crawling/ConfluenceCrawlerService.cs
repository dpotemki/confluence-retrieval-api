using System.Net.Http.Headers;
using System.Text.Json;
using ConfluenceRetrievalApi.Models.Confluence;
using ConfluenceRetrievalApi.Options;
using Microsoft.Extensions.Options;

namespace ConfluenceRetrievalApi.Services.Crawling;

public sealed class ConfluenceCrawlerService : IConfluenceCrawlerService
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ConfluenceCrawlerOptions _options;
    private readonly ILogger<ConfluenceCrawlerService> _logger;

    public ConfluenceCrawlerService(
        IHttpClientFactory httpClientFactory,
        IOptions<ConfluenceCrawlerOptions> options,
        ILogger<ConfluenceCrawlerService> logger)
    {
        _httpClientFactory = httpClientFactory;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<ConfluenceDocument> CrawlAsync(CancellationToken cancellationToken = default)
    {
        ValidateOptions();

        var client = _httpClientFactory.CreateClient("ConfluenceCrawler");
        var allPages = new List<ConfluencePage>();

        var currentUrl = _options.InitialUrl;
        var requestNumber = 0;
        ConfluenceDocument? lastDocument = null;

        while (!string.IsNullOrWhiteSpace(currentUrl))
        {
            requestNumber++;
            _logger.LogInformation("Confluence request #{RequestNumber}: {Url}", requestNumber, currentUrl);

            var document = await GetDocumentAsync(client, currentUrl, cancellationToken);
            lastDocument = document;

            if (document.Results.Count == 0)
            {
                _logger.LogInformation("Confluence returned empty results at start={Start}, limit={Limit}. Crawling completed.", document.Start, document.Limit);
                break;
            }

            allPages.AddRange(document.Results);
            _logger.LogInformation("Received {BatchCount} pages. Total: {TotalCount}", document.Results.Count, allPages.Count);

            currentUrl = ResolveNextUrl(currentUrl, document);
        }

        return new ConfluenceDocument
        {
            Start = 0,
            Limit = lastDocument?.Limit ?? 0,
            Size = allPages.Count,
            Results = allPages,
            Links = lastDocument?.Links ?? new Dictionary<string, string>()
        };
    }

    private async Task<ConfluenceDocument> GetDocumentAsync(HttpClient client, string url, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        request.Headers.Add("Cookie", BuildCookieHeader());

        using var response = await client.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();

        var raw = await response.Content.ReadAsStringAsync(cancellationToken);
        var document = JsonSerializer.Deserialize<ConfluenceDocument>(raw, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });

        if (document is null)
        {
            throw new JsonException($"Cannot deserialize Confluence response for url: {url}");
        }

        return document;
    }

    private string ResolveNextUrl(string currentUrl, ConfluenceDocument document)
    {
        if (!document.Links.TryGetValue("next", out var nextLink) || string.IsNullOrWhiteSpace(nextLink))
        {
            return string.Empty;
        }

        if (Uri.TryCreate(nextLink, UriKind.Absolute, out var absoluteNext))
        {
            return absoluteNext.ToString();
        }

        if (document.Links.TryGetValue("base", out var baseUrl)
            && Uri.TryCreate(baseUrl, UriKind.Absolute, out var baseUri))
        {
            return new Uri(baseUri, nextLink).ToString();
        }

        return new Uri(new Uri(currentUrl), nextLink).ToString();
    }

    private void ValidateOptions()
    {
        if (string.IsNullOrWhiteSpace(_options.InitialUrl))
        {
            throw new InvalidOperationException("ConfluenceCrawler:InitialUrl is not configured.");
        }

        if (string.IsNullOrWhiteSpace(_options.JSessionId))
        {
            throw new InvalidOperationException("ConfluenceCrawler:JSessionId is not configured.");
        }
    }

    private string BuildCookieHeader() => $"mywork.tab.tasks=false; JSESSIONID={_options.JSessionId}";
}
