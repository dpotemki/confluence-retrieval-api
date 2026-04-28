using ConfluenceRetrievalApi.Options;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;

namespace ConfluenceRetrievalApi.Services.Chunking;

/// <summary>
/// Splits cleaned text into chunks using a sliding window with paragraph-aware boundaries and overlap.
/// Large paragraphs are split by sentences to guarantee no chunk exceeds MaxChunkSize.
/// Sentences and paragraphs are never cut mid-word.
/// </summary>
public sealed partial class ChunkingService : IChunkingService
{
    private readonly ChunkingOptions _options;

    public ChunkingService(IOptions<ChunkingOptions> options)
    {
        _options = options.Value;
    }

    public IReadOnlyList<string> Split(string cleanedText)
    {
        if (string.IsNullOrWhiteSpace(cleanedText))
            return [];

        if (cleanedText.Length <= _options.MaxChunkSize)
            return [cleanedText];

        // Step 1: split into paragraphs, then break oversized paragraphs into sentences
        var segments = SplitIntoSegments(cleanedText);

        if (segments.Count == 0)
            return [];

        // Step 2: greedy accumulation with overlap
        var chunks = new List<string>();
        var currentStart = 0;

        while (currentStart < segments.Count)
        {
            var (chunk, endIndex) = BuildChunk(segments, currentStart);
            chunks.Add(chunk);

            if (endIndex >= segments.Count - 1)
                break;

            // Calculate overlap: walk back from endIndex until we reach ~Overlap chars
            var overlapStart = FindOverlapStart(segments, currentStart, endIndex);

            // Always advance at least one segment past the previous start
            currentStart = Math.Max(overlapStart, currentStart + 1);
        }

        // Merge last chunk if it's too small
        if (chunks.Count > 1 && chunks[^1].Length < _options.MinChunkSize)
        {
            chunks[^2] = chunks[^2] + "\n\n" + chunks[^1];
            chunks.RemoveAt(chunks.Count - 1);
        }

        return chunks;
    }

    /// <summary>
    /// Splits text into paragraphs. Paragraphs exceeding MaxChunkSize are further split by sentences.
    /// This guarantees every segment fits into a single chunk.
    /// </summary>
    private List<string> SplitIntoSegments(string text)
    {
        var paragraphs = text
            .Split("\n\n", StringSplitOptions.RemoveEmptyEntries)
            .Select(p => p.Trim())
            .Where(p => p.Length > 0);

        var segments = new List<string>();

        foreach (var paragraph in paragraphs)
        {
            if (paragraph.Length <= _options.MaxChunkSize)
            {
                segments.Add(paragraph);
                continue;
            }

            // Oversized paragraph � split by sentences
            var sentences = SplitBySentences(paragraph);

            foreach (var sentence in sentences)
            {
                if (sentence.Length <= _options.MaxChunkSize)
                {
                    segments.Add(sentence);
                    continue;
                }

                // Extremely long sentence � hard split by words, never mid-word
                segments.AddRange(SplitByWords(sentence, _options.MaxChunkSize));
            }
        }

        return segments;
    }

    /// <summary>
    /// Splits text by sentence boundaries: ". ", ".\n", "? ", "! " and similar.
    /// Keeps the delimiter at the end of the sentence (not the beginning of the next).
    /// </summary>
    private static List<string> SplitBySentences(string text)
    {
        var parts = SentenceBoundaryRegex().Split(text);
        var sentences = new List<string>();
        var current = string.Empty;

        foreach (var part in parts)
        {
            if (string.IsNullOrEmpty(part))
                continue;

            current += part;

            // If part ends with sentence-ending punctuation, flush
            if (part.Length > 0 && ".!?;".Contains(part[^1]))
                continue; // delimiter part � will be flushed on next iteration

            if (current.Trim().Length > 0)
            {
                sentences.Add(current.Trim());
                current = string.Empty;
            }
        }

        if (current.Trim().Length > 0)
            sentences.Add(current.Trim());

        return sentences;
    }

    /// <summary>
    /// Last resort: splits text by word boundaries to fit within maxLength.
    /// Never cuts a word in half.
    /// </summary>
    private static List<string> SplitByWords(string text, int maxLength)
    {
        var words = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var result = new List<string>();
        var current = string.Empty;

        foreach (var word in words)
        {
            var candidate = current.Length == 0 ? word : current + " " + word;

            if (candidate.Length > maxLength && current.Length > 0)
            {
                result.Add(current);
                current = word;
            }
            else
            {
                current = candidate;
            }
        }

        if (current.Length > 0)
            result.Add(current);

        return result;
    }

    private (string chunk, int endIndex) BuildChunk(List<string> segments, int startIndex)
    {
        var length = 0;
        var endIndex = startIndex;

        for (var i = startIndex; i < segments.Count; i++)
        {
            var separator = i > startIndex ? 2 : 0; // "\n\n"
            var addition = segments[i].Length + separator;

            if (length + addition > _options.MaxChunkSize && i > startIndex)
                break;

            length += addition;
            endIndex = i;
        }

        var chunk = string.Join("\n\n", segments.Skip(startIndex).Take(endIndex - startIndex + 1));
        return (chunk, endIndex);
    }

    /// <summary>
    /// Walks backward from endIndex to find where overlap should start.
    /// Returns an index such that segments[index..endIndex] have total length ~= Overlap.
    /// </summary>
    private int FindOverlapStart(List<string> segments, int previousStart, int endIndex)
    {
        var accumulated = 0;
        var start = endIndex;

        for (var i = endIndex; i > previousStart; i--)
        {
            accumulated += segments[i].Length + 2;
            start = i;

            if (accumulated >= _options.Overlap)
                break;
        }

        return start;
    }

    [GeneratedRegex(@"(?<=[.!?;])\s+", RegexOptions.Compiled)]
    private static partial Regex SentenceBoundaryRegex();
}

