using System.Net;
using System.Text;
using System.Text.Json;
using Internship.Application.Abstractions;
using Internship.Application.Common.Options;
using Internship.Domain.Enums;
using Internship.Infrastructure.Extraction;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Internship.Application.UnitTests.Extraction;

public sealed class HybridDocumentExtractionProviderTests
{
    private sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> handle) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => Task.FromResult(handle(request));
    }

    private static HttpResponseMessage GeminiOk(string jsonText) => new(HttpStatusCode.OK)
    {
        Content = new StringContent(
            JsonSerializer.Serialize(new
            {
                candidates = new[]
                {
                    new { content = new { parts = new[] { new { text = jsonText } } } }
                }
            }),
            Encoding.UTF8,
            "application/json")
    };

    private static HttpResponseMessage ModalOk(string rawText, string model = "qwen3.5-4b-bf16") => new(HttpStatusCode.OK)
    {
        Content = new StringContent(
            JsonSerializer.Serialize(new
            {
                rawText,
                structured = new { taxCode = "1400123456" },
                modelVersion = model,
                latencyMs = 123,
                pageCount = 1,
                ocrPageCount = 1,
                warnings = Array.Empty<string>()
            }),
            Encoding.UTF8,
            "application/json")
    };

    private static (HybridDocumentExtractionProvider Provider, List<string> Calls) Build(
        DocumentExtractionOptions opts,
        Func<HttpRequestMessage, HttpResponseMessage>? geminiHandler = null,
        Func<HttpRequestMessage, HttpResponseMessage>? modalHandler = null)
    {
        var calls = new List<string>();
        var wrap = Options.Create(opts);
        var geminiHttp = new HttpClient(new StubHandler(req =>
        {
            calls.Add("gemini");
            return geminiHandler?.Invoke(req) ?? GeminiOk("{\"rawText\":\"Gemini OK\",\"taxCode\":\"1400123456\"}");
        }));
        var modalHttp = new HttpClient(new StubHandler(req =>
        {
            calls.Add("modal");
            return modalHandler?.Invoke(req) ?? ModalOk("Modal OK");
        }));
        var gemini = new GeminiVisionDocumentExtractionProvider(geminiHttp, wrap, NullLogger<GeminiVisionDocumentExtractionProvider>.Instance);
        var modal = new ModalDocumentExtractionProvider(modalHttp, wrap, NullLogger<ModalDocumentExtractionProvider>.Instance);
        return (new HybridDocumentExtractionProvider(gemini, modal, NullLogger<HybridDocumentExtractionProvider>.Instance), calls);
    }

    private static ExtractionProviderRequest Req(ExtractionTaskType type) =>
        new(type, "doc.pdf", "application/pdf", "%PDF-1.4"u8.ToArray(), null, [1], "p1-v1");

    [Fact]
    public async Task AcceptanceLetter_prefers_Gemini_and_does_not_call_Modal()
    {
        var (hybrid, calls) = Build(new DocumentExtractionOptions
        {
            Provider = "hybrid",
            GeminiApiKey = "test-key",
            ModalEndpoint = "https://example.modal.run"
        });

        var result = await hybrid.ExtractAsync(Req(ExtractionTaskType.AcceptanceLetter));
        Assert.Equal("Gemini OK", result.RawText);
        Assert.Equal(["gemini"], calls);
    }

    [Fact]
    public async Task KbOcr_prefers_Modal_when_both_configured()
    {
        var (hybrid, calls) = Build(new DocumentExtractionOptions
        {
            Provider = "hybrid",
            GeminiApiKey = "test-key",
            ModalEndpoint = "https://example.modal.run"
        });

        var result = await hybrid.ExtractAsync(Req(ExtractionTaskType.KbOcr));
        Assert.Equal("Modal OK", result.RawText);
        Assert.Equal(["modal"], calls);
    }

    [Fact]
    public async Task AcceptanceLetter_falls_back_to_Modal_when_Gemini_fails()
    {
        var (hybrid, calls) = Build(
            new DocumentExtractionOptions
            {
                Provider = "hybrid",
                GeminiApiKey = "test-key",
                ModalEndpoint = "https://example.modal.run"
            },
            geminiHandler: _ => new HttpResponseMessage(HttpStatusCode.InternalServerError));

        var result = await hybrid.ExtractAsync(Req(ExtractionTaskType.AcceptanceLetter));
        Assert.Equal("Modal OK", result.RawText);
        Assert.Equal(["gemini", "modal"], calls);
        Assert.Contains(result.Warnings, w => w.Contains("gemini") && w.Contains("modal"));
    }

    [Fact]
    public async Task KbOcr_uses_Gemini_when_Modal_not_configured()
    {
        var (hybrid, calls) = Build(
            new DocumentExtractionOptions
            {
                Provider = "hybrid",
                GeminiApiKey = "test-key",
                ModalEndpoint = ""
            },
            geminiHandler: _ => GeminiOk("# Văn bản OCR"));

        var result = await hybrid.ExtractAsync(Req(ExtractionTaskType.KbOcr));
        Assert.Equal("# Văn bản OCR", result.RawText);
        Assert.Equal(["gemini"], calls);
    }

    [Fact]
    public void Hybrid_is_disabled_when_neither_provider_is_configured()
    {
        var (hybrid, _) = Build(new DocumentExtractionOptions { Provider = "hybrid" });
        Assert.False(hybrid.IsEnabled);
    }
}
