using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Internship.Application.Abstractions;
using Internship.Application.Common.Options;
using Internship.Application.Services.Rag;
using Microsoft.Extensions.Options;

namespace Internship.Infrastructure.Rag;

/// <summary>Embedding qua API tương thích OpenAI (/v1/embeddings): OpenAI, Gemini (OpenAI-compat), Ollama, LM Studio...</summary>
public sealed class OpenAiCompatibleEmbeddingProvider(HttpClient http, IOptions<RagOptions> options) : IEmbeddingProvider
{
    private RagOptions.EmbeddingOptions O => options.Value.Embedding;

    public string Model => "openai:" + O.Model;
    public int Dimensions => O.Dimensions;

    public async Task<float[][]> EmbedAsync(IReadOnlyList<string> texts, CancellationToken ct = default)
    {
        if (texts.Count == 0) return [];
        using var req = new HttpRequestMessage(HttpMethod.Post, O.BaseUrl.TrimEnd('/') + "/embeddings")
        {
            Content = JsonContent.Create(new { model = O.Model, input = texts })
        };
        if (!string.IsNullOrEmpty(O.ApiKey)) req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", O.ApiKey);
        using var res = await http.SendAsync(req, ct);
        res.EnsureSuccessStatusCode();
        var body = await res.Content.ReadFromJsonAsync<EmbeddingResponse>(ct) ?? throw new InvalidOperationException("Phản hồi embedding rỗng");
        return body.Data.OrderBy(d => d.Index).Select(d => VectorMath.Normalize(d.Embedding)).ToArray();
    }

    private sealed class EmbeddingResponse
    {
        [JsonPropertyName("data")] public List<Item> Data { get; set; } = [];
        public sealed class Item
        {
            [JsonPropertyName("index")] public int Index { get; set; }
            [JsonPropertyName("embedding")] public float[] Embedding { get; set; } = [];
        }
    }
}

/// <summary>LLM qua /v1/chat/completions tương thích OpenAI.</summary>
public sealed class OpenAiCompatibleChatProvider(HttpClient http, IOptions<RagOptions> options) : IChatCompletionProvider
{
    private RagOptions.LlmOptions O => options.Value.Llm;

    public bool IsEnabled => true;
    public string Model => O.Model;

    public async Task<string> CompleteAsync(string systemPrompt, IReadOnlyList<(string Role, string Content)> messages, CancellationToken ct = default)
    {
        var payload = new
        {
            model = O.Model,
            temperature = O.Temperature,
            messages = new[] { new { role = "system", content = systemPrompt } }
                .Concat(messages.Select(m => new { role = m.Role, content = m.Content })).ToArray()
        };
        using var req = new HttpRequestMessage(HttpMethod.Post, O.BaseUrl.TrimEnd('/') + "/chat/completions") { Content = JsonContent.Create(payload) };
        if (!string.IsNullOrEmpty(O.ApiKey)) req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", O.ApiKey);
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        cts.CancelAfter(TimeSpan.FromSeconds(Math.Max(5, O.TimeoutSeconds)));
        using var res = await http.SendAsync(req, cts.Token);
        res.EnsureSuccessStatusCode();
        var body = await res.Content.ReadFromJsonAsync<ChatResponse>(cts.Token);
        return body?.Choices.FirstOrDefault()?.Message?.Content?.Trim() ?? string.Empty;
    }

    private sealed class ChatResponse
    {
        [JsonPropertyName("choices")] public List<Choice> Choices { get; set; } = [];
        public sealed class Choice { [JsonPropertyName("message")] public Msg? Message { get; set; } }
        public sealed class Msg { [JsonPropertyName("content")] public string? Content { get; set; } }
    }
}

/// <summary>Không dùng LLM: chatbot trả lời bằng bộ tổng hợp trích đoạn có trích dẫn.</summary>
public sealed class DisabledChatCompletionProvider : IChatCompletionProvider
{
    public bool IsEnabled => false;
    public string Model => "extractive";
    public Task<string> CompleteAsync(string systemPrompt, IReadOnlyList<(string Role, string Content)> messages, CancellationToken ct = default) =>
        throw new InvalidOperationException("LLM chưa được cấu hình (Rag:Llm:Provider = none)");
}
