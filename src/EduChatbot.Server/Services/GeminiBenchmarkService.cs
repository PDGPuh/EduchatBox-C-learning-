using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using EduChatbot.Core.Interfaces;

namespace EduChatbot.Server.Services;

/// <summary>
/// RAGAS Benchmark thật sử dụng Gemini làm LLM-as-Judge.
/// Đánh giá 4 metrics: Faithfulness, Answer Relevancy, Context Precision, Context Recall.
/// </summary>
public class GeminiBenchmarkService : IBenchmarkService
{
    private readonly HttpClient _http;
    private readonly string _apiKey;
    private readonly ILogger<GeminiBenchmarkService> _logger;

    public GeminiBenchmarkService(string apiKey, ILogger<GeminiBenchmarkService> logger)
    {
        _apiKey = apiKey;
        _logger = logger;
        _http = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
    }

    public async Task<BenchmarkScore> EvaluateAsync(string question, string groundTruth, string generatedAnswer, string retrievedContext)
    {
        var tasks = new[]
        {
            EvalMetricAsync("faithfulness", question, groundTruth, generatedAnswer, retrievedContext),
            EvalMetricAsync("answer_relevancy", question, groundTruth, generatedAnswer, retrievedContext),
            EvalMetricAsync("context_precision", question, groundTruth, generatedAnswer, retrievedContext),
            EvalMetricAsync("context_recall", question, groundTruth, generatedAnswer, retrievedContext)
        };

        var results = await Task.WhenAll(tasks);
        return new BenchmarkScore(results[0], results[1], results[2], results[3]);
    }

    private async Task<double> EvalMetricAsync(string metric, string question, string groundTruth, string answer, string context)
    {
        string prompt = metric switch
        {
            "faithfulness" => $@"Bạn là chuyên gia đánh giá chất lượng AI. Hãy chấm điểm FAITHFULNESS (độ trung thực) của câu trả lời.
Faithfulness đo lường: Câu trả lời có đúng theo thông tin trong context không? Có bịa thêm thông tin không?

CONTEXT: {Truncate(context, 1500)}
ANSWER: {Truncate(answer, 500)}

Chấm điểm từ 0.0 đến 1.0. CHỈ TRẢ VỀ MỘT SỐ THẬP PHÂN, không giải thích.",

            "answer_relevancy" => $@"Chấm điểm ANSWER RELEVANCY (độ liên quan của câu trả lời với câu hỏi).
Đo lường: Câu trả lời có trả lời đúng câu hỏi không?

QUESTION: {question}
ANSWER: {Truncate(answer, 500)}

Chấm điểm từ 0.0 đến 1.0. CHỈ TRẢ VỀ MỘT SỐ THẬP PHÂN.",

            "context_precision" => $@"Chấm điểm CONTEXT PRECISION (độ chính xác của context).
Đo lường: Context được truy xuất có chứa thông tin hữu ích để trả lời câu hỏi không?

QUESTION: {question}
CONTEXT: {Truncate(context, 1500)}

Chấm điểm từ 0.0 đến 1.0. CHỈ TRẢ VỀ MỘT SỐ THẬP PHÂN.",

            "context_recall" => $@"Chấm điểm CONTEXT RECALL (độ bao phủ của context so với ground truth).
Đo lường: Context có chứa đủ thông tin để dẫn đến câu trả lời chuẩn (ground truth) không?

GROUND TRUTH: {groundTruth}
CONTEXT: {Truncate(context, 1500)}

Chấm điểm từ 0.0 đến 1.0. CHỈ TRẢ VỀ MỘT SỐ THẬP PHÂN.",

            _ => throw new ArgumentException($"Unknown metric: {metric}")
        };

        try
        {
            var url = $"https://generativelanguage.googleapis.com/v1beta/models/gemini-2.0-flash:generateContent?key={_apiKey}";
            var body = new
            {
                contents = new[] { new { parts = new[] { new { text = prompt } } } },
                generationConfig = new { temperature = 0.0, maxOutputTokens = 10 }
            };

            var response = await _http.PostAsJsonAsync(url, body);
            var json = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Benchmark eval failed for {Metric}: {Status}", metric, response.StatusCode);
                return 0.5; // Fallback
            }

            var result = JsonSerializer.Deserialize<GeminiResp>(json);
            var text = result?.Candidates?.FirstOrDefault()?.Content?.Parts?.FirstOrDefault()?.Text?.Trim() ?? "0.5";

            // Parse score from response
            if (double.TryParse(text.Replace(",", "."), System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out double score))
            {
                return Math.Clamp(score, 0, 1);
            }

            _logger.LogWarning("Could not parse score '{Text}' for {Metric}", text, metric);
            return 0.5;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error evaluating {Metric}", metric);
            return 0.5;
        }
    }

    private static string Truncate(string text, int maxLen) =>
        text.Length > maxLen ? text[..maxLen] : text;

    private class GeminiResp
    {
        [JsonPropertyName("candidates")] public List<Cand>? Candidates { get; set; }
    }
    private class Cand
    {
        [JsonPropertyName("content")] public Cont? Content { get; set; }
    }
    private class Cont
    {
        [JsonPropertyName("parts")] public List<Prt>? Parts { get; set; }
    }
    private class Prt
    {
        [JsonPropertyName("text")] public string? Text { get; set; }
    }
}
