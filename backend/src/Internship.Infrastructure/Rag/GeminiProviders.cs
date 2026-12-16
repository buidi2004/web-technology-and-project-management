using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Internship.Application.Abstractions;
using Internship.Application.Common.Options;
using Internship.Application.Services.Rag;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Internship.Infrastructure.Rag;

internal static class GeminiEndpoint
{
    public const string DefaultBaseUrl = "https://generativelanguage.googleapis.com/v1beta";

    public static string ResolveBaseUrl(string? configured) =>
        string.IsNullOrWhiteSpace(configured) || configured.Contains("api.openai.com", StringComparison.OrdinalIgnoreCase)
            ? DefaultBaseUrl
            : configured.TrimEnd('/');

    public static string NormalizeModel(string? model, string fallback)
    {
        var value = string.IsNullOrWhiteSpace(model) ? fallback : model.Trim();
        return value.StartsWith("models/", StringComparison.OrdinalIgnoreCase) ? value["models/".Length..] : value;
    }

    public static bool IsTransient(HttpStatusCode status) =>
        status is HttpStatusCode.TooManyRequests or HttpStatusCode.ServiceUnavailable;
}

/// <summary>LLM native Google AI Studio / Gemini Developer API (:generateContent).</summary>
public sealed class GeminiChatProvider(
    HttpClient http,
    IOptions<RagOptions> options,
    ILogger<GeminiChatProvider> logger) : IChatCompletionProvider
{
    private static readonly ConcurrentDictionary<string, string> ResolvedModelCache = new(StringComparer.OrdinalIgnoreCase);

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private RagOptions.LlmOptions O => options.Value.Llm;

    public bool IsEnabled => !string.IsNullOrWhiteSpace(O.ApiKey);
    public string Model
    {
        get
        {
            var configured = GeminiEndpoint.NormalizeModel(O.Model, "gemini-3.5-flash-lite");
            return ResolvedModelCache.TryGetValue(configured, out var resolved) ? resolved : configured;
        }
    }

    public async Task<string> CompleteAsync(
        string systemPrompt,
        IReadOnlyList<(string Role, string Content)> messages,
        CancellationToken ct = default)
    {
        if (!IsEnabled) throw new InvalidOperationException("Chưa cấu hình API key Gemini");
        if (messages.Count == 0) return string.Empty;

        var baseUrl = GeminiEndpoint.ResolveBaseUrl(O.BaseUrl);
        var configuredModel = GeminiEndpoint.NormalizeModel(O.Model, "gemini-3.5-flash-lite");
        var currentModel = ResolvedModelCache.TryGetValue(configuredModel, out var cached) ? cached : configuredModel;
        var fallbackModel = GeminiEndpoint.NormalizeModel(O.FallbackModel, "gemini-3.5-flash-lite");
        var includeThinking = !string.IsNullOrWhiteSpace(O.ThinkingLevel);
        var mergedContents = MergeConsecutiveRoles(messages);

        using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        cts.CancelAfter(TimeSpan.FromSeconds(Math.Max(5, O.TimeoutSeconds)));

        var retried404 = false;
        var retriedThinking = false;
        var transientRetries = 0;

        while (true)
        {
            var url = $"{baseUrl}/models/{Uri.EscapeDataString(currentModel)}:generateContent";
            var payload = BuildPayload(systemPrompt, mergedContents, includeThinking);

            using var req = new HttpRequestMessage(HttpMethod.Post, url)
            {
                Content = JsonContent.Create(payload, options: Json)
            };
            req.Headers.TryAddWithoutValidation("x-goog-api-key", O.ApiKey);

            using var res = await http.SendAsync(req, cts.Token);

            if (res.StatusCode == HttpStatusCode.NotFound && !retried404 &&
                !string.Equals(currentModel, fallbackModel, StringComparison.OrdinalIgnoreCase))
            {
                retried404 = true;
                ResolvedModelCache[configuredModel] = fallbackModel;
                logger.LogWarning("Model Gemini {OldModel} trả về 404, chuyển và ghi nhớ fallback {FallbackModel}", currentModel, fallbackModel);
                currentModel = fallbackModel;
                continue;
            }

            if (res.StatusCode == HttpStatusCode.BadRequest && includeThinking && !retriedThinking)
            {
                retriedThinking = true;
                includeThinking = false;
                logger.LogWarning("Model Gemini {Model} không hỗ trợ thinkingConfig, thử lại không có thinkingConfig", currentModel);
                continue;
            }

            if (GeminiEndpoint.IsTransient(res.StatusCode) && transientRetries < 2)
            {
                var delayMs = transientRetries == 0 ? 600 : 1500;
                transientRetries++;
                await Task.Delay(delayMs, cts.Token);
                continue;
            }

            if (!res.IsSuccessStatusCode)
            {
                var errBody = await res.Content.ReadAsStringAsync(cts.Token);
                logger.LogWarning("Gemini generateContent lỗi HTTP {Status}: {Body}", (int)res.StatusCode,
                    errBody.Length > 400 ? errBody[..400] : errBody);
                res.EnsureSuccessStatusCode();
            }
            var body = await res.Content.ReadFromJsonAsync<GenerateContentResponse>(Json, cts.Token);
            var parts = body?.Candidates?.FirstOrDefault()?.Content?.Parts;
            if (parts is null || parts.Count == 0) return string.Empty;

            var text = string.Join("", parts
                .Where(p => p.Thought != true && !string.IsNullOrWhiteSpace(p.Text))
                .Select(p => p.Text));
            return text.Trim();
        }
    }

    private object BuildPayload(string systemPrompt, IReadOnlyList<ContentTurn> contents, bool includeThinking) => new
    {
        systemInstruction = new { parts = new[] { new { text = systemPrompt } } },
        contents = contents.Select(c => new { role = c.Role, parts = new[] { new { text = c.Text } } }).ToArray(),
        generationConfig = new
        {
            temperature = O.Temperature,
            maxOutputTokens = Math.Clamp(O.MaxOutputTokens, 64, 4096),
            thinkingConfig = includeThinking ? new { thinkingLevel = O.ThinkingLevel.Trim() } : null
        }
    };

    private static List<ContentTurn> MergeConsecutiveRoles(IReadOnlyList<(string Role, string Content)> messages)
    {
        var merged = new List<ContentTurn>(messages.Count);
        foreach (var (role, content) in messages)
        {
            if (string.IsNullOrWhiteSpace(content)) continue;
            var mapped = string.Equals(role, "assistant", StringComparison.OrdinalIgnoreCase)
                || string.Equals(role, "model", StringComparison.OrdinalIgnoreCase)
                ? "model"
                : "user";
            if (merged.Count > 0 && merged[^1].Role == mapped)
                merged[^1] = merged[^1] with { Text = merged[^1].Text + "\n\n" + content };
            else
                merged.Add(new ContentTurn(mapped, content));
        }
        return merged;
    }

    private sealed record ContentTurn(string Role, string Text);

    private sealed class GenerateContentResponse
    {
        [JsonPropertyName("candidates")] public List<Candidate>? Candidates { get; set; }
        public sealed class Candidate { [JsonPropertyName("content")] public ContentBlock? Content { get; set; } }
        public sealed class ContentBlock { [JsonPropertyName("parts")] public List<Part>? Parts { get; set; } }
        public sealed class Part
        {
            [JsonPropertyName("text")] public string? Text { get; set; }
            [JsonPropertyName("thought")] public bool? Thought { get; set; }
        }
    }
}

/// <summary>Embedding native Google AI Studio / Gemini Developer API (:batchEmbedContents).</summary>
public sealed class GeminiEmbeddingProvider(
    HttpClient http,
    IOptions<RagOptions> options,
    ILogger<GeminiEmbeddingProvider> logger) : IEmbeddingProvider
{
    private const int MaxQueryCacheEntries = 256;
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private readonly ConcurrentDictionary<string, float[]> _queryCache = new(StringComparer.Ordinal);
    private RagOptions.EmbeddingOptions O => options.Value.Embedding;

    private string RawModel => GeminiEndpoint.NormalizeModel(O.Model, "gemini-embedding-001");
    public int Dimensions => Math.Clamp(O.Dimensions <= 0 ? 768 : O.Dimensions, 128, 3072);
    public string Model => $"gemini:{RawModel}:{Dimensions}";

    public Task<float[][]> EmbedAsync(IReadOnlyList<string> texts, CancellationToken ct = default) =>
        BatchEmbedAsync(texts, "RETRIEVAL_DOCUMENT", ct);

    public async Task<float[]> EmbedQueryAsync(string text, CancellationToken ct = default)
    {
        var key = $"{Model}|{text}";
        if (_queryCache.TryGetValue(key, out var cached)) return cached;

        var vectors = await BatchEmbedAsync([text], "RETRIEVAL_QUERY", ct);
        var vec = vectors[0];
        if (_queryCache.Count >= MaxQueryCacheEntries) _queryCache.Clear();
        _queryCache[key] = vec;
        return vec;
    }

    private const int MaxBatchSize = 100;

    private async Task<float[][]> BatchEmbedAsync(IReadOnlyList<string> texts, string taskType, CancellationToken ct)
    {
        if (texts.Count == 0) return [];
        if (string.IsNullOrWhiteSpace(O.ApiKey))
            throw new InvalidOperationException("Chưa cấu hình API key Gemini cho Embedding");

        var baseUrl = GeminiEndpoint.ResolveBaseUrl(O.BaseUrl);
        var modelName = RawModel;
        var url = $"{baseUrl}/models/{Uri.EscapeDataString(modelName)}:batchEmbedContents";
        var results = new List<float[]>(texts.Count);

        for (var offset = 0; offset < texts.Count; offset += MaxBatchSize)
        {
            var slice = texts.Skip(offset).Take(MaxBatchSize).ToList();
            var payload = new
            {
                requests = slice.Select(t => new
                {
                    model = $"models/{modelName}",
                    content = new { parts = new[] { new { text = t } } },
                    taskType,
                    outputDimensionality = Dimensions
                }).ToArray()
            };

            for (var attempt = 0; ; attempt++)
            {
                using var req = new HttpRequestMessage(HttpMethod.Post, url)
                {
                    Content = JsonContent.Create(payload, options: Json)
                };
                req.Headers.TryAddWithoutValidation("x-goog-api-key", O.ApiKey);

                using var res = await http.SendAsync(req, ct);
                if (GeminiEndpoint.IsTransient(res.StatusCode) && attempt < 2)
                {
                    var delayMs = attempt == 0 ? 600 : 1500;
                    logger.LogWarning("Gemini embedding gặp HTTP {Status}, thử lại sau {Delay}ms", (int)res.StatusCode, delayMs);
                    await Task.Delay(delayMs, ct);
                    continue;
                }

                if (!res.IsSuccessStatusCode)
                {
                    var errBody = await res.Content.ReadAsStringAsync(ct);
                    logger.LogWarning("Gemini embedding lỗi HTTP {Status}: {Body}", (int)res.StatusCode,
                        errBody.Length > 400 ? errBody[..400] : errBody);
                    res.EnsureSuccessStatusCode();
                }

                var body = await res.Content.ReadFromJsonAsync<BatchEmbedResponse>(Json, ct)
                    ?? throw new InvalidOperationException("Phản hồi Gemini embedding rỗng");
                if (body.Embeddings.Count != slice.Count)
                    throw new InvalidOperationException($"Số vector Gemini trả về ({body.Embeddings.Count}) không khớp ({slice.Count})");

                results.AddRange(body.Embeddings.Select(e => VectorMath.Normalize(e.Values)));
                break;
            }
        }

        return results.ToArray();
    }

    private sealed class BatchEmbedResponse
    {
        [JsonPropertyName("embeddings")] public List<Item> Embeddings { get; set; } = [];
        public sealed class Item { [JsonPropertyName("values")] public float[] Values { get; set; } = []; }
    }
}
