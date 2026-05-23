using System.Net;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using EduChatbot.Core.Interfaces;

namespace EduChatbot.Server.Services;

/// <summary>
/// RAG Pipeline thật sử dụng Gemini 2.0 Flash cho LLM generation.
/// Flow: Question → Embed → Vector Search → Build Prompt → Gemini → Stream Response
/// Tự động retry khi gặp 429 TooManyRequests.
/// </summary>
public class GeminiRagPipelineService : IRagPipelineService
{
    private readonly IEmbeddingService _embedding;
    private readonly IVectorStoreService _vectorStore;
    private readonly HttpClient _http;
    private readonly string _apiKey;
    private readonly ILogger<GeminiRagPipelineService> _logger;
    private const int MaxRetries = 5;

    private const string SystemPrompt = @"Bạn là trợ giảng AI chuyên môn Lập trình C tại trường đại học.

NHIỆM VỤ & QUY TẮC NGHIÊM NGẶT:
- Bạn chỉ được phép trả lời câu hỏi dựa trên nội dung được cung cấp trong phần CONTEXT (Tài liệu tham khảo).
- Tuyệt đối không được dùng kiến thức chung của bạn nếu CONTEXT không có thông tin liên quan.
- Nếu CONTEXT trống, hoặc không chứa thông tin để trả lời câu hỏi, bạn PHẢI trả lời chính xác như sau: ""Xin lỗi, tôi không tìm thấy thông tin này trong tài liệu môn học của bạn. Vui lòng đặt câu hỏi liên quan đến nội dung tài liệu.""
- Giải thích rõ ràng, có ví dụ code minh họa khi cần dựa trên tài liệu.
- Trả lời bằng tiếng Việt.
- Khi có code C, luôn đặt trong khối ```c ... ```";

    public GeminiRagPipelineService(
        IEmbeddingService embedding, IVectorStoreService vectorStore,
        string apiKey, ILogger<GeminiRagPipelineService> logger)
    {
        _embedding = embedding;
        _vectorStore = vectorStore;
        _apiKey = apiKey;
        _logger = logger;
        _http = new HttpClient { Timeout = TimeSpan.FromSeconds(90) };
    }

    public async Task<RagResponse> QueryAsync(string question, List<string>? history = null)
    {
        // 1. Retrieve relevant context (skip if vector store empty)
        string context = "";
        List<VectorSearchResult> results = new();
        try
        {
            var queryEmbed = await _embedding.GetEmbeddingAsync(question);
            results = await _vectorStore.SearchAsync(queryEmbed, topK: 5);
            context = string.Join("\n\n---\n\n", results.Select(r => r.Content));
        }
        catch (Exception ex)
        {
            _logger.LogWarning("Vector search failed, proceeding without context: {Err}", ex.Message);
        }

        // 2. Generate answer via Gemini (with retry)
        string answer = await CallGeminiWithRetryAsync(question, context, history);

        // 3. Build source references
        var sources = results.Select(r => new SourceReference(
            r.Metadata.GetValueOrDefault("document", "Tài liệu"),
            r.Content.Length > 200 ? r.Content[..200] + "..." : r.Content,
            r.Score)).ToList();

        return new RagResponse(answer, sources);
    }

    public async IAsyncEnumerable<string> StreamQueryAsync(
        string question, List<string>? history = null,
        [EnumeratorCancellation] CancellationToken ct = default)
    {
        // 1. Retrieve context (skip if vector store empty)
        string context = "";
        try
        {
            var queryEmbed = await _embedding.GetEmbeddingAsync(question);
            var results = await _vectorStore.SearchAsync(queryEmbed, topK: 5);
            context = string.Join("\n\n---\n\n", results.Select(r => r.Content));
        }
        catch (Exception ex)
        {
            _logger.LogWarning("Vector search failed: {Err}", ex.Message);
        }

        // 2. Stream from Gemini with retry on 429
        var url = $"https://generativelanguage.googleapis.com/v1beta/models/gemini-2.0-flash:streamGenerateContent?alt=sse&key={_apiKey}";
        var userPrompt = BuildUserPrompt(question, context, history);
        var body = new
        {
            system_instruction = new { parts = new[] { new { text = SystemPrompt } } },
            contents = new[] { new { role = "user", parts = new[] { new { text = userPrompt } } } },
            generationConfig = new { temperature = 0.3, maxOutputTokens = 2048 }
        };

        HttpResponseMessage? response = null;
        for (int attempt = 0; attempt <= MaxRetries; attempt++)
        {
            var content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");
            var request = new HttpRequestMessage(HttpMethod.Post, url) { Content = content };

            response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);

            if (response.IsSuccessStatusCode) break;

            if (response.StatusCode == HttpStatusCode.TooManyRequests)
            {
                int waitSec = (int)Math.Pow(2, attempt + 1);
                _logger.LogWarning("Gemini 429 on stream. Retry {A}/{M} after {W}s...", attempt + 1, MaxRetries, waitSec);

                if (attempt == 0)
                    yield return "⏳ Đang chờ API (rate limit)... ";

                await Task.Delay(waitSec * 1000, ct);
                continue;
            }

            var errBody = await response.Content.ReadAsStringAsync(ct);
            _logger.LogError("Gemini stream error: {Status} — {Body}", response.StatusCode, errBody);
            yield return $"❌ Lỗi Gemini API: {response.StatusCode}";
            yield break;
        }

        if (response == null || !response.IsSuccessStatusCode)
        {
            yield return "❌ API quá tải. Vui lòng thử lại sau 1 phút.";
            yield break;
        }

        using var stream = await response.Content.ReadAsStreamAsync(ct);
        using var reader = new StreamReader(stream);

        string? line;
        while ((line = await reader.ReadLineAsync(ct)) != null && !ct.IsCancellationRequested)
        {
            if (!line.StartsWith("data: ")) continue;

            var data = line["data: ".Length..];
            if (data == "[DONE]") break;

            string? parsedText = null;
            try
            {
                var chunk = JsonSerializer.Deserialize<GeminiStreamChunk>(data);
                parsedText = chunk?.Candidates?.FirstOrDefault()?.Content?.Parts?.FirstOrDefault()?.Text;
            }
            catch { /* Skip malformed chunks */ }

            if (!string.IsNullOrEmpty(parsedText))
                yield return parsedText;
        }
    }

    private async Task<string> CallGeminiWithRetryAsync(string question, string context, List<string>? history)
    {
        var url = $"https://generativelanguage.googleapis.com/v1beta/models/gemini-2.0-flash:generateContent?key={_apiKey}";
        var userPrompt = BuildUserPrompt(question, context, history);
        var body = new
        {
            system_instruction = new { parts = new[] { new { text = SystemPrompt } } },
            contents = new[] { new { role = "user", parts = new[] { new { text = userPrompt } } } },
            generationConfig = new { temperature = 0.3, maxOutputTokens = 2048 }
        };

        for (int attempt = 0; attempt <= MaxRetries; attempt++)
        {
            var response = await _http.PostAsJsonAsync(url, body);

            if (response.IsSuccessStatusCode)
            {
                var json = await response.Content.ReadAsStringAsync();
                var result = JsonSerializer.Deserialize<GeminiResponse>(json);
                return result?.Candidates?.FirstOrDefault()?.Content?.Parts?.FirstOrDefault()?.Text
                       ?? "Xin lỗi, tôi không thể tạo câu trả lời.";
            }

            if (response.StatusCode == HttpStatusCode.TooManyRequests)
            {
                int waitSec = (int)Math.Pow(2, attempt + 1);
                _logger.LogWarning("Gemini 429 on query. Retry {A}/{M} after {W}s...", attempt + 1, MaxRetries, waitSec);
                await Task.Delay(waitSec * 1000);
                continue;
            }

            var errJson = await response.Content.ReadAsStringAsync();
            _logger.LogError("Gemini API error: {Status} — {Body}", response.StatusCode, errJson);
            return $"Xin lỗi, tôi gặp lỗi khi xử lý câu hỏi. (Error: {response.StatusCode})";
        }

        return "⏳ API đang bận. Vui lòng thử lại sau 1 phút.";
    }

    private string BuildUserPrompt(string question, string context, List<string>? history)
    {
        var sb = new StringBuilder();

        if (!string.IsNullOrWhiteSpace(context))
        {
            sb.AppendLine("CONTEXT (tài liệu tham khảo):");
            sb.AppendLine(context);
            sb.AppendLine();
        }

        if (history is { Count: > 0 })
        {
            sb.AppendLine("LỊCH SỬ HỘI THOẠI:");
            foreach (var h in history.TakeLast(6))
                sb.AppendLine(h);
            sb.AppendLine();
        }

        sb.AppendLine($"CÂU HỎI CỦA SINH VIÊN: {question}");
        return sb.ToString();
    }

    // JSON response models
    private class GeminiResponse
    {
        [JsonPropertyName("candidates")] public List<Candidate>? Candidates { get; set; }
    }
    private class GeminiStreamChunk
    {
        [JsonPropertyName("candidates")] public List<Candidate>? Candidates { get; set; }
    }
    private class Candidate
    {
        [JsonPropertyName("content")] public ContentBlock? Content { get; set; }
    }
    private class ContentBlock
    {
        [JsonPropertyName("parts")] public List<Part>? Parts { get; set; }
    }
    private class Part
    {
        [JsonPropertyName("text")] public string? Text { get; set; }
    }
}
