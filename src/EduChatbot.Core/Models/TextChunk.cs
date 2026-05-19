namespace EduChatbot.Core.Models;

public class TextChunk
{
    public int Id { get; set; }
    public int DocumentId { get; set; }
    public string Content { get; set; } = string.Empty;
    public int ChunkIndex { get; set; }
    public string ChunkingStrategy { get; set; } = string.Empty;
    public string EmbeddingModel { get; set; } = string.Empty;
    public string? SourcePage { get; set; }

    // Embedding stored as JSON string of float array
    public string? EmbeddingJson { get; set; }

    public Document Document { get; set; } = null!;
}
