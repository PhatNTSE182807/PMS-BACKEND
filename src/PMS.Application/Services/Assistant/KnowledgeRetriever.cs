using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;
using PMS.Application.Models.Assistant;

namespace PMS.Application.Services.Assistant;

/// <summary>Finds the help sections closest to a question.</summary>
public interface IKnowledgeRetriever
{
    Task<RetrievalResult> SearchAsync(string query, int take, CancellationToken cancellationToken);
}

/// <summary>
/// Hybrid search: by meaning (cosine similarity of embeddings) plus keywords, so a section that holds the exact
/// words of the question ranks higher even when its embedding is only close. Vietnamese questions get the English
/// help words of their parking terms first (<see cref="VietnameseText.WithEnglishTerms"/>), which matters for
/// questions typed without accents. Without embeddings, or while the model server is down, it searches by keywords
/// only, so the assistant keeps working.
/// </summary>
public sealed class KnowledgeRetriever(
    KnowledgeBase knowledge,
    ModelClient model,
    AssistantOptions options,
    TimeProvider clock,
    ILogger<KnowledgeRetriever> logger) : IKnowledgeRetriever
{
    /// <summary>After a failed embedding call, questions go straight to keyword search for this long instead of waiting on the same error.</summary>
    private static readonly TimeSpan PauseAfterFailure = TimeSpan.FromSeconds(30);

    /// <summary>Most question vectors kept; the cache is emptied when it is full.</summary>
    private const int QueryCacheCapacity = 500;

    private DateTimeOffset _semanticPausedUntil = DateTimeOffset.MinValue;

    /// <summary>Vectors of questions already seen, so asking again skips the embedding call (about 0.4 s).</summary>
    private readonly System.Collections.Concurrent.ConcurrentDictionary<string, float[]> _queryVectors = new();

    public async Task<RetrievalResult> SearchAsync(string query, int take, CancellationToken cancellationToken)
    {
        await knowledge.EnsureReadyAsync(cancellationToken);
        var chunks = knowledge.Chunks;
        // Keyword share of every section, with the English words of the Vietnamese terms added to the question
        var keywords = KeywordSearch.Scores(chunks, VietnameseText.WithEnglishTerms(query));

        // The availability check is cached, so a server that is down costs no wait here
        if (knowledge.HasEmbeddings && clock.GetUtcNow() >= _semanticPausedUntil && await model.IsAvailableAsync(cancellationToken))
        {
            try
            {
                var key = AnswerCache.Key(query);
                if (!_queryVectors.TryGetValue(key, out var vector))
                {
                    vector = (await model.EmbedAsync([query], cancellationToken))[0];
                    if (_queryVectors.Count >= QueryCacheCapacity)
                        _queryVectors.Clear();
                    _queryVectors[key] = vector;
                }
                // Ranked by meaning plus a share of the keyword match; Score stays the cosine for the MinScore check
                var ranked = chunks
                    .Select((c, i) => new ScoredChunk(c, AnswerCache.Cosine(vector, c.Embedding), keywords[i]))
                    .OrderByDescending(s => s.Score + options.KeywordWeight * s.KeywordScore)
                    .Take(take)
                    .ToList();
                return new RetrievalResult(ranked, Semantic: true, vector);
            }
            catch (Exception e) when (e is HttpRequestException or TaskCanceledException && !cancellationToken.IsCancellationRequested)
            {
                _semanticPausedUntil = clock.GetUtcNow() + PauseAfterFailure;
                logger.LogWarning("Assistant: embedding the question failed, keyword search is used for {Seconds} s ({Error})",
                    PauseAfterFailure.TotalSeconds, e.Message);
            }
        }
        var byKeyword = chunks
            .Select((c, i) => new ScoredChunk(c, keywords[i], keywords[i]))
            .Where(s => s.Score > 0)
            .OrderByDescending(s => s.Score)
            .Take(take)
            .ToList();
        return new RetrievalResult(byKeyword, Semantic: false);
    }
}

/// <summary>Keyword fallback: sums the inverse document frequency of the query words found in a section.</summary>
public static partial class KeywordSearch
{
    private static readonly HashSet<string> StopWords =
    [
        "a", "an", "and", "are", "can", "do", "does", "for", "how", "i", "if", "in", "is", "it", "my", "of", "on",
        "or", "the", "to", "what", "when", "where", "which", "why", "with", "you", "your", "me", "be", "at", "there"
    ];

    public static IReadOnlyList<ScoredChunk> Rank(IReadOnlyList<KnowledgeChunk> chunks, string query, int take)
    {
        var scores = Scores(chunks, query);
        return chunks
            .Select((c, i) => new ScoredChunk(c, scores[i], scores[i]))
            .Where(s => s.Score > 0)
            .OrderByDescending(s => s.Score)
            .Take(take)
            .ToList();
    }

    /// <summary>
    /// For each section, the share (0 to 1) of the question's keywords it contains, weighted by how rare each word
    /// is. Words found in no section at all (Vietnamese words next to their English terms, typos) are ignored, so
    /// they do not lower every score.
    /// </summary>
    public static double[] Scores(IReadOnlyList<KnowledgeChunk> chunks, string query)
    {
        var scores = new double[chunks.Count];
        if (chunks.Count == 0 || string.IsNullOrWhiteSpace(query))
            return scores;

        var documents = chunks.Select(c => Tokens(c.EmbeddingText).ToHashSet()).ToList();
        var terms = Tokens(query)
            .Where(t => !StopWords.Contains(t))
            .Distinct()
            .Select(t => (Term: t, Found: documents.Count(d => d.Contains(t))))
            .Where(t => t.Found > 0)
            .ToList();
        if (terms.Count == 0)
            return scores;

        var idf = terms.ToDictionary(t => t.Term, t => Math.Log(1 + chunks.Count / (1.0 + t.Found)));
        var best = idf.Values.Sum();
        for (var i = 0; i < chunks.Count; i++)
            scores[i] = terms.Where(t => documents[i].Contains(t.Term)).Sum(t => idf[t.Term]) / best;
        return scores;
    }

    private static IEnumerable<string> Tokens(string text) =>
        WordPattern().Matches(text.ToLowerInvariant()).Select(m => m.Value);

    [GeneratedRegex(@"[\p{L}\p{N}]+")]
    private static partial Regex WordPattern();
}
