namespace EduChatbot.Core.Interfaces;

public record VectorSearchResult(string ChunkId, string Content, double Score, Dictionary<string, string> Metadata);

public interface IVectorStoreService
{
    Task AddAsync(string id, float[] embedding, string content, Dictionary<string, string> metadata);
    Task<List<VectorSearchResult>> SearchAsync(float[] queryEmbedding, int topK = 5);
    Task ClearAsync();
    int Count { get; }
}
