using System.Diagnostics;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Internship.Application.Abstractions;
using Internship.Application.Common.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Internship.Infrastructure.Extraction;

/// <summary>
/// Client gọi endpoint đồng bộ duy nhất trên Modal.com (GPU L4 24 GB, scale-to-zero).
/// Gọi từ BackgroundService nên không chặn HTTP request của user và không phụ thuộc state RAM của container.
/// Bảo mật: Proxy Auth Token (Modal-Key / Modal-Secret). Không ghi payload ảnh hay nội dung OCR vào log.
/// </summary>
public sealed class ModalDocumentExtractionProvider(
    HttpClient http,
    IOptions<DocumentExtractionOptions> options,
    ILogger<ModalDocumentExtractionProvider> logger) : IDocumentExtractionProvider
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private DocumentExtractionOptions O => options.Value;

    public string ProviderName => "modal";
    public bool IsEnabled => !string.IsNullOrWhiteSpace(O.ModalEndpoint);

    public async Task<ExtractionProviderResult> ExtractAsync(ExtractionProviderRequest request, CancellationToken ct = default)
    {
        if (!IsEnabled)
            throw new InvalidOperationException("Chưa cấu hình DocumentExtraction:ModalEndpoint.");

        using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        cts.CancelAfter(TimeSpan.FromSeconds(Math.Clamp(O.TimeoutSeconds, 30, 300)));

        var payload = new
        {
            taskType = request.TaskType.ToString(),
            fileName = request.FileName,
            contentType = request.ContentType,
            fileBase64 = Convert.ToBase64String(request.FileBytes),
            existingDigitalText = request.ExistingDigitalText,
            targetPages = request.TargetPages,
            promptVersion = request.PromptVersion,
            zeroRetention = true
        };

        var jsonBytes = JsonSerializer.SerializeToUtf8Bytes(payload, Json);
        using var content = new ByteArrayContent(jsonBytes);
        content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("application/json");
        using var req = new HttpRequestMessage(HttpMethod.Post, O.ModalEndpoint)
        {
            Content = content
        };
        if (!string.IsNullOrWhiteSpace(O.ModalProxyKey))
            req.Headers.TryAddWithoutValidation("Modal-Key", O.ModalProxyKey);
        if (!string.IsNullOrWhiteSpace(O.ModalProxySecret))
            req.Headers.TryAddWithoutValidation("Modal-Secret", O.ModalProxySecret);

        var sw = Stopwatch.StartNew();
        using var res = await http.SendAsync(req, cts.Token);
        sw.Stop();

        if (!res.IsSuccessStatusCode)
        {
            logger.LogWarning("Modal worker trả HTTP {StatusCode} cho tác vụ {TaskType} ({ElapsedMs}ms)",
                (int)res.StatusCode, request.TaskType, sw.ElapsedMilliseconds);
            throw new HttpRequestException($"Dịch vụ GPU OCR trả mã lỗi {(int)res.StatusCode}.");
        }

        var body = await res.Content.ReadFromJsonAsync<ModalResponseDto>(Json, cts.Token)
            ?? throw new InvalidDataException("Phản hồi rỗng từ dịch vụ GPU OCR.");

        var structuredJson = body.Structured is { ValueKind: not JsonValueKind.Undefined and not JsonValueKind.Null } s
            ? s.GetRawText()
            : "{}";

        return new ExtractionProviderResult(
            body.RawText ?? string.Empty,
            structuredJson,
            string.IsNullOrWhiteSpace(body.ModelVersion) ? O.ModelVersion : body.ModelVersion,
            body.LatencyMs > 0 ? body.LatencyMs : (int)sw.ElapsedMilliseconds,
            Math.Max(1, body.PageCount),
            Math.Max(0, body.OcrPageCount),
            body.Warnings ?? []);
    }

    private sealed record ModalResponseDto(
        string? RawText,
        JsonElement? Structured,
        string? ModelVersion,
        int LatencyMs,
        int PageCount,
        int OcrPageCount,
        IReadOnlyList<string>? Warnings);
}
