using System.Text.Json;
using ConfluenceRetrievalApi.Models.Confluence;

namespace ConfluenceRetrievalApi.Services.Parsing;

public sealed class DocsParserService : IDocsParserService
{
    private readonly string _docsFilePath;

    public DocsParserService(IWebHostEnvironment environment)
    {
        _docsFilePath = Path.Combine(environment.ContentRootPath, "Docs.txt");
    }

    public async Task<ConfluenceDocument> ParseAsync(CancellationToken cancellationToken = default)
    {
        if (!File.Exists(_docsFilePath))
        {
            throw new FileNotFoundException("File not found.", _docsFilePath);
        }

        var raw = await File.ReadAllTextAsync(_docsFilePath, cancellationToken);
        var parsed = JsonSerializer.Deserialize<ConfluenceDocument>(raw, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });

        if (parsed is null)
        {
            throw new JsonException("Failed to parse structured JSON from Docs.txt.");
        }

        return parsed;
    }
}
