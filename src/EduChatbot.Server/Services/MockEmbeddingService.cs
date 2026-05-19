using EduChatbot.Core.Interfaces;

namespace EduChatbot.Server.Services;

/// <summary>
/// Mock embedding service simulating different embedding models.
/// Generates deterministic pseudo-random vectors based on text hash
/// so the same text always produces the same embedding.
/// </summary>
public class MockEmbeddingService : IEmbeddingService
{
    private const int EmbeddingDimension = 384;
    private readonly string _modelName;
    private readonly int _modelSeed;

    public string ModelName => _modelName;

    public MockEmbeddingService(string modelName, int modelSeed)
    {
        _modelName = modelName;
        _modelSeed = modelSeed;
    }

    public Task<float[]> GetEmbeddingAsync(string text)
    {
        var embedding = GenerateEmbedding(text);
        return Task.FromResult(embedding);
    }

    public Task<List<float[]>> GetEmbeddingsAsync(List<string> texts)
    {
        var embeddings = texts.Select(GenerateEmbedding).ToList();
        return Task.FromResult(embeddings);
    }

    private float[] GenerateEmbedding(string text)
    {
        // Use text hash + model seed to produce deterministic embeddings
        // that differ per model but are consistent for the same text.
        int hash = text.GetHashCode() ^ _modelSeed;
        var rng = new Random(hash);
        var embedding = new float[EmbeddingDimension];

        for (int i = 0; i < EmbeddingDimension; i++)
        {
            embedding[i] = (float)(rng.NextDouble() * 2 - 1); // Range [-1, 1]
        }

        // Normalize to unit vector
        float magnitude = MathF.Sqrt(embedding.Sum(x => x * x));
        for (int i = 0; i < EmbeddingDimension; i++)
        {
            embedding[i] /= magnitude;
        }

        // Boost similarity for semantically related content by incorporating
        // keyword-based signal into the embedding
        InjectKeywordSignal(embedding, text);

        return embedding;
    }

    /// <summary>
    /// Inject keyword-based signal to make embeddings slightly more meaningful.
    /// Words about similar topics will have more similar embeddings.
    /// </summary>
    private void InjectKeywordSignal(float[] embedding, string text)
    {
        var keywords = new Dictionary<string, int>
        {
            {"biến", 0}, {"kiểu dữ liệu", 1}, {"int", 2}, {"float", 3}, {"char", 4},
            {"hàm", 5}, {"function", 6}, {"return", 7}, {"void", 8},
            {"con trỏ", 9}, {"pointer", 10}, {"địa chỉ", 11}, {"malloc", 12},
            {"mảng", 13}, {"array", 14}, {"chỉ số", 15},
            {"vòng lặp", 16}, {"for", 17}, {"while", 18}, {"do", 19},
            {"if", 20}, {"else", 21}, {"switch", 22}, {"case", 23},
            {"cấu trúc", 24}, {"struct", 25}, {"typedef", 26},
            {"file", 27}, {"fopen", 28}, {"fclose", 29},
            {"chuỗi", 30}, {"string", 31}, {"strlen", 32},
            {"đệ quy", 33}, {"recursion", 34}, {"giai thừa", 35},
            {"printf", 36}, {"scanf", 37}, {"include", 38},
            {"toán tử", 39}, {"operator", 40},
        };

        string lower = text.ToLower();
        foreach (var (keyword, index) in keywords)
        {
            if (lower.Contains(keyword) && index < embedding.Length)
            {
                embedding[index] += 0.3f;
            }
        }

        // Re-normalize
        float magnitude = MathF.Sqrt(embedding.Sum(x => x * x));
        if (magnitude > 0)
        {
            for (int i = 0; i < embedding.Length; i++)
                embedding[i] /= magnitude;
        }
    }
}

/// <summary>
/// Factory to create different mock embedding services.
/// </summary>
public static class EmbeddingServiceFactory
{
    public static IEmbeddingService Create(string modelName) => modelName switch
    {
        "multilingual-e5-base" => new MockEmbeddingService("multilingual-e5-base", 42),
        "text-embedding-3-small" => new MockEmbeddingService("text-embedding-3-small", 123),
        "PhoBERT-base" => new MockEmbeddingService("PhoBERT-base", 456),
        "bge-m3" => new MockEmbeddingService("bge-m3", 789),
        _ => new MockEmbeddingService(modelName, 999)
    };
}
