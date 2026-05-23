using System.Text;
using EduChatbot.Core.Interfaces;
using iText.Kernel.Pdf;
using iText.Kernel.Pdf.Canvas.Parser;
using iText.Kernel.Pdf.Canvas.Parser.Listener;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Presentation;

namespace EduChatbot.Server.Services;

/// <summary>
/// Đọc nội dung text thật từ file PDF, TXT, DOCX, và PPTX.
/// Hỗ trợ: .pdf, .txt, .docx, .pptx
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
            ".docx" => ExtractFromDocx(filePath),
            ".pptx" => ExtractFromPptx(filePath),
            _ => throw new NotSupportedException($"Định dạng '{ext}' chưa được hỗ trợ. Chỉ hỗ trợ .pdf, .txt, .docx, .pptx")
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

        _logger.LogInformation("Extracted {Pages} pages, {Chars} characters from PDF", doc.GetNumberOfPages(), sb.Length);
        return sb.ToString();
    }

    private string ExtractFromDocx(string filePath)
    {
        var sb = new StringBuilder();
        using (var doc = WordprocessingDocument.Open(filePath, false))
        {
            var body = doc.MainDocumentPart?.Document.Body;
            if (body != null)
            {
                // Iterate paragraphs
                foreach (var paragraph in body.Descendants<DocumentFormat.OpenXml.Wordprocessing.Paragraph>())
                {
                    string text = paragraph.InnerText;
                    if (!string.IsNullOrWhiteSpace(text))
                    {
                        sb.AppendLine(text);
                    }
                }
            }
        }

        _logger.LogInformation("Extracted {Chars} characters from DOCX", sb.Length);
        return sb.ToString();
    }

    private string ExtractFromPptx(string filePath)
    {
        var sb = new StringBuilder();
        using (var presentationDocument = PresentationDocument.Open(filePath, false))
        {
            var presentationPart = presentationDocument.PresentationPart;
            if (presentationPart != null && presentationPart.Presentation != null)
            {
                var slideIdList = presentationPart.Presentation.SlideIdList;
                if (slideIdList != null)
                {
                    int slideIndex = 1;
                    foreach (var slideId in slideIdList.Elements<SlideId>())
                    {
                        var slidePart = presentationPart.GetPartById(slideId.RelationshipId!) as SlidePart;
                        if (slidePart != null && slidePart.Slide != null)
                        {
                            sb.AppendLine($"--- Slide {slideIndex} ---");
                            
                            // Extract text from shapes / elements inside the slide
                            var text = slidePart.Slide.InnerText;
                            if (!string.IsNullOrWhiteSpace(text))
                            {
                                sb.AppendLine(text);
                            }
                            sb.AppendLine();
                            slideIndex++;
                        }
                    }
                }
            }
        }

        _logger.LogInformation("Extracted {Chars} characters from PPTX", sb.Length);
        return sb.ToString();
    }
}
