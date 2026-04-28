using ConfluenceRetrievalApi.Data;
using ConfluenceRetrievalApi.Models.Rag;
using ConfluenceRetrievalApi.Options;
using ConfluenceRetrievalApi.Services.Chunking;
using ConfluenceRetrievalApi.Services.Cleaning;
using ConfluenceRetrievalApi.Services.Crawling;
using ConfluenceRetrievalApi.Services.Embeddings;
using ConfluenceRetrievalApi.Services.Indexing;
using ConfluenceRetrievalApi.Services.Ingestion;
using ConfluenceRetrievalApi.Services.Parsing;
using ConfluenceRetrievalApi.Services.Rag;
using ConfluenceRetrievalApi.Services.Storage;
using Microsoft.Extensions.AI;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using OllamaSharp;

var builder = WebApplication.CreateBuilder(args);

// Options
builder.Services.Configure<ConfluenceCrawlerOptions>(
    builder.Configuration.GetSection(ConfluenceCrawlerOptions.SectionName));
builder.Services.Configure<ChunkingOptions>(
    builder.Configuration.GetSection(ChunkingOptions.SectionName));
builder.Services.Configure<OllamaOptions>(
    builder.Configuration.GetSection(OllamaOptions.SectionName));
builder.Services.Configure<RetrievalOptions>(
    builder.Configuration.GetSection(RetrievalOptions.SectionName));
builder.Services.Configure<RagAnswerOptions>(
    builder.Configuration.GetSection(RagAnswerOptions.SectionName));

// Database
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Sqlite")));

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new()
    {
        Title = "Confluence Retrieval API",
        Version = "v1",
        Description = "Local retrieval-first RAG API for Confluence chunks stored in SQLite."
    });
});

// HttpClient
builder.Services.AddHttpClient("ConfluenceCrawler", client =>
{
    client.Timeout = TimeSpan.FromSeconds(60);
})
.ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
{
    PooledConnectionLifetime = TimeSpan.FromMinutes(1),
    PooledConnectionIdleTimeout = TimeSpan.FromMinutes(1),
    SslOptions = new System.Net.Security.SslClientAuthenticationOptions
    {
        RemoteCertificateValidationCallback = (_, _, _, _) => true
    }
});

// Services
builder.Services.AddSingleton<IDocsParserService, DocsParserService>();
builder.Services.AddSingleton<IConfluenceCrawlerService, ConfluenceCrawlerService>();
builder.Services.AddSingleton<IContentCleanerService, ContentCleanerService>();
builder.Services.AddSingleton<IChunkingService, ChunkingService>();
builder.Services.AddSingleton<IEmbeddingGenerator<string, Embedding<float>>>(serviceProvider =>
{
    var options = serviceProvider.GetRequiredService<IOptions<OllamaOptions>>().Value;
    return new OllamaApiClient(new Uri(options.BaseUrl), options.EmbeddingModel);
});
builder.Services.AddSingleton<IChatClient>(serviceProvider =>
{
    var options = serviceProvider.GetRequiredService<IOptions<OllamaOptions>>().Value;
    return new OllamaApiClient(new Uri(options.BaseUrl), options.ChatModel);
});
builder.Services.AddSingleton<IOllamaEmbeddingService, OllamaEmbeddingService>();
builder.Services.AddScoped<IDocumentStorageService, DocumentStorageService>();
builder.Services.AddScoped<IChunkIndexingService, ChunkIndexingService>();
builder.Services.AddScoped<IRagBootstrapper, RagBootstrapper>();
builder.Services.AddSingleton<ITerminologyService, TerminologyService>();
builder.Services.AddScoped<IFtsCandidateProvider, FtsCandidateProvider>();
builder.Services.AddScoped<IRetrievalRanker, RetrievalRanker>();
builder.Services.AddScoped<IRetrievalService, RetrievalService>();
builder.Services.AddScoped<IRagAnswerService, RagAnswerService>();
builder.Services.AddScoped<IConfluenceIngestionPipeline, ConfluenceIngestionPipeline>();

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/swagger/v1/swagger.json", "Confluence Retrieval API v1");
    options.DocumentTitle = "Confluence Retrieval API";
    options.RoutePrefix = "swagger";
});

var logger = app.Services.GetRequiredService<ILoggerFactory>().CreateLogger("Startup");

try
{
    using (var scope = app.Services.CreateScope())
    {
        var bootstrapper = scope.ServiceProvider.GetRequiredService<IRagBootstrapper>();
        await bootstrapper.EnsureReadyAsync();
    }
}
catch (Exception exception)
{
    logger.LogError(exception, "Startup initialization failed");
    throw;
}

if (args.Contains("--ingest", StringComparer.OrdinalIgnoreCase))
{
    using var scope = app.Services.CreateScope();
    var pipeline = scope.ServiceProvider.GetRequiredService<IConfluenceIngestionPipeline>();
    var result = await pipeline.RunAsync();
    logger.LogInformation(
        "Ingestion completed: {PageCount} pages, {ChunkCount} chunks, {EmbeddedCount} embeddings",
        result.PageCount,
        result.ChunkCount,
        result.Indexing.EmbeddedChunkCount);
    return;
}

if (args.Contains("--reindex", StringComparer.OrdinalIgnoreCase))
{
    using var scope = app.Services.CreateScope();
    var indexingService = scope.ServiceProvider.GetRequiredService<IChunkIndexingService>();
    var result = await indexingService.RebuildAsync();
    logger.LogInformation(
        "Reindex completed: {ChunkCount} chunks, {EmbeddedCount} embeddings, {FtsCount} fts documents",
        result.ChunkCount,
        result.EmbeddedChunkCount,
        result.FtsDocumentCount);
    return;
}

app.MapGet("/", () => Results.Redirect("/swagger"))
    .WithTags("Meta")
    .ExcludeFromDescription();

app.MapGet("/api/health", async (AppDbContext dbContext, CancellationToken cancellationToken) =>
{
    var canConnect = await dbContext.Database.CanConnectAsync(cancellationToken);
    var pageCount = canConnect ? await dbContext.Pages.CountAsync(cancellationToken) : 0;
    var chunkCount = canConnect ? await dbContext.Chunks.CountAsync(cancellationToken) : 0;
    var embeddingCount = canConnect ? await dbContext.ChunkEmbeddings.CountAsync(cancellationToken) : 0;

    return Results.Ok(new
    {
        status = canConnect ? "ok" : "unavailable",
        pageCount,
        chunkCount,
        embeddingCount
    });
})
.WithName("Health")
.WithTags("Meta")
.WithSummary("Returns API and SQLite index health.");

app.MapPost("/api/retrieval/search", async (
    SearchRequest request,
    IRetrievalService retrievalService,
    CancellationToken cancellationToken) =>
{
    var response = await retrievalService.SearchAsync(request, cancellationToken);
    return Results.Ok(response);
})
.WithName("SearchChunks")
.WithTags("Retrieval")
.WithSummary("Finds the best matching Confluence chunks.")
.WithDescription("Uses hybrid retrieval when requested: FTS5 shortlist followed by embeddings rerank.");

app.MapPost("/api/retrieval/answer", async (
    AnswerRequest request,
    IRagAnswerService answerService,
    CancellationToken cancellationToken) =>
{
    var response = await answerService.AnswerAsync(request, cancellationToken);
    return Results.Ok(response);
})
.WithName("AnswerFromChunks")
.WithTags("Retrieval")
.WithSummary("Builds a short answer grounded only in retrieved chunks.");

app.MapPost("/api/admin/reindex", async (
    IChunkIndexingService indexingService,
    CancellationToken cancellationToken) =>
{
    var response = await indexingService.RebuildAsync(cancellationToken);
    return Results.Ok(response);
})
.WithName("RebuildIndexes")
.WithTags("Admin")
.WithSummary("Rebuilds embeddings and FTS5 indexes from existing chunks.");

app.MapPost("/api/admin/ingest", async (
    IConfluenceIngestionPipeline pipeline,
    CancellationToken cancellationToken) =>
{
    var response = await pipeline.RunAsync(cancellationToken);
    return Results.Ok(response);
})
.WithName("RunIngestion")
.WithTags("Admin")
.WithSummary("Runs Confluence crawl, chunk storage and full reindex.");

app.Run();
