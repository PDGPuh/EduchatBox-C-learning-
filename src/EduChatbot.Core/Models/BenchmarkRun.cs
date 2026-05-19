namespace EduChatbot.Core.Models;

public class BenchmarkRun
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string EmbeddingModel { get; set; } = string.Empty;
    public string ChunkingStrategy { get; set; } = string.Empty;
    public string PipelineType { get; set; } = "RAG"; // "RAG" or "FineTuned"
    public DateTime StartedAt { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedAt { get; set; }
    public double AvgFaithfulness { get; set; }
    public double AvgAnswerRelevancy { get; set; }
    public double AvgContextPrecision { get; set; }
    public double AvgContextRecall { get; set; }
    public double OverallScore { get; set; }

    public ICollection<BenchmarkResult> Results { get; set; } = new List<BenchmarkResult>();
}
