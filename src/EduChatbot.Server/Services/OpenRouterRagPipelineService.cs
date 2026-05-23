using System.Net;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using EduChatbot.Core.Interfaces;

namespace EduChatbot.Server.Services;

/// <summary>
/// RAG Pipeline sử dụng OpenRouter API (OpenAI format) cho LLM generation.
/// Dùng model free để tránh rate limit 429 của Gemini API.
/// </summary>
public class OpenRouterRagPipelineService : IRagPipelineService
{
    private readonly IEmbeddingService _embedding;
    private readonly IVectorStoreService _vectorStore;
    private readonly HttpClient _http;
    private readonly string _apiKey;
    private readonly string _modelName;
    private readonly ILogger<OpenRouterRagPipelineService> _logger;

    private const string SystemPrompt = @"Bạn là trợ giảng AI chuyên môn Lập trình C tại trường đại học.

NHIỆM VỤ & QUY TẮC NGHIÊM NGẶT:
- Bạn chỉ được phép trả lời câu hỏi dựa trên nội dung được cung cấp trong phần CONTEXT (Tài liệu tham khảo).
- Tuyệt đối không được dùng kiến thức chung của bạn nếu CONTEXT không có thông tin liên quan.
- Nếu CONTEXT trống, hoặc không chứa thông tin để trả lời câu hỏi, bạn PHẢI trả lời chính xác như sau: ""Xin lỗi, tôi không tìm thấy thông tin này trong tài liệu môn học của bạn. Vui lòng đặt câu hỏi liên quan đến nội dung tài liệu.""
- Giải thích rõ ràng, có ví dụ code minh họa khi cần dựa trên tài liệu.
- Trả lời bằng tiếng Việt.
- Khi có code C, luôn đặt trong khối ```c ... ```";

    public OpenRouterRagPipelineService(
        IEmbeddingService embedding, IVectorStoreService vectorStore,
        string apiKey, string modelName, ILogger<OpenRouterRagPipelineService> logger)
    {
        _embedding = embedding;
        _vectorStore = vectorStore;
        _apiKey = apiKey;
        _modelName = modelName;
        _logger = logger;
        _http = new HttpClient { Timeout = TimeSpan.FromSeconds(90) };
    }

    public async Task<RagResponse> QueryAsync(string question, List<string>? history = null)
    {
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

        string answer = await CallOpenRouterAsync(question, context, history);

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

        var url = "https://openrouter.ai/api/v1/chat/completions";
        var messages = BuildMessages(question, context, history);
        
        var body = new
        {
            model = _modelName,
            messages = messages,
            temperature = 0.3,
            max_tokens = 2048,
            stream = true
        };

        var content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");
        var request = new HttpRequestMessage(HttpMethod.Post, url) { Content = content };
        request.Headers.Add("Authorization", $"Bearer {_apiKey}");
        request.Headers.Add("HTTP-Referer", "http://localhost:5050");
        request.Headers.Add("X-Title", "EduChatbot");

        HttpResponseMessage? response = null;
        string? errorMsg = null;
        try
        {
            response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
        }
        catch (Exception ex)
        {
            errorMsg = $"❌ Lỗi kết nối OpenRouter: {ex.Message}";
        }

        if (errorMsg != null)
        {
            yield return errorMsg;
            yield break;
        }

        if (response == null) yield break;

        if (!response.IsSuccessStatusCode)
        {
            var errBody = await response.Content.ReadAsStringAsync(ct);
            _logger.LogError("OpenRouter stream error: {Status} — {Body}", response.StatusCode, errBody);
            yield return $"❌ Lỗi OpenRouter API: {response.StatusCode}";
            yield break;
        }

        using var stream = await response.Content.ReadAsStreamAsync(ct);
        using var reader = new StreamReader(stream);

        string? line;
        while ((line = await reader.ReadLineAsync(ct)) != null && !ct.IsCancellationRequested)
        {
            if (!line.StartsWith("data: ")) continue;

            var data = line["data: ".Length..].Trim();
            if (data == "[DONE]") break;

            string? parsedText = null;
            try
            {
                var chunk = JsonSerializer.Deserialize<OpenRouterStreamChunk>(data);
                parsedText = chunk?.Choices?.FirstOrDefault()?.Delta?.Content;
            }
            catch { /* Skip malformed chunks */ }

            if (!string.IsNullOrEmpty(parsedText))
                yield return parsedText;
        }
    }

    private async Task<string> CallOpenRouterAsync(string question, string context, List<string>? history)
    {
        var url = "https://openrouter.ai/api/v1/chat/completions";
        var messages = BuildMessages(question, context, history);
        
        var body = new
        {
            model = _modelName,
            messages = messages,
            temperature = 0.3,
            max_tokens = 2048
        };

        var request = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json")
        };
        request.Headers.Add("Authorization", $"Bearer {_apiKey}");
        request.Headers.Add("HTTP-Referer", "http://localhost:5050");
        request.Headers.Add("X-Title", "EduChatbot");

        try
        {
            var response = await _http.SendAsync(request);
            if (response.IsSuccessStatusCode)
            {
                var json = await response.Content.ReadAsStringAsync();
                var result = JsonSerializer.Deserialize<OpenRouterResponse>(json);
                return result?.Choices?.FirstOrDefault()?.Message?.Content
                       ?? "Xin lỗi, tôi không thể tạo câu trả lời từ OpenRouter.";
            }

            var errJson = await response.Content.ReadAsStringAsync();
            _logger.LogError("OpenRouter API error: {Status} — {Body}", response.StatusCode, errJson);
            return $"Xin lỗi, tôi gặp lỗi khi xử lý câu hỏi. (Error: {response.StatusCode})";
        }
        catch (Exception ex)
        {
            _logger.LogError("OpenRouter Exception: {Msg}", ex.Message);
            return "⏳ Lỗi kết nối OpenRouter.";
        }
    }

    private List<object> BuildMessages(string question, string context, List<string>? history)
    {
        var messages = new List<object>
        {
            new { role = "system", content = SystemPrompt }
        };

        if (history is { Count: > 0 })
        {
            // Simple approach: add history as alternating user/assistant messages if formatted well.
            // But since our history might just be raw strings, we just bundle them as context for now.
            var historyStr = "LỊCH SỬ HỘI THOẠI:\n" + string.Join("\n", history.TakeLast(6));
            messages.Add(new { role = "user", content = historyStr });
            messages.Add(new { role = "assistant", content = "Tôi đã ghi nhận lịch sử." });
        }

        var sb = new StringBuilder();
        if (!string.IsNullOrWhiteSpace(context))
        {
            sb.AppendLine("CONTEXT (tài liệu tham khảo):");
            sb.AppendLine(context);
            sb.AppendLine();
        }
        sb.AppendLine($"CÂU HỎI CỦA SINH VIÊN: {question}");

        messages.Add(new { role = "user", content = sb.ToString() });

        return messages;
    }

    // JSON response models
    private class OpenRouterResponse
    {
        [JsonPropertyName("choices")] public List<Choice>? Choices { get; set; }
    }
    private class Choice
    {
        [JsonPropertyName("message")] public Message? Message { get; set; }
    }
    private class Message
    {
        [JsonPropertyName("content")] public string? Content { get; set; }
    }
    private class OpenRouterStreamChunk
    {
        [JsonPropertyName("choices")] public List<StreamChoice>? Choices { get; set; }
    }
    private class StreamChoice
    {
        [JsonPropertyName("delta")] public Delta? Delta { get; set; }
    }
    private class Delta
    {
        [JsonPropertyName("content")] public string? Content { get; set; }
    }
}
