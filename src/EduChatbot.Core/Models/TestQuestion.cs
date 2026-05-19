namespace EduChatbot.Core.Models;

public class TestQuestion
{
    public int Id { get; set; }
    public string Question { get; set; } = string.Empty;
    public string GroundTruth { get; set; } = string.Empty; // Expected correct answer
    public string Category { get; set; } = string.Empty; // e.g., "Biến & kiểu dữ liệu", "Hàm", "Con trỏ"
    public string Difficulty { get; set; } = "Medium"; // Easy, Medium, Hard
}
