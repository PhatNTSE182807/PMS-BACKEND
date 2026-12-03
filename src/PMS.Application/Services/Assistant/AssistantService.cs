using System.Runtime.CompilerServices;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;
using PMS.Application.Exceptions;
using PMS.Application.Models.Assistant;

namespace PMS.Application.Services.Assistant;

public interface IAssistantService
{
    Task<AssistantStatusModel> GetStatusAsync(CancellationToken cancellationToken);

    /// <summary>Checks the request and returns the conversation to answer; throws <see cref="BadRequestException"/>.</summary>
    IReadOnlyList<AssistantChatMessage> Validate(AssistantChatRequest request);

    /// <summary>Streams the answer to the last message of a validated conversation.</summary>
    IAsyncEnumerable<AssistantEvent> AnswerAsync(IReadOnlyList<AssistantChatMessage> conversation, CancellationToken cancellationToken);
}

/// <summary>
/// Customer chat assistant: retrieves the closest help sections and lets the model
/// answer from them only. Without a model (SearchOnly, no API key, or server unreachable) it returns the best
/// sections as they are. It never reads account data.
/// </summary>
public sealed partial class AssistantService(
    AssistantOptions options,
    IKnowledgeRetriever retriever,
    KnowledgeBase knowledge,
    ModelClient model,
    AnswerCache answers,
    LiveLotData liveLots,
    ILogger<AssistantService> logger) : IAssistantService
{
    /// <summary>A follow-up shorter than this is searched together with the previous question (or rewritten).</summary>
    private const int ShortFollowUpLength = 60;

    /// <summary>A follow-up this short almost always leans on the turn before it ("and a car?").</summary>
    private const int VeryShortFollowUpLength = 25;

    /// <summary>Longest rewritten question accepted; anything longer is not a question.</summary>
    private const int MaxRewriteLength = 300;

    /// <summary>Sections shown when there is no model to write an answer.</summary>
    private const int SearchOnlySections = 2;

    /// <summary>Cache version of an answer that used no live lot data.</summary>
    private const string NoLotData = "-";

    /// <summary>Help sections about lots, prices and directions: when one of them is found, the live lot list is added.</summary>
    private static readonly HashSet<string> LotSections = new(StringComparer.OrdinalIgnoreCase)
    {
        "pricing-and-fees.md#Where to see prices",
        "about-xxiv-parking.md#Finding a lot and checking free spaces",
        "using-the-app.md#Directions to a lot"
    };

    public async Task<AssistantStatusModel> GetStatusAsync(CancellationToken cancellationToken)
    {
        if (!options.Enabled)
            return new AssistantStatusModel { Enabled = false, Mode = AssistantModes.SearchOnly };

        await knowledge.EnsureReadyAsync(cancellationToken);
        var modelUp = options.UsesModel && await model.IsAvailableAsync(cancellationToken);
        return new AssistantStatusModel
        {
            Enabled = true,
            Mode = modelUp ? AssistantModes.Model : AssistantModes.SearchOnly,
            Sections = knowledge.Chunks.Count,
            SemanticSearch = knowledge.HasEmbeddings
        };
    }

    public IReadOnlyList<AssistantChatMessage> Validate(AssistantChatRequest request)
    {
        if (!options.Enabled)
            throw new BadRequestException("The assistant is turned off.");

        var messages = (request?.Messages ?? [])
            .Where(m => m != null && !string.IsNullOrWhiteSpace(m.Content))
            .Select(m => new AssistantChatMessage { Role = m.Role?.Trim().ToLowerInvariant(), Content = m.Content.Trim() })
            .ToList();

        if (messages.Count == 0 || messages[^1].Role != AssistantRoles.User)
            throw new BadRequestException("Type a question.");
        if (messages.Any(m => m.Role is not (AssistantRoles.User or AssistantRoles.Assistant)))
            throw new BadRequestException("A message role must be user or assistant.");
        if (messages[^1].Content.Length > options.MaxQuestionLength)
            throw new BadRequestException($"Keep the question under {options.MaxQuestionLength} characters.");

        // Older turns and very long earlier messages are dropped; they only cost time
        return messages
            .TakeLast(Math.Max(1, options.MaxHistoryMessages))
            .Select(m => m.Content.Length <= options.MaxQuestionLength * 4 ? m
                : new AssistantChatMessage { Role = m.Role, Content = m.Content[..(options.MaxQuestionLength * 4)] })
            .ToList();
    }

    public async IAsyncEnumerable<AssistantEvent> AnswerAsync(IReadOnlyList<AssistantChatMessage> conversation,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var question = conversation[^1].Content;
        // A short follow-up that leans on the last turn ("and for a motorbike?") is rewritten into a stand-alone
        // question for the search and the cache; the model still answers the whole conversation
        var rewritten = await RewriteFollowUpAsync(conversation, cancellationToken);
        var searchText = rewritten ?? SearchQuery(conversation);
        var cacheable = conversation.Count == 1 || rewritten != null;
        var cacheQuestion = rewritten ?? question;

        // The live lots and prices are only attached to questions about lots, addresses or prices: they make the
        // prompt longer, and an answer that used them is cached with their version so a new price is never served old
        var lots = AsksAboutLots(searchText) ? await liveLots.GetAsync(cancellationToken) : null;
        if (cacheable && answers.TryGet(LotVersion(lots), cacheQuestion, out var cachedAnswer, out var cachedSources))
        {
            foreach (var cached in Cached(cachedAnswer, cachedSources))
                yield return cached;
            yield break;
        }

        var retrieval = await retriever.SearchAsync(searchText, options.TopK, cancellationToken);
        // Hybrid: a section is used when it is close in meaning, or when it holds most of the question's keywords
        var context = retrieval.Semantic
            ? retrieval.Chunks.Where(c => c.Score >= options.MinScore || c.KeywordScore >= options.StrongKeywordScore).ToList()
            : retrieval.Chunks.ToList();
        if (lots == null && context.Any(c => LotSections.Contains(c.Chunk.Id)))
            lots = await liveLots.GetAsync(cancellationToken);

        // The same question in other words ("tien coc bao nhieu" after "Tiền cọc là bao nhiêu?") reuses the answer
        if (cacheable && answers.TryGetSimilar(LotVersion(lots), cacheQuestion, retrieval.QueryVector, out cachedAnswer, out cachedSources))
        {
            foreach (var cached in Cached(cachedAnswer, cachedSources))
                yield return cached;
            yield break;
        }

        var useModel = options.UsesModel && await model.IsAvailableAsync(cancellationToken);
        var sources = context
            .Select(c => new AssistantSource(c.Chunk.File, c.Chunk.Heading, c.Chunk.Title, Math.Round(c.Score, 3)))
            .ToList();
        yield return new AssistantSourcesEvent(sources, useModel ? AssistantModes.Model : AssistantModes.SearchOnly);

        if (useModel)
        {
            var answer = new StringBuilder();
            var sentAnything = false;
            Exception failure = null;
            var stream = model.StreamChatAsync(AssistantPrompt.Build(conversation, context, lots), cancellationToken)
                .GetAsyncEnumerator(cancellationToken);
            try
            {
                while (true)
                {
                    bool hasNext;
                    try
                    {
                        hasNext = await stream.MoveNextAsync();
                    }
                    catch (Exception e) when (e is HttpRequestException or TaskCanceledException && !cancellationToken.IsCancellationRequested)
                    {
                        failure = e;
                        break;
                    }
                    if (!hasNext)
                        break;
                    sentAnything = true;
                    answer.Append(stream.Current);
                    yield return new AssistantDeltaEvent(stream.Current);
                }
            }
            finally
            {
                await stream.DisposeAsync();
            }

            if (failure == null)
            {
                if (cacheable)
                    answers.Save(LotVersion(lots), cacheQuestion, retrieval.QueryVector, answer.ToString(), sources);
                yield return new AssistantDoneEvent();
                yield break;
            }

            logger.LogWarning("Assistant: the chat model failed ({Error})", failure.Message);
            if (sentAnything)
            {
                yield return new AssistantErrorEvent(VietnameseText.IsVietnamese(question)
                    ? "Câu trả lời bị ngắt giữa chừng. Bạn hỏi lại giúp mình nhé."
                    : "The answer was cut off. Please ask again.");
                yield break;
            }
        }

        // No model: hand back the closest help sections as they are, and the live lot list for lot or price questions
        lots ??= AsksAboutLots(question) ? await liveLots.GetAsync(cancellationToken) : null;
        yield return new AssistantDeltaEvent(SearchOnlyAnswer(question, context, lots, modelBusy: useModel));
        yield return new AssistantDoneEvent();
    }

    private static IEnumerable<AssistantEvent> Cached(string answer, IReadOnlyList<AssistantSource> sources)
    {
        yield return new AssistantSourcesEvent(sources, AssistantModes.Model);
        yield return new AssistantDeltaEvent(answer);
        yield return new AssistantDoneEvent();
    }

    private static string LotVersion(LiveLotSnapshot lots) => lots is { Lots: > 0 } ? lots.Version : NoLotData;

    /// <summary>"And with a deposit?" means nothing alone, so a short follow-up is searched with the question before it.</summary>
    private static string SearchQuery(IReadOnlyList<AssistantChatMessage> conversation)
    {
        var questions = conversation.Where(m => m.Role == AssistantRoles.User).Select(m => m.Content).ToList();
        var last = questions[^1];
        return questions.Count > 1 && last.Length < ShortFollowUpLength ? questions[^2] + "\n" + last : last;
    }

    private const string RewriteRules = """
        Rewrite the customer's last message as one stand-alone question about XXIV Parking that keeps its exact
        meaning, filling in what it refers to from the earlier conversation. Keep the customer's language: a
        Vietnamese message stays Vietnamese, an English one stays English. Reply with the question only: no answer,
        no quotes, no explanation. If the last message already stands alone, repeat it as it is.
        """;

    /// <summary>
    /// The stand-alone form of a short follow-up that leans on the turn before it, written by the chat model, or null
    /// when the message stands alone, there is no model, or the model did not answer in time. Costs one small call,
    /// so it is only done for short follow-ups ("còn xe máy thì sao?", "and for a car?").
    /// </summary>
    private async Task<string> RewriteFollowUpAsync(IReadOnlyList<AssistantChatMessage> conversation, CancellationToken cancellationToken)
    {
        var last = conversation[^1].Content;
        if (!options.RewriteFollowUps || conversation.Count < 2 || !LeansOnEarlierTurn(last) || !options.UsesModel
            || !await model.IsAvailableAsync(cancellationToken))
            return null;

        var transcript = new StringBuilder();
        foreach (var message in conversation.Take(conversation.Count - 1))
        {
            var text = message.Content.Length > MaxRewriteLength ? message.Content[..MaxRewriteLength] + "..." : message.Content;
            transcript.Append(message.Role == AssistantRoles.User ? "Customer: " : "Assistant: ").Append(text).Append('\n');
        }
        transcript.Append("Last message: ").Append(last);

        var rewritten = await model.CompleteAsync(
            [new ChatMessage("system", RewriteRules), new ChatMessage("user", transcript.ToString())],
            TimeSpan.FromSeconds(options.RewriteTimeoutSeconds), cancellationToken);
        var line = rewritten?.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .FirstOrDefault()?.Trim('"', '\'', ' ');
        if (string.IsNullOrWhiteSpace(line) || line.Length > MaxRewriteLength)
            return null;
        logger.LogInformation("Assistant: follow-up rewritten for the search");
        return line;
    }

    /// <summary>
    /// True for a short message that needs the turn before it: it starts like a follow-up ("còn", "thế", "and",
    /// "what about"), points back ("đó", "it", "that") or is very short. Greetings and thanks never do.
    /// </summary>
    public static bool LeansOnEarlierTurn(string message)
    {
        if (string.IsNullOrWhiteSpace(message) || message.Length >= ShortFollowUpLength || SmallTalk().IsMatch(message))
            return false;
        return message.Length < VeryShortFollowUpLength
               || FollowUpStart().IsMatch(VietnameseText.StripAccents(message))
               || PointsBack().IsMatch(message);
    }

    [GeneratedRegex(@"^\s*(hi|hello|hey|chao|chào|xin chào|cảm ơn|cám ơn|cam on|thanks|thank you|thank|ok|oke|okay|bye|tạm biệt)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex SmallTalk();

    /// <summary>How a follow-up starts ("còn", "thế", "vậy", "and", "what about"), matched on the message without accents.</summary>
    [GeneratedRegex(@"^\s*(con|the|vay|va|neu|nhung|and|or|but|what about|how about|also)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex FollowUpStart();

    /// <summary>Words that point back to the earlier turn, in Vietnamese (with accents) or English.</summary>
    [GeneratedRegex(@"\b(thì sao|thi sao|thế nào|đó|nó|cái đó|cái này|it|that|those|them)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex PointsBack();

    /// <summary>
    /// The answer without a model. A question about lots, addresses or prices starts with the live lot list (each
    /// lot's address, status, opening hours and prices), since the help files hold no lot or price. A Vietnamese
    /// question gets the wording in Vietnamese; the help sections and the lot list themselves stay English.
    /// <paramref name="modelBusy"/> is true when the chat model was tried and failed (overloaded, out of quota):
    /// the customer is then told to ask again for a full answer.
    /// </summary>
    public static string SearchOnlyAnswer(string question, IReadOnlyList<ScoredChunk> context, LiveLotSnapshot lots,
        bool modelBusy = false)
    {
        var vi = VietnameseText.IsVietnamese(question);
        var showLots = lots is { Lots: > 0 } && AsksAboutLots(question);
        var busy = !modelBusy ? ""
            : vi ? "Trợ lý AI đang quá tải nên chưa trả lời chi tiết được, bạn hỏi lại sau ít phút nhé. "
            : "The assistant is busy right now. Ask again in a minute for a full answer. ";
        if (context.Count == 0 && !showLots)
            return busy + (vi
                ? "Mình chưa tìm thấy nội dung này trong trợ giúp của XXIV Parking. Bạn thử hỏi bằng từ khác, hoặc hỏi nhân viên tại bãi nhé."
                : "I could not find this in the XXIV Parking help. Try other words, or ask the staff at the lot.");

        var answer = new StringBuilder();
        if (busy.Length > 0)
            answer.Append(busy.TrimEnd()).Append(vi ? " Trong lúc chờ, đây là thông tin liên quan:" : "").Append("\n\n");
        if (showLots)
            answer.Append(vi ? "Các bãi xe XXIV Parking và giá hiện tại:\n\n" : "XXIV Parking lots and their prices now:\n\n")
                .Append(lots.Text);
        if (context.Count > 0)
        {
            if (showLots)
                answer.Append("\n\n");
            answer.Append(vi ? "Nội dung trợ giúp của XXIV Parking (bằng Tiếng Anh):" : "Here is what the XXIV Parking help says:");
            foreach (var section in context.Take(SearchOnlySections))
                answer.Append("\n\n**").Append(section.Chunk.Heading).Append("**\n").Append(section.Chunk.Content);
        }
        return answer.ToString();
    }

    /// <summary>
    /// Words of a question about lots, where they are, how to get there, when they open or what they cost, in
    /// Vietnamese (with or without accents) or English.
    /// </summary>
    [GeneratedRegex(@"\b(giá|gia|bao nhiêu|bao nhieu|bnh|phí|phi|tiền|tien|bãi|bai|địa chỉ|dia chi|ở đâu|o dau|chỗ nào|cho nao|"
        + @"rẻ|re nhat|gần|gan|đường đi|duong di|chỉ đường|chi duong|bản đồ|ban do|mở cửa|mo cua|giờ mở|"
        + @"price|prices|fee|fees|cost|how much|cheap|cheaper|cheapest|near|nearest|lot|lots|address|where|directions|map|"
        + @"open|opening|hours)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex LotWords();

    /// <summary>True when the question asks which lots there are, where one is or what parking costs.</summary>
    public static bool AsksAboutLots(string question) =>
        !string.IsNullOrWhiteSpace(question) && LotWords().IsMatch(question);
}
