using EduChatbot.Core.Enums;

namespace EduChatbot.Core.Models;

public class Document
{
    public int Id { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string OriginalFileName { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string Chapter { get; set; } = string.Empty;
    public DateTime UploadedAt { get; set; } = DateTime.UtcNow;
    public ProcessingStatus Status { get; set; } = ProcessingStatus.Pending;
    public int TotalChunks { get; set; }
    public string FilePath { get; set; } = string.Empty;
    public long FileSizeBytes { get; set; }

    public ICollection<TextChunk> Chunks { get; set; } = new List<TextChunk>();
    public ICollection<ProcessingJob> Jobs { get; set; } = new List<ProcessingJob>();
}
