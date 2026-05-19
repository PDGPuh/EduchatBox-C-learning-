namespace EduChatbot.Core.Interfaces;

public record BenchmarkScore(double Faithfulness, double AnswerRelevancy, double ContextPrecision, double ContextRecall);

public interface IBenchmarkService
{
    Task<BenchmarkScore> EvaluateAsync(string question, string groundTruth, string generatedAnswer, string retrievedContext);
}
