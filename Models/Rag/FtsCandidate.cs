namespace ConfluenceRetrievalApi.Models.Rag;

public sealed record FtsCandidate(
    int ChunkId,
    double Score,
    bool PhraseMatched,
    bool AllTermsMatched);
