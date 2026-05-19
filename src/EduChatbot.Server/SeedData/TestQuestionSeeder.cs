using EduChatbot.Core.Models;
using EduChatbot.Server.Data;

namespace EduChatbot.Server;

public static class TestQuestionSeeder
{
    public static void Seed(AppDbContext db)
    {
        if (db.TestQuestions.Any()) return;

        var questions = new List<TestQuestion>
        {
            new() { Question = "Ngôn ngữ C được phát triển bởi ai và vào năm nào?", GroundTruth = "Dennis Ritchie tại Bell Labs năm 1972", Category = "Giới thiệu", Difficulty = "Easy" },
            new() { Question = "Hàm main() trong C có vai trò gì?", GroundTruth = "Hàm main() là điểm bắt đầu (entry point) của chương trình C", Category = "Cấu trúc chương trình", Difficulty = "Easy" },
            new() { Question = "Quá trình biên dịch chương trình C gồm mấy giai đoạn?", GroundTruth = "4 giai đoạn: Tiền xử lý, Biên dịch, Hợp dịch, Liên kết", Category = "Biên dịch", Difficulty = "Medium" },
            new() { Question = "Kiểu int trong C chiếm bao nhiêu byte?", GroundTruth = "4 bytes", Category = "Kiểu dữ liệu", Difficulty = "Easy" },
            new() { Question = "Sự khác nhau giữa float và double là gì?", GroundTruth = "float chiếm 4 bytes (đơn), double chiếm 8 bytes (kép), double có độ chính xác cao hơn", Category = "Kiểu dữ liệu", Difficulty = "Easy" },
            new() { Question = "Khai báo hằng số trong C bằng cách nào?", GroundTruth = "Dùng từ khóa const hoặc chỉ thị #define", Category = "Biến & hằng", Difficulty = "Easy" },
            new() { Question = "Biến cục bộ và biến toàn cục khác nhau thế nào?", GroundTruth = "Biến cục bộ khai báo trong hàm chỉ có hiệu lực trong hàm đó, biến toàn cục khai báo ngoài hàm có hiệu lực toàn chương trình", Category = "Phạm vi biến", Difficulty = "Medium" },
            new() { Question = "Toán tử % trong C dùng để làm gì?", GroundTruth = "Toán tử chia lấy dư (modulo)", Category = "Toán tử", Difficulty = "Easy" },
            new() { Question = "Toán tử ++ có nghĩa gì?", GroundTruth = "Toán tử tăng giá trị biến thêm 1", Category = "Toán tử", Difficulty = "Easy" },
            new() { Question = "Liệt kê các toán tử so sánh trong C?", GroundTruth = "==, !=, >, <, >=, <=", Category = "Toán tử", Difficulty = "Easy" },
            new() { Question = "Toán tử && và || khác gì nhau?", GroundTruth = "&& là AND logic (cả hai đúng), || là OR logic (ít nhất một đúng)", Category = "Toán tử", Difficulty = "Medium" },
            new() { Question = "Cú pháp câu lệnh if-else trong C?", GroundTruth = "if (điều_kiện) { } else if (điều_kiện_2) { } else { }", Category = "Điều khiển", Difficulty = "Easy" },
            new() { Question = "Khi nào nên dùng switch-case thay vì if-else?", GroundTruth = "Khi so sánh một biến với nhiều giá trị hằng số cụ thể", Category = "Điều khiển", Difficulty = "Medium" },
            new() { Question = "Sự khác nhau giữa vòng lặp while và do-while?", GroundTruth = "while kiểm tra điều kiện trước khi thực hiện, do-while thực hiện ít nhất 1 lần rồi mới kiểm tra", Category = "Vòng lặp", Difficulty = "Medium" },
            new() { Question = "Lệnh break trong vòng lặp có tác dụng gì?", GroundTruth = "Thoát khỏi vòng lặp ngay lập tức", Category = "Vòng lặp", Difficulty = "Easy" },
            new() { Question = "Lệnh continue khác gì với break?", GroundTruth = "continue bỏ qua phần còn lại của vòng lặp hiện tại và chuyển sang vòng tiếp, break thoát hẳn khỏi vòng lặp", Category = "Vòng lặp", Difficulty = "Medium" },
            new() { Question = "Cú pháp vòng lặp for trong C?", GroundTruth = "for (khởi_tạo; điều_kiện; cập_nhật) { thân vòng lặp }", Category = "Vòng lặp", Difficulty = "Easy" },
            new() { Question = "Hàm trong C được định nghĩa như thế nào?", GroundTruth = "kiểu_trả_về tên_hàm(danh_sách_tham_số) { thân hàm; return giá_trị; }", Category = "Hàm", Difficulty = "Easy" },
            new() { Question = "Truyền tham trị và truyền tham chiếu khác gì nhau?", GroundTruth = "Truyền tham trị: hàm nhận bản sao, không thay đổi biến gốc. Truyền tham chiếu: hàm nhận địa chỉ, có thể thay đổi biến gốc", Category = "Hàm", Difficulty = "Medium" },
            new() { Question = "Hàm đệ quy là gì? Cho ví dụ?", GroundTruth = "Hàm gọi lại chính nó. Ví dụ: tính giai thừa n! = n * (n-1)!", Category = "Hàm", Difficulty = "Medium" },
            new() { Question = "Chỉ số mảng trong C bắt đầu từ bao nhiêu?", GroundTruth = "Bắt đầu từ 0", Category = "Mảng", Difficulty = "Easy" },
            new() { Question = "Khai báo mảng một chiều 5 phần tử kiểu int?", GroundTruth = "int arr[5]; hoặc int arr[5] = {1,2,3,4,5};", Category = "Mảng", Difficulty = "Easy" },
            new() { Question = "Mảng hai chiều trong C được khai báo thế nào?", GroundTruth = "int matrix[hàng][cột]; ví dụ: int matrix[3][3];", Category = "Mảng", Difficulty = "Medium" },
            new() { Question = "Chuỗi ký tự trong C được biểu diễn thế nào?", GroundTruth = "Mảng các ký tự kết thúc bằng ký tự null '\\0'", Category = "Chuỗi", Difficulty = "Medium" },
            new() { Question = "Hàm strlen() dùng để làm gì?", GroundTruth = "Trả về độ dài của chuỗi (không tính ký tự null)", Category = "Chuỗi", Difficulty = "Easy" },
            new() { Question = "Hàm strcmp() trả về gì?", GroundTruth = "Trả về 0 nếu hai chuỗi bằng nhau, giá trị âm/dương nếu khác nhau", Category = "Chuỗi", Difficulty = "Medium" },
            new() { Question = "Con trỏ trong C là gì?", GroundTruth = "Biến lưu trữ địa chỉ bộ nhớ của biến khác", Category = "Con trỏ", Difficulty = "Easy" },
            new() { Question = "Toán tử & và * trong con trỏ có ý nghĩa gì?", GroundTruth = "& lấy địa chỉ của biến, * truy cập giá trị tại địa chỉ con trỏ trỏ tới (dereferencing)", Category = "Con trỏ", Difficulty = "Medium" },
            new() { Question = "Mối quan hệ giữa con trỏ và mảng?", GroundTruth = "Tên mảng là con trỏ trỏ đến phần tử đầu tiên. arr tương đương &arr[0]", Category = "Con trỏ", Difficulty = "Hard" },
            new() { Question = "Hàm malloc() dùng để làm gì?", GroundTruth = "Cấp phát bộ nhớ động trên heap, trả về con trỏ void*", Category = "Con trỏ", Difficulty = "Medium" },
            new() { Question = "Tại sao phải gọi free() sau khi dùng malloc()?", GroundTruth = "Để giải phóng bộ nhớ đã cấp phát, tránh rò rỉ bộ nhớ (memory leak)", Category = "Con trỏ", Difficulty = "Medium" },
            new() { Question = "Con trỏ hàm là gì?", GroundTruth = "Con trỏ lưu địa chỉ của một hàm, cho phép gọi hàm gián tiếp qua con trỏ", Category = "Con trỏ", Difficulty = "Hard" },
            new() { Question = "Cấu trúc (struct) trong C dùng để làm gì?", GroundTruth = "Gom nhóm các biến khác kiểu dữ liệu thành một đơn vị logic", Category = "Cấu trúc", Difficulty = "Easy" },
            new() { Question = "Từ khóa typedef dùng để làm gì?", GroundTruth = "Tạo tên mới (alias) cho một kiểu dữ liệu đã có", Category = "Cấu trúc", Difficulty = "Medium" },
            new() { Question = "Toán tử -> trong C dùng khi nào?", GroundTruth = "Truy cập thành viên của struct thông qua con trỏ", Category = "Cấu trúc", Difficulty = "Medium" },
            new() { Question = "Hàm fopen() dùng để làm gì?", GroundTruth = "Mở file, trả về con trỏ FILE*", Category = "File I/O", Difficulty = "Easy" },
            new() { Question = "Chế độ mở file \"w\" khác gì \"a\"?", GroundTruth = "\"w\" ghi đè (tạo mới hoặc xóa nội dung cũ), \"a\" ghi thêm vào cuối file", Category = "File I/O", Difficulty = "Medium" },
            new() { Question = "Tại sao cần kiểm tra NULL sau fopen()?", GroundTruth = "Vì fopen trả về NULL nếu không mở được file (file không tồn tại, không có quyền)", Category = "File I/O", Difficulty = "Medium" },
            new() { Question = "Chỉ thị #include dùng để làm gì?", GroundTruth = "Chèn nội dung của file header vào chương trình trước khi biên dịch", Category = "Tiền xử lý", Difficulty = "Easy" },
            new() { Question = "Chỉ thị #define khác gì const?", GroundTruth = "#define là macro thay thế văn bản ở giai đoạn tiền xử lý, const tạo biến hằng có kiểu dữ liệu", Category = "Tiền xử lý", Difficulty = "Hard" },
            new() { Question = "Biến static trong hàm có đặc điểm gì?", GroundTruth = "Giữ giá trị giữa các lần gọi hàm, chỉ được khởi tạo một lần", Category = "Phạm vi biến", Difficulty = "Hard" },
            new() { Question = "Hàm printf() thuộc thư viện nào?", GroundTruth = "Thư viện stdio.h (Standard Input/Output)", Category = "Giới thiệu", Difficulty = "Easy" },
            new() { Question = "Toán tử dịch bit << và >> hoạt động thế nào?", GroundTruth = "<< dịch bit sang trái (nhân 2), >> dịch bit sang phải (chia 2)", Category = "Toán tử", Difficulty = "Hard" },
            new() { Question = "Khi nào mảng vượt quá giới hạn chỉ số?", GroundTruth = "Khi truy cập chỉ số ngoài phạm vi 0 đến n-1, gây lỗi undefined behavior", Category = "Mảng", Difficulty = "Medium" },
            new() { Question = "Hàm calloc() khác malloc() thế nào?", GroundTruth = "calloc cấp phát và khởi tạo về 0, nhận 2 tham số (số phần tử, kích thước); malloc chỉ cấp phát, nhận 1 tham số", Category = "Con trỏ", Difficulty = "Hard" },
            new() { Question = "Làm sao để đổi giá trị 2 biến bằng con trỏ?", GroundTruth = "Dùng hàm swap nhận 2 con trỏ: void swap(int *a, int *b) { int temp=*a; *a=*b; *b=temp; }", Category = "Con trỏ", Difficulty = "Medium" },
            new() { Question = "Enum trong C là gì?", GroundTruth = "Kiểu dữ liệu liệt kê, gán tên cho các hằng số nguyên liên tiếp", Category = "Kiểu dữ liệu", Difficulty = "Medium" },
            new() { Question = "Union khác struct ở điểm nào?", GroundTruth = "Union chia sẻ bộ nhớ giữa các thành viên (chỉ 1 thành viên active), struct cấp phát riêng cho mỗi thành viên", Category = "Cấu trúc", Difficulty = "Hard" },
            new() { Question = "Hàm strcat() dùng để làm gì?", GroundTruth = "Nối (concatenate) chuỗi nguồn vào cuối chuỗi đích", Category = "Chuỗi", Difficulty = "Easy" },
            new() { Question = "Viết chương trình Hello World trong C?", GroundTruth = "#include <stdio.h>\\nint main() { printf(\"Hello, World!\"); return 0; }", Category = "Giới thiệu", Difficulty = "Easy" },
        };

        db.TestQuestions.AddRange(questions);
        db.SaveChanges();
    }
}
