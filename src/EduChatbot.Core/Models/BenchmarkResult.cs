namespace EduChatbot.Core.Models;

public class BenchmarkResult
{
    public int Id { get; set; }
    public int BenchmarkRunId { get; set; }
    public int TestQuestionId { get; set; }
    public string GeneratedAnswer { get; set; } = string.Empty;
    public string RetrievedContextJson { get; set; } = "[]";
    public double Faithfulness { get; set; }
    public double AnswerRelevancy { get; set; }
    public double ContextPrecision { get; set; }
    public double ContextRecall { get; set; }
    public double OverallScore { get; set; }
    public double LatencyMs { get; set; }

    public BenchmarkRun BenchmarkRun { get; set; } = null!;
    public TestQuestion TestQuestion { get; set; } = null!;
}
