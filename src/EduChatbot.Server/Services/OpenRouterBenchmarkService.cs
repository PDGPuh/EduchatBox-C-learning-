using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using EduChatbot.Core.Interfaces;

namespace EduChatbot.Server.Services;

/// <summary>
/// RAGAS Benchmark sử dụng OpenRouter (OpenAI format) làm LLM-as-Judge.
/// Đánh giá 4 metrics: Faithfulness, Answer Relevancy, Context Precision, Context Recall.
/// </summary>
public class OpenRouterBenchmarkService : IBenchmarkService
{
    private readonly HttpClient _http;
    private readonly string _apiKey;
    private readonly string _modelName;
    private readonly ILogger<OpenRouterBenchmarkService> _logger;

    public OpenRouterBenchmarkService(string apiKey, string modelName, ILogger<OpenRouterBenchmarkService> logger)
    {
        _apiKey = apiKey;
        _modelName = modelName;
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
            var url = "https://openrouter.ai/api/v1/chat/completions";
            var body = new
            {
                model = _modelName,
                messages = new[] { new { role = "user", content = prompt } },
                temperature = 0.0,
                max_tokens = 10
            };

            var request = new HttpRequestMessage(HttpMethod.Post, url)
            {
                Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json")
            };
            request.Headers.Add("Authorization", $"Bearer {_apiKey}");
            request.Headers.Add("HTTP-Referer", "http://localhost:5050");
            request.Headers.Add("X-Title", "EduChatbot");

            var response = await _http.SendAsync(request);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Benchmark eval failed for {Metric}: {Status}", metric, response.StatusCode);
                return 0.5; // Fallback
            }

            var json = await response.Content.ReadAsStringAsync();
            var result = JsonSerializer.Deserialize<OpenRouterResp>(json);
            var text = result?.Choices?.FirstOrDefault()?.Message?.Content?.Trim() ?? "0.5";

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

    private class OpenRouterResp
    {
        [JsonPropertyName("choices")] public List<Cand>? Choices { get; set; }
    }
    private class Cand
    {
        [JsonPropertyName("message")] public Cont? Message { get; set; }
    }
    private class Cont
    {
        [JsonPropertyName("content")] public string? Content { get; set; }
    }
}
