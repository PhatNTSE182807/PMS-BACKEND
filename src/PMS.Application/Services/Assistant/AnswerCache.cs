using System.Collections.Concurrent;
using System.Text.RegularExpressions;
using PMS.Application.Models.Assistant;

namespace PMS.Application.Services.Assistant;

/// <summary>
/// Remembers recent answers to stand-alone questions, so a question asked again, such as a suggested question in
/// the chat, is answered at once without calling the chat model. A question is found by its wording or, after the
/// search, by meaning: a cached question whose vector is very close (<see cref="AssistantOptions.SimilarAnswerMinScore"/>)
/// in the same language and with the same numbers ("tien coc bao nhieu" and "tiền cọc là bao nhiêu?"). Each answer
/// is saved with the version of the live lot data it used ("-" when it used none), so a new lot or price is never
/// answered from an old reply. The help files only change with a restart, which empties the cache.
/// </summary>
public sealed partial class AnswerCache(AssistantOptions options, TimeProvider clock)
{
    /// <summary>Most answers kept; the oldest go first when it is full.</summary>
    private const int Capacity = 300;

    private readonly ConcurrentDictionary<string, Entry> _entries = new();

    public bool IsEnabled => options.AnswerCacheMinutes > 0;

    /// <summary>The answer to the same question in the same words, saved with the same live data version.</summary>
    public bool TryGet(string version, string question, out string answer, out IReadOnlyList<AssistantSource> sources)
    {
        answer = null;
        sources = [];
        if (!IsEnabled || !_entries.TryGetValue(EntryKey(version, question), out var entry) || !Fresh(entry))
            return false;
        answer = entry.Answer;
        sources = entry.Sources;
        return true;
    }

    /// <summary>The answer to the closest cached question with the same meaning, language, numbers and live data version.</summary>
    public bool TryGetSimilar(string version, string question, float[] vector, out string answer, out IReadOnlyList<AssistantSource> sources)
    {
        answer = null;
        sources = [];
        if (!IsEnabled || vector == null || options.SimilarAnswerMinScore <= 0)
            return false;

        var language = Language(question);
        var numbers = Numbers(question);
        Entry best = null;
        var bestScore = options.SimilarAnswerMinScore;
        foreach (var entry in _entries.Values)
        {
            if (entry.Version != version || entry.Vector == null || entry.Language != language || entry.Numbers != numbers || !Fresh(entry))
                continue;
            var score = Cosine(vector, entry.Vector);
            if (score >= bestScore)
            {
                best = entry;
                bestScore = score;
            }
        }
        if (best == null)
            return false;
        answer = best.Answer;
        sources = best.Sources;
        return true;
    }

    public void Save(string version, string question, float[] vector, string answer, IReadOnlyList<AssistantSource> sources)
    {
        if (!IsEnabled || string.IsNullOrWhiteSpace(answer))
            return;
        // An English answer to a Vietnamese question is a model slip: cached, it would be served to every
        // similar Vietnamese question until it expires
        if (Language(question) == "vi" && Language(answer) != "vi")
            return;
        if (_entries.Count >= Capacity)
        {
            foreach (var oldest in _entries.OrderBy(e => e.Value.SavedAt).Take(Capacity / 10).ToList())
                _entries.TryRemove(oldest.Key, out _);
        }
        _entries[EntryKey(version, question)] =
            new Entry(version, answer, sources, vector, Language(question), Numbers(question), clock.GetUtcNow());
    }

    /// <summary>"How much is the deposit?" and "how much is the  deposit" are the same question.</summary>
    public static string Key(string question) =>
        Spaces().Replace(question.Trim().TrimEnd('?', '.', '!', ' ').ToLowerInvariant(), " ");

    /// <summary>
    /// "vi" for Vietnamese (with or without accents), "en" otherwise. A cached Vietnamese answer is never given to an
    /// English question with the same meaning, and the other way round.
    /// </summary>
    public static string Language(string text) =>
        VietnameseText.IsVietnamese(text) ? "vi" : "en";

    private bool Fresh(Entry entry) =>
        clock.GetUtcNow() - entry.SavedAt <= TimeSpan.FromMinutes(options.AnswerCacheMinutes);

    private static string EntryKey(string version, string question) => $"{version} {Key(question)}";

    /// <summary>The numbers of a question in order ("2 hours", "4-seat"): questions that differ only by a number have different answers.</summary>
    private static string Numbers(string question) =>
        string.Join(",", Digits().Matches(question).Select(m => m.Value));

    internal static double Cosine(float[] a, float[] b)
    {
        if (a == null || b == null || a.Length != b.Length)
            return 0;
        double dot = 0, na = 0, nb = 0;
        for (var i = 0; i < a.Length; i++)
        {
            dot += a[i] * b[i];
            na += a[i] * a[i];
            nb += b[i] * b[i];
        }
        return na == 0 || nb == 0 ? 0 : dot / (Math.Sqrt(na) * Math.Sqrt(nb));
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces();

    [GeneratedRegex(@"\d+")]
    private static partial Regex Digits();

    private sealed record Entry(
        string Version,
        string Answer,
        IReadOnlyList<AssistantSource> Sources,
        float[] Vector,
        string Language,
        string Numbers,
        DateTimeOffset SavedAt);
}
