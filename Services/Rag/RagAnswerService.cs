using System.Text;
using ConfluenceRetrievalApi.Models.Rag;
using ConfluenceRetrievalApi.Options;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Options;

namespace ConfluenceRetrievalApi.Services.Rag;

public sealed class RagAnswerService : IRagAnswerService
{
    private readonly IChatClient _chatClient;
    private readonly IRetrievalService _retrievalService;
    private readonly RagAnswerOptions _options;

    public RagAnswerService(
        IChatClient chatClient,
        IRetrievalService retrievalService,
        IOptions<RagAnswerOptions> options)
    {
        _chatClient = chatClient;
        _retrievalService = retrievalService;
        _options = options.Value;
    }

    public async Task<AnswerResponse> AnswerAsync(AnswerRequest request, CancellationToken cancellationToken = default)
    {
        var searchResponse = await _retrievalService.SearchAsync(
            new SearchRequest
            {
                Query = request.Query,
                Take = request.Take,
                UseHybrid = request.UseHybrid
            },
            cancellationToken);

        if (searchResponse.Hits.Count == 0)
            return new AnswerResponse(request.Query, null, searchResponse.RetrievalMode, searchResponse.RequestedTake, searchResponse.Hits);

        var contextHits = SelectPromptHits(request.Query, searchResponse.Hits);
        var prompt = BuildPrompt(request.Query, contextHits);

        var response = await _chatClient.GetResponseAsync(
            [
                new ChatMessage(ChatRole.System, _options.SystemPrompt),
                new ChatMessage(ChatRole.User, prompt)
            ],
            cancellationToken: cancellationToken);

        return new AnswerResponse(
            request.Query,
            response.Text.Trim(),
            searchResponse.RetrievalMode,
            searchResponse.RequestedTake,
            searchResponse.Hits);
    }

    private string BuildPrompt(string query, IReadOnlyList<SearchHitDto> hits)
    {
        var builder = new StringBuilder();
        builder.AppendLine($"{_options.QuestionLabel}: {query}");
        builder.AppendLine();
        builder.AppendLine($"{_options.FragmentsLabel}:");

        for (var i = 0; i < hits.Count; i++)
        {
            var hit = hits[i];
            builder.AppendLine($"[{i + 1}] {_options.TitleLabel}: {hit.Title}");
            builder.AppendLine($"[{i + 1}] {_options.UrlLabel}: {hit.Url}");
            builder.AppendLine($"[{i + 1}] {_options.MetadataLabel}: Space={hit.SpaceKey}; Path={hit.AncestorsPath}; Version={hit.VersionNumber}; LastModified={hit.LastModified}");
            builder.AppendLine($"[{i + 1}] {_options.ContextLabel}: {hit.ContextPrefix}");
            builder.AppendLine($"[{i + 1}] {_options.SnippetLabel}: {hit.Snippet}");
            builder.AppendLine();
        }

        builder.AppendLine(_options.PromptFooterInstruction);
        return builder.ToString();
    }

    private IReadOnlyList<SearchHitDto> SelectPromptHits(
        string query,
        IReadOnlyList<SearchHitDto> hits)
    {
        if (hits.Count <= 1)
            return hits;

        var analyzedQuery = SearchTextTools.Analyze(query);
        if (analyzedQuery.Terms.Count == 0)
            return hits.Take(_options.MaxPromptHits).ToArray();

        var ranked = hits
            .Select(hit => new
            {
                Hit = hit,
                MatchedTerms = SearchTextTools.CountMatchedTerms(
                    $"{hit.Title} {hit.ContextPrefix} {hit.Snippet}",
                    analyzedQuery.Terms)
            })
            .ToArray();

        var maxMatchedTerms = ranked.Max(static item => item.MatchedTerms);
        if (maxMatchedTerms <= 0)
            return hits.Take(_options.MaxPromptHits).ToArray();

        var selected = ranked
            .Where(item => item.MatchedTerms == maxMatchedTerms)
            .OrderByDescending(item => item.Hit.Score)
            .ThenByDescending(item => item.Hit.SemanticScore)
            .Take(_options.MaxPromptHits)
            .Select(static item => item.Hit)
            .ToArray();

        return selected.Length > 0
            ? selected
            : hits.Take(_options.MaxPromptHits).ToArray();
    }
}
