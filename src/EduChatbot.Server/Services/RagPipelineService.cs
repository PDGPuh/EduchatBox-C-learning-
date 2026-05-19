using System.Runtime.CompilerServices;
using EduChatbot.Core.Interfaces;

namespace EduChatbot.Server.Services;

public class RagPipelineService : IRagPipelineService
{
    private readonly IEmbeddingService _embedding;
    private readonly IVectorStoreService _vectorStore;

    public RagPipelineService(IEmbeddingService embedding, IVectorStoreService vectorStore)
    {
        _embedding = embedding;
        _vectorStore = vectorStore;
    }

    public async Task<RagResponse> QueryAsync(string question, List<string>? conversationHistory = null)
    {
        var queryEmbed = await _embedding.GetEmbeddingAsync(question);
        var results = await _vectorStore.SearchAsync(queryEmbed, topK: 3);

        string context = string.Join("\n---\n", results.Select(r => r.Content));
        string answer = GenerateMockAnswer(question, context);

        var sources = results.Select(r => new SourceReference(
            r.Metadata.GetValueOrDefault("document", "Tài liệu"),
            r.Content.Length > 200 ? r.Content[..200] + "..." : r.Content,
            r.Score)).ToList();

        return new RagResponse(answer, sources);
    }

    public async IAsyncEnumerable<string> StreamQueryAsync(
        string question, List<string>? conversationHistory = null,
        [EnumeratorCancellation] CancellationToken ct = default)
    {
        var response = await QueryAsync(question, conversationHistory);
        var words = response.Answer.Split(' ');

        foreach (var word in words)
        {
            if (ct.IsCancellationRequested) yield break;
            yield return word + " ";
            await Task.Delay(50, ct); // Simulate typing effect
        }
    }

    private string GenerateMockAnswer(string question, string context)
    {
        string q = question.ToLower();

        if (q.Contains("con trỏ") || q.Contains("pointer"))
            return "Con trỏ (pointer) trong C là một biến đặc biệt lưu trữ địa chỉ bộ nhớ của một biến khác. Khai báo con trỏ: `int *ptr;`. Toán tử `&` lấy địa chỉ biến, toán tử `*` truy cập giá trị tại địa chỉ đó. Con trỏ rất quan trọng trong C vì cho phép thao tác trực tiếp với bộ nhớ, truyền tham chiếu vào hàm, và cấp phát bộ nhớ động bằng malloc/calloc.";

        if (q.Contains("mảng") || q.Contains("array"))
            return "Mảng (array) trong C là tập hợp các phần tử cùng kiểu dữ liệu, được lưu trữ liên tiếp trong bộ nhớ. Khai báo: `int arr[5] = {1,2,3,4,5};`. Chỉ số mảng bắt đầu từ 0. Mảng hai chiều: `int matrix[3][3];`. Lưu ý: C không kiểm tra giới hạn mảng, truy cập ngoài phạm vi gây lỗi undefined behavior.";

        if (q.Contains("hàm") || q.Contains("function"))
            return "Hàm trong C là một khối lệnh thực hiện một nhiệm vụ cụ thể. Cú pháp: `kiểu_trả_về tên_hàm(tham_số) { thân_hàm; return giá_trị; }`. C hỗ trợ truyền tham trị (pass by value) và truyền tham chiếu (pass by reference thông qua con trỏ). Hàm đệ quy là hàm gọi lại chính nó.";

        if (q.Contains("vòng lặp") || q.Contains("for") || q.Contains("while"))
            return "C có 3 loại vòng lặp: `for(khởi_tạo; điều_kiện; cập_nhật)`, `while(điều_kiện)`, và `do...while(điều_kiện)`. Vòng for dùng khi biết trước số lần lặp. Vòng while kiểm tra điều kiện trước. Vòng do-while thực hiện ít nhất 1 lần rồi mới kiểm tra. Dùng `break` để thoát và `continue` để bỏ qua vòng lặp hiện tại.";

        if (q.Contains("struct") || q.Contains("cấu trúc"))
            return "Cấu trúc (struct) trong C cho phép gom nhóm các biến khác kiểu thành một đơn vị. Khai báo: `struct SinhVien { char ten[50]; int tuoi; float diem; };`. Truy cập thành viên bằng dấu chấm (.) hoặc mũi tên (->) nếu dùng con trỏ. Dùng `typedef` để tạo tên ngắn gọn hơn.";

        if (q.Contains("file"))
            return "Xử lý file trong C dùng kiểu FILE*. Mở file: `fopen(\"file.txt\", \"r\")`. Đóng: `fclose(fp)`. Ghi: `fprintf()`, `fputs()`. Đọc: `fscanf()`, `fgets()`. Luôn kiểm tra NULL sau fopen. Chế độ: \"r\" (đọc), \"w\" (ghi đè), \"a\" (ghi thêm), \"rb\"/\"wb\" (nhị phân).";

        if (q.Contains("kiểu dữ liệu") || q.Contains("data type") || q.Contains("biến"))
            return "C có các kiểu dữ liệu cơ bản: int (4 bytes, số nguyên), float (4 bytes, số thực), double (8 bytes, số thực kép), char (1 byte, ký tự). Khai báo biến: `int x = 10;`. Hằng số: `const int MAX = 100;` hoặc `#define PI 3.14`. Biến có phạm vi cục bộ (trong hàm) hoặc toàn cục.";

        // Default: extract from context
        if (!string.IsNullOrEmpty(context) && context.Length > 100)
            return $"Dựa trên tài liệu môn Lập trình C: {context[..Math.Min(300, context.Length)]}...";

        return "Xin lỗi, tôi không tìm thấy thông tin liên quan trong tài liệu. Vui lòng hỏi câu hỏi khác về nội dung môn Lập trình C.";
    }
}
