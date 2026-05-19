using System.Collections.Concurrent;
using EduChatbot.Core.Interfaces;

namespace EduChatbot.Server.Services;

public class VectorStoreService : IVectorStoreService
{
    private readonly ConcurrentDictionary<string, VectorEntry> _store = new();
    public int Count => _store.Count;

    public Task AddAsync(string id, float[] embedding, string content, Dictionary<string, string> metadata)
    {
        _store[id] = new VectorEntry(embedding, content, metadata);
        return Task.CompletedTask;
    }

    public Task<List<VectorSearchResult>> SearchAsync(float[] queryEmbedding, int topK = 5)
    {
        var results = _store
            .Select(kvp => new VectorSearchResult(
                kvp.Key, kvp.Value.Content,
                CosineSimilarity(queryEmbedding, kvp.Value.Embedding),
                kvp.Value.Metadata))
            .OrderByDescending(r => r.Score)
            .Take(topK)
            .ToList();
        return Task.FromResult(results);
    }

    public Task ClearAsync() { _store.Clear(); return Task.CompletedTask; }

    private static double CosineSimilarity(float[] a, float[] b)
    {
        if (a.Length != b.Length) return 0;
        double dot = 0, magA = 0, magB = 0;
        for (int i = 0; i < a.Length; i++)
        {
            dot += a[i] * b[i];
            magA += a[i] * a[i];
            magB += b[i] * b[i];
        }
        double denom = Math.Sqrt(magA) * Math.Sqrt(magB);
        return denom == 0 ? 0 : dot / denom;
    }

    private record VectorEntry(float[] Embedding, string Content, Dictionary<string, string> Metadata);
}
