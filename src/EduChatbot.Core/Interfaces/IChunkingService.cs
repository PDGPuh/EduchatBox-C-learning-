using EduChatbot.Core.Enums;

namespace EduChatbot.Core.Interfaces;

public interface IChunkingService
{
    List<string> Chunk(string text, ChunkingStrategy strategy, int maxTokens = 512, int overlap = 50);
}
