using EduChatbot.Core.Enums;
using EduChatbot.Core.Interfaces;

namespace EduChatbot.Server.Services;

/// <summary>
/// Chunking service implementing 3 strategies: FixedSize, Paragraph, Semantic.
/// </summary>
public class ChunkingService : IChunkingService
{
    public List<string> Chunk(string text, ChunkingStrategy strategy, int maxTokens = 512, int overlap = 50)
    {
        return strategy switch
        {
            ChunkingStrategy.FixedSize => ChunkFixedSize(text, maxTokens, overlap),
            ChunkingStrategy.Paragraph => ChunkByParagraph(text),
            ChunkingStrategy.Semantic => ChunkBySemantic(text),
            _ => ChunkFixedSize(text, maxTokens, overlap)
        };
    }

    /// <summary>
    /// Cắt theo số ký tự cố định (approximate tokens ≈ chars / 4)
    /// </summary>
    private List<string> ChunkFixedSize(string text, int maxTokens, int overlap)
    {
        var chunks = new List<string>();
        int maxChars = maxTokens * 4; // Approximate: 1 token ≈ 4 chars
        int overlapChars = overlap * 4;
        int start = 0;

        while (start < text.Length)
        {
            int end = Math.Min(start + maxChars, text.Length);
            string chunk = text[start..end].Trim();
            if (!string.IsNullOrWhiteSpace(chunk))
                chunks.Add(chunk);
            start = end - overlapChars;
            if (start >= text.Length) break;
        }

        return chunks;
    }

    /// <summary>
    /// Cắt theo đoạn văn (double newline)
    /// </summary>
    private List<string> ChunkByParagraph(string text)
    {
        var paragraphs = text.Split(new[] { "\n\n", "\r\n\r\n" }, StringSplitOptions.RemoveEmptyEntries);
        var chunks = new List<string>();
        var current = "";

        foreach (var para in paragraphs)
        {
            var trimmed = para.Trim();
            if (string.IsNullOrWhiteSpace(trimmed)) continue;

            if ((current + "\n\n" + trimmed).Length > 2000 && !string.IsNullOrWhiteSpace(current))
            {
                chunks.Add(current.Trim());
                current = trimmed;
            }
            else
            {
                current = string.IsNullOrWhiteSpace(current) ? trimmed : current + "\n\n" + trimmed;
            }
        }

        if (!string.IsNullOrWhiteSpace(current))
            chunks.Add(current.Trim());

        return chunks;
    }

    /// <summary>
    /// Cắt theo heading (# hoặc ##)
    /// </summary>
    private List<string> ChunkBySemantic(string text)
    {
        var lines = text.Split('\n');
        var chunks = new List<string>();
        var current = new List<string>();

        foreach (var line in lines)
        {
            if (line.TrimStart().StartsWith("# ") || line.TrimStart().StartsWith("## "))
            {
                if (current.Count > 0)
                {
                    var chunk = string.Join("\n", current).Trim();
                    if (!string.IsNullOrWhiteSpace(chunk))
                        chunks.Add(chunk);
                    current.Clear();
                }
            }
            current.Add(line);
        }

        if (current.Count > 0)
        {
            var chunk = string.Join("\n", current).Trim();
            if (!string.IsNullOrWhiteSpace(chunk))
                chunks.Add(chunk);
        }

        return chunks;
    }
}
