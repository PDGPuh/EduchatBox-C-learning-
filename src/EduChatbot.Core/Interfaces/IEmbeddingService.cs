namespace EduChatbot.Core.Interfaces;

public interface IEmbeddingService
{
    string ModelName { get; }
    Task<float[]> GetEmbeddingAsync(string text);
    Task<List<float[]>> GetEmbeddingsAsync(List<string> texts);
}
