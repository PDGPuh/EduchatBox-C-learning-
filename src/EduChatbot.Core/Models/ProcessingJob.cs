using EduChatbot.Core.Enums;

namespace EduChatbot.Core.Models;

public class ProcessingJob
{
    public int Id { get; set; }
    public int? DocumentId { get; set; }
    public JobType Type { get; set; }
    public ProcessingStatus Status { get; set; } = ProcessingStatus.Pending;
    public int ProgressPercent { get; set; }
    public string StatusMessage { get; set; } = "Đang chờ xử lý...";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public string? ErrorMessage { get; set; }

    public Document? Document { get; set; }
}
