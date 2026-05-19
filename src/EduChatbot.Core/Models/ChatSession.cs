namespace EduChatbot.Core.Models;

public class ChatSession
{
    public int Id { get; set; }
    public string Title { get; set; } = "Phiên chat mới";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? LastMessageAt { get; set; }

    public ICollection<ChatMessage> Messages { get; set; } = new List<ChatMessage>();
}
