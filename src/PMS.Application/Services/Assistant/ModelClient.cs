using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Runtime.CompilerServices;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using PMS.Application.Models.Assistant;

namespace PMS.Application.Services.Assistant;

/// <summary>
/// Client for an OpenAI-compatible API (<c>/models</c>, <c>/embeddings</c>, streamed
/// <c>/chat/completions</c>). Gemini serves it under
/// <c>/v1beta/openai/</c>; any other OpenAI-compatible server works through the same client.
/// </summary>
public sealed class ModelClient(
    IHttpClientFactory httpClientFactory,
    AssistantOptions options,
    TimeProvider clock,
    ILogger<ModelClient> logger)
{
    public const string HttpClientName = "assistant-model";

    /// <summary>The availability check is cached so a busy chat does not call /models every time.</summary>
    private static readonly TimeSpan AvailabilityCache = TimeSpan.FromSeconds(30);

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private bool _available;
    private DateTimeOffset _checkedAt = DateTimeOffset.MinValue;

    /// <summary>Longest wait for the availability check; an unreachable server is then treated as down.</summary>
    private static readonly TimeSpan AvailabilityTimeout = TimeSpan.FromSeconds(3);

    /// <summary>True when the model server answers; never throws.</summary>
    public async Task<bool> IsAvailableAsync(CancellationToken cancellationToken)
    {
        if (!options.UsesModel)
            return false;
        if (clock.GetUtcNow() - _checkedAt < AvailabilityCache)
            return _available;

        // Not tied to the caller's request: if the visitor leaves, the result is still cached for the next one
        var check = CheckAvailabilityAsync();
        return await check.WaitAsync(cancellationToken);
    }

    private async Task<bool> CheckAvailabilityAsync()
    {
        bool available;
        try
        {
            using var timeout = new CancellationTokenSource(AvailabilityTimeout);
            using var response = await CreateClient().GetAsync("models", timeout.Token);
            available = response.IsSuccessStatusCode;
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException)
        {
            available = false;
        }
        _available = available;
        _checkedAt = clock.GetUtcNow();
        return available;
    }

    /// <summary>Wait before the second try of an embedding call that hit a short outage.</summary>
    private static readonly TimeSpan EmbedRetryDelay = TimeSpan.FromSeconds(1);

    /// <summary>
    /// One vector per input, in the same order. A momentary outage (429 or 5xx, common on the free
    /// tier) is tried once more before the caller falls back to keyword search.
    /// </summary>
    public async Task<float[][]> EmbedAsync(IReadOnlyList<string> inputs, CancellationToken cancellationToken)
    {
        var response = await PostEmbeddingsAsync(inputs, cancellationToken);
        if ((int)response.StatusCode is 429 or >= 500)
        {
            logger.LogInformation("Assistant: embedding returned {Status}, trying once more", (int)response.StatusCode);
            response.Dispose();
            await Task.Delay(EmbedRetryDelay, cancellationToken);
            response = await PostEmbeddingsAsync(inputs, cancellationToken);
        }

        using var _ = response;
        await EnsureSuccessAsync(response, cancellationToken);
        var body = await response.Content.ReadFromJsonAsync<EmbeddingResponse>(Json, cancellationToken);
        if (body?.Data == null || body.Data.Count != inputs.Count)
            throw new HttpRequestException("The embedding model returned the wrong number of vectors.");
        return body.Data.OrderBy(d => d.Index).Select(d => d.Embedding).ToArray();
    }

    private Task<HttpResponseMessage> PostEmbeddingsAsync(IReadOnlyList<string> inputs, CancellationToken cancellationToken) =>
        CreateClient().PostAsJsonAsync("embeddings", new { model = options.EmbeddingModel, input = inputs }, Json, cancellationToken);

    /// <summary>Chat models that failed lately (overloaded, out of quota, too slow), with the time they may be tried again.</summary>
    private readonly System.Collections.Concurrent.ConcurrentDictionary<string, DateTimeOffset> _coolingUntil =
        new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// The chat models in the order to try them: the configured order, but a model that failed in the last few
    /// minutes goes last, so the next question does not wait on it again. When every model failed lately, the
    /// configured order is kept.
    /// </summary>
    public IReadOnlyList<string> ChatModelsInOrder()
    {
        var now = clock.GetUtcNow();
        var models = options.ChatModels;
        bool Cooling(string model) => _coolingUntil.TryGetValue(model, out var until) && until > now;
        return models.Where(m => !Cooling(m)).Concat(models.Where(Cooling)).ToList();
    }

    /// <summary>Skips a model for a while after it was overloaded (5xx), out of quota (429) or too slow.</summary>
    private void CoolDown(string model, string reason)
    {
        if (options.ModelCooldownSeconds <= 0)
            return;
        _coolingUntil[model] = clock.GetUtcNow().AddSeconds(options.ModelCooldownSeconds);
        logger.LogInformation("Assistant: chat model {Model} is skipped for {Seconds} s ({Reason})",
            model, options.ModelCooldownSeconds, reason);
    }

    /// <summary>Streams the answer of the chat model piece by piece.</summary>
    public async IAsyncEnumerable<string> StreamChatAsync(IReadOnlyList<ChatMessage> messages,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        using var response = await StartChatAsync(messages, stream: true, TimeSpan.FromSeconds(options.ChatStartTimeoutSeconds), cancellationToken);

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var reader = new StreamReader(stream);
        // Server-Sent Events: "data: {json}" lines, ended by "data: [DONE]"
        while (await reader.ReadLineAsync(cancellationToken) is { } line)
        {
            if (!line.StartsWith("data:", StringComparison.Ordinal))
                continue;
            var data = line[5..].Trim();
            if (data == "[DONE]")
                yield break;
            var chunk = JsonSerializer.Deserialize<ChatChunk>(data, Json);
            if (chunk?.Error?.Message is { Length: > 0 } error)
                throw new HttpRequestException(error);
            var text = chunk?.Choices?.FirstOrDefault()?.Delta?.Content;
            if (!string.IsNullOrEmpty(text))
                yield return text;
        }
    }

    /// <summary>
    /// One short answer, not streamed (used to rewrite a follow-up into a stand-alone question). Returns null when
    /// no model answered within <paramref name="timeout"/>; never throws for a model problem.
    /// </summary>
    public async Task<string> CompleteAsync(IReadOnlyList<ChatMessage> messages, TimeSpan timeout, CancellationToken cancellationToken)
    {
        try
        {
            using var whole = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            whole.CancelAfter(timeout);
            using var response = await StartChatAsync(messages, stream: false, timeout, whole.Token);
            var body = await response.Content.ReadFromJsonAsync<ChatCompletion>(Json, whole.Token);
            var text = body?.Choices?.FirstOrDefault()?.Message?.Content;
            return string.IsNullOrWhiteSpace(text) ? null : text.Trim();
        }
        catch (Exception e) when (e is HttpRequestException or OperationCanceledException or JsonException
                                  && !cancellationToken.IsCancellationRequested)
        {
            logger.LogInformation("Assistant: short completion failed ({Error})", e.Message);
            return null;
        }
    }

    /// <summary>
    /// Sends the chat to the first model that is not cooling down, or to the next one when it fails (overloaded
    /// 503, out of quota 429, a parameter it refuses 400, too slow). Only the opening is retried: once text is
    /// flowing, an error ends the answer. A model that was overloaded, out of quota or too slow is skipped for a
    /// few minutes afterwards (<see cref="ChatModelsInOrder"/>).
    /// </summary>
    private async Task<HttpResponseMessage> StartChatAsync(IReadOnlyList<ChatMessage> messages, bool stream,
        TimeSpan startTimeout, CancellationToken cancellationToken)
    {
        var models = ChatModelsInOrder();
        for (var i = 0; ; i++)
        {
            var isLast = i == models.Count - 1;
            using var request = new HttpRequestMessage(HttpMethod.Post, "chat/completions")
            {
                Content = JsonContent.Create(ChatBody(models[i], messages, stream), options: Json)
            };

            HttpResponseMessage response;
            using (var started = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken))
            {
                // A model that has not started answering in time is treated as overloaded
                started.CancelAfter(startTimeout);
                try
                {
                    response = await CreateClient().SendAsync(request, HttpCompletionOption.ResponseHeadersRead, started.Token);
                }
                catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
                {
                    // Only a streamed answer counts: the short rewrite has a tighter limit than a normal answer
                    if (stream)
                        CoolDown(models[i], $"no answer within {startTimeout.TotalSeconds:0} s");
                    if (isLast)
                        throw;
                    logger.LogWarning("Assistant: chat model {Model} did not answer within {Seconds} s, trying {Next}",
                        models[i], startTimeout.TotalSeconds, models[i + 1]);
                    continue;
                }
            }

            if (response.IsSuccessStatusCode)
                _coolingUntil.TryRemove(models[i], out _);
            else if ((int)response.StatusCode is 429 or >= 500)
                CoolDown(models[i], $"returned {(int)response.StatusCode}");

            // A key problem (401, 403) fails every model the same way; anything else may work on the next one
            var retryable = response.StatusCode is not (System.Net.HttpStatusCode.Unauthorized or System.Net.HttpStatusCode.Forbidden);
            if (response.IsSuccessStatusCode || !retryable || isLast)
            {
                try
                {
                    await EnsureSuccessAsync(response, cancellationToken);
                    return response;
                }
                catch
                {
                    response.Dispose();
                    throw;
                }
            }
            logger.LogWarning("Assistant: chat model {Model} returned {Status}, trying {Next}",
                models[i], (int)response.StatusCode, models[i + 1]);
            response.Dispose();
        }
    }

    /// <summary>
    /// Request body of a streamed chat. On Gemini, thinking is kept to the minimum: these are short
    /// help-desk answers, and long thinking delays the first word by many seconds. Gemini 2.5 models can
    /// turn it off ("none"); later models go down to "low" ("minimal" is refused by some).
    /// </summary>
    private Dictionary<string, object> ChatBody(string model, IReadOnlyList<ChatMessage> messages, bool stream)
    {
        var body = new Dictionary<string, object>
        {
            ["model"] = model,
            ["messages"] = messages,
            ["stream"] = stream,
            ["temperature"] = options.Temperature
        };
        if (string.Equals(options.Provider, AssistantProviders.Gemini, StringComparison.OrdinalIgnoreCase))
            body["reasoning_effort"] = model.StartsWith("gemini-2.5", StringComparison.OrdinalIgnoreCase) ? "none" : "low";
        return body;
    }

    private HttpClient CreateClient()
    {
        var client = httpClientFactory.CreateClient(HttpClientName);
        client.BaseAddress = new Uri(options.ResolvedBaseUrl);
        if (!string.IsNullOrWhiteSpace(options.ApiKey))
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", options.ApiKey);
        return client;
    }

    private static async Task EnsureSuccessAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        if (response.IsSuccessStatusCode)
            return;
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        throw new HttpRequestException($"The model server returned {(int)response.StatusCode}: {body}");
    }

    private sealed class EmbeddingResponse
    {
        public List<EmbeddingItem> Data { get; set; }
    }

    private sealed class EmbeddingItem
    {
        public int Index { get; set; }
        public float[] Embedding { get; set; }
    }

    private sealed class ChatChunk
    {
        public List<ChatChoice> Choices { get; set; }
        public ChatError Error { get; set; }
    }

    private sealed class ChatChoice
    {
        public ChatMessage Delta { get; set; }
        public ChatMessage Message { get; set; }
    }

    private sealed class ChatCompletion
    {
        public List<ChatChoice> Choices { get; set; }
    }

    private sealed class ChatError
    {
        public string Message { get; set; }
    }
}

/// <summary>A chat message in the OpenAI format; role is "system", "user" or "assistant".</summary>
public sealed record ChatMessage(string Role, string Content);
