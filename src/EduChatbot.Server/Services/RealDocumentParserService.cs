using System.Text;
using EduChatbot.Core.Interfaces;
using iText.Kernel.Pdf;
using iText.Kernel.Pdf.Canvas.Parser;
using iText.Kernel.Pdf.Canvas.Parser.Listener;

namespace EduChatbot.Server.Services;

/// <summary>
/// Đọc nội dung text thật từ file PDF sử dụng iText7.
/// Hỗ trợ: .pdf, .txt
/// </summary>
public class RealDocumentParserService : IDocumentParserService
{
    private readonly ILogger<RealDocumentParserService> _logger;

    public RealDocumentParserService(ILogger<RealDocumentParserService> logger)
    {
        _logger = logger;
    }

    public async Task<string> ParseAsync(string filePath)
    {
        string ext = Path.GetExtension(filePath).ToLower();
        _logger.LogInformation("Parsing file: {FilePath} (type: {Ext})", filePath, ext);

        return ext switch
        {
            ".pdf" => ExtractFromPdf(filePath),
            ".txt" => await File.ReadAllTextAsync(filePath, Encoding.UTF8),
            _ => throw new NotSupportedException($"Định dạng '{ext}' chưa được hỗ trợ. Chỉ hỗ trợ .pdf và .txt")
        };
    }

    private string ExtractFromPdf(string filePath)
    {
        var sb = new StringBuilder();
        using var reader = new PdfReader(filePath);
        using var doc = new PdfDocument(reader);

        for (int i = 1; i <= doc.GetNumberOfPages(); i++)
        {
            var page = doc.GetPage(i);
            var strategy = new SimpleTextExtractionStrategy();
            string text = PdfTextExtractor.GetTextFromPage(page, strategy);
            sb.AppendLine(text);
            sb.AppendLine(); // Page break
        }

        _logger.LogInformation("Extracted {Pages} pages, {Chars} characters", doc.GetNumberOfPages(), sb.Length);
        return sb.ToString();
    }
}
