namespace EduChatbot.Core.Interfaces;

public record RagResponse(string Answer, List<SourceReference> Sources);
public record SourceReference(string DocumentName, string ChunkContent, double RelevanceScore);

public interface IRagPipelineService
{
    Task<RagResponse> QueryAsync(string question, List<string>? conversationHistory = null);
    IAsyncEnumerable<string> StreamQueryAsync(string question, List<string>? conversationHistory = null, CancellationToken ct = default);
}
