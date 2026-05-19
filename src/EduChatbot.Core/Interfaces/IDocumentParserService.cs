namespace EduChatbot.Core.Interfaces;

public interface IDocumentParserService
{
    Task<string> ParseAsync(string filePath);
}
