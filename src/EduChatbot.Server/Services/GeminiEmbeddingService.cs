using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using EduChatbot.Core.Interfaces;

namespace EduChatbot.Server.Services;

/// <summary>
/// Gọi Google Gemini Embedding API thật.
/// Model: gemini-embedding-001 (3072 dimensions)
/// Tự động retry khi gặp 429 TooManyRequests.
/// </summary>
public class GeminiEmbeddingService : IEmbeddingService
{
    private readonly HttpClient _http;
    private readonly string _apiKey;
    private readonly ILogger<GeminiEmbeddingService> _logger;
    private const int MaxRetries = 5;

    public string ModelName => "gemini-embedding-001";

    public GeminiEmbeddingService(string apiKey, ILogger<GeminiEmbeddingService> logger)
    {
        _apiKey = apiKey;
        _logger = logger;
        _http = new HttpClient { Timeout = TimeSpan.FromSeconds(60) };
    }

    public async Task<float[]> GetEmbeddingAsync(string text)
    {
        var url = $"https://generativelanguage.googleapis.com/v1beta/models/gemini-embedding-001:embedContent?key={_apiKey}";

        var request = new
        {
            model = "models/gemini-embedding-001",
            content = new { parts = new[] { new { text = TruncateText(text) } } }
        };

        for (int attempt = 0; attempt <= MaxRetries; attempt++)
        {
            var response = await _http.PostAsJsonAsync(url, request);

            if (response.IsSuccessStatusCode)
            {
                var json = await response.Content.ReadAsStringAsync();
                var result = JsonSerializer.Deserialize<GeminiEmbeddingResponse>(json);
                return result?.Embedding?.Values ?? throw new Exception("Empty embedding response");
            }

            if (response.StatusCode == HttpStatusCode.TooManyRequests)
            {
                int waitSec = (int)Math.Pow(2, attempt + 1); // 2, 4, 8, 16, 32 seconds
                _logger.LogWarning("Gemini 429 rate limit. Retry {Attempt}/{Max} after {Wait}s...",
                    attempt + 1, MaxRetries, waitSec);
                await Task.Delay(waitSec * 1000);
                continue;
            }

            var errBody = await response.Content.ReadAsStringAsync();
            _logger.LogError("Gemini Embedding API error: {Status} — {Body}", response.StatusCode, errBody);
            throw new Exception($"Gemini API error: {response.StatusCode}");
        }

        throw new Exception("Gemini API: Max retries exceeded (429 TooManyRequests)");
    }

    public async Task<List<float[]>> GetEmbeddingsAsync(List<string> texts)
    {
        var results = new List<float[]>();
        foreach (var text in texts)
        {
            results.Add(await GetEmbeddingAsync(text));
            await Task.Delay(500); // Rate limiting: ~2 requests/sec to stay safe
        }
        return results;
    }

    /// <summary>
    /// Gemini embedding limit: ~2048 tokens. Truncate to ~6000 chars to be safe.
    /// </summary>
    private string TruncateText(string text)
    {
        const int maxChars = 6000;
        return text.Length > maxChars ? text[..maxChars] : text;
    }

    // Response models
    private class GeminiEmbeddingResponse
    {
        [JsonPropertyName("embedding")]
        public EmbeddingData? Embedding { get; set; }
    }

    private class EmbeddingData
    {
        [JsonPropertyName("values")]
        public float[]? Values { get; set; }
    }
}
