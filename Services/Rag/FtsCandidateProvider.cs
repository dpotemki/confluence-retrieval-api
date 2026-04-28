using ConfluenceRetrievalApi.Data;
using ConfluenceRetrievalApi.Models.Rag;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ConfluenceRetrievalApi.Services.Rag;

public sealed class FtsCandidateProvider : IFtsCandidateProvider
{
    private static readonly FtsQueryPlan[] QueryPlans =
    [
        new(
            static query => SearchTextTools.BuildPhraseQuery(query),
            true,
            true,
            0.16d),
        new(
            static query => SearchTextTools.BuildAllTermsPrefixQuery(query),
            false,
            true,
            0.08d),
        new(
            static query => SearchTextTools.BuildAnyTermsPrefixQuery(query),
            false,
            false,
            0d)
    ];

    private readonly AppDbContext _dbContext;

    public FtsCandidateProvider(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<FtsCandidate>> GetCandidatesAsync(
        RetrievalQuery query,
        int take,
        CancellationToken cancellationToken = default)
    {
        if (query.Terms.Count == 0 || take <= 0)
            return [];

        var candidates = new Dictionary<int, FtsCandidate>();

        await using var connection = new SqliteConnection(_dbContext.Database.GetDbConnection().ConnectionString);
        await connection.OpenAsync(cancellationToken);

        foreach (var plan in QueryPlans)
        {
            var ftsQuery = plan.QueryFactory(query);
            if (string.IsNullOrWhiteSpace(ftsQuery))
                continue;

            await using var command = connection.CreateCommand();
            command.CommandText =
                """
                SELECT ChunkId, bm25(ChunksFts, 4.0, 1.0, 2.5) AS Rank
                FROM ChunksFts
                WHERE ChunksFts MATCH $query
                ORDER BY Rank
                LIMIT $take;
                """;

            command.Parameters.AddWithValue("$query", ftsQuery);
            command.Parameters.AddWithValue("$take", take);

            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                var chunkId = reader.GetInt32(0);
                var bm25 = reader.IsDBNull(1) ? 0d : reader.GetDouble(1);
                var score = ConvertBm25ToScore(bm25) + plan.Bonus;

                if (candidates.TryGetValue(chunkId, out var existing))
                {
                    candidates[chunkId] = existing with
                    {
                        Score = Math.Max(existing.Score, score),
                        PhraseMatched = existing.PhraseMatched || plan.PhraseMatched,
                        AllTermsMatched = existing.AllTermsMatched || plan.AllTermsMatched
                    };

                    continue;
                }

                candidates[chunkId] = new FtsCandidate(
                    chunkId,
                    score,
                    plan.PhraseMatched,
                    plan.AllTermsMatched);
            }
        }

        return candidates.Values
            .OrderByDescending(static candidate => candidate.Score)
            .Take(take)
            .ToArray();
    }

    private static double ConvertBm25ToScore(double bm25)
    {
        var positive = Math.Max(0d, -bm25);
        return positive / (1d + positive);
    }

    private sealed record FtsQueryPlan(
        Func<RetrievalQuery, string> QueryFactory,
        bool PhraseMatched,
        bool AllTermsMatched,
        double Bonus);
}
