using EduChatbot.Core.Interfaces;

namespace EduChatbot.Server.Services;

public class BenchmarkService : IBenchmarkService
{
    public Task<BenchmarkScore> EvaluateAsync(string question, string groundTruth, string generatedAnswer, string retrievedContext)
    {
        // Mock RAGAS-style scoring using simple heuristics
        double faithfulness = CalculateFaithfulness(generatedAnswer, retrievedContext);
        double relevancy = CalculateRelevancy(question, generatedAnswer);
        double precision = CalculateContextPrecision(question, retrievedContext);
        double recall = CalculateContextRecall(groundTruth, retrievedContext);

        return Task.FromResult(new BenchmarkScore(faithfulness, relevancy, precision, recall));
    }

    private double CalculateFaithfulness(string answer, string context)
    {
        if (string.IsNullOrEmpty(context)) return 0.1;
        var answerWords = answer.ToLower().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var contextWords = new HashSet<string>(context.ToLower().Split(' ', StringSplitOptions.RemoveEmptyEntries));
        int overlap = answerWords.Count(w => contextWords.Contains(w));
        return Math.Clamp((double)overlap / Math.Max(answerWords.Length, 1) + 0.3, 0, 1);
    }

    private double CalculateRelevancy(string question, string answer)
    {
        var qWords = question.ToLower().Split(' ', StringSplitOptions.RemoveEmptyEntries).ToHashSet();
        var aWords = answer.ToLower().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        int overlap = aWords.Count(w => qWords.Contains(w));
        return Math.Clamp((double)overlap / Math.Max(qWords.Count, 1) * 0.5 + 0.4, 0, 1);
    }

    private double CalculateContextPrecision(string question, string context)
    {
        if (string.IsNullOrEmpty(context)) return 0.1;
        var qWords = question.ToLower().Split(' ', StringSplitOptions.RemoveEmptyEntries).ToHashSet();
        var cWords = context.ToLower().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        int overlap = cWords.Count(w => qWords.Contains(w));
        return Math.Clamp((double)overlap / Math.Max(cWords.Length, 1) * 5 + 0.3, 0, 1);
    }

    private double CalculateContextRecall(string groundTruth, string context)
    {
        if (string.IsNullOrEmpty(context)) return 0.1;
        var gtWords = groundTruth.ToLower().Split(' ', StringSplitOptions.RemoveEmptyEntries).ToHashSet();
        var cWords = new HashSet<string>(context.ToLower().Split(' ', StringSplitOptions.RemoveEmptyEntries));
        int overlap = gtWords.Count(w => cWords.Contains(w));
        return Math.Clamp((double)overlap / Math.Max(gtWords.Count, 1) + 0.2, 0, 1);
    }
}
