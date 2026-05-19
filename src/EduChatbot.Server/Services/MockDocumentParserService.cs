using EduChatbot.Core.Interfaces;

namespace EduChatbot.Server.Services;

/// <summary>
/// Mock document parser — trả về nội dung mẫu về Lập trình C
/// thay vì parse PDF/DOCX thật (vì chưa có API key).
/// </summary>
public class MockDocumentParserService : IDocumentParserService
{
    private static readonly string SampleCProgrammingContent = @"
# Chương 1: Giới thiệu Ngôn ngữ Lập trình C

## 1.1 Lịch sử ngôn ngữ C
Ngôn ngữ C được phát triển bởi Dennis Ritchie tại phòng thí nghiệm Bell Labs vào năm 1972. C được thiết kế ban đầu để phát triển hệ điều hành UNIX. C là ngôn ngữ lập trình bậc trung, kết hợp các đặc điểm của ngôn ngữ bậc cao và ngôn ngữ bậc thấp.

## 1.2 Cấu trúc chương trình C
Một chương trình C cơ bản bao gồm:
- Các chỉ thị tiền xử lý (#include, #define)
- Hàm main() - điểm bắt đầu chương trình
- Các khai báo biến
- Các câu lệnh và biểu thức
- Các hàm do người dùng định nghĩa

Ví dụ chương trình Hello World:
```c
#include <stdio.h>
int main() {
    printf(""Hello, World!"");
    return 0;
}
```

## 1.3 Biên dịch và thực thi
Quá trình biên dịch chương trình C gồm 4 giai đoạn:
1. Tiền xử lý (Preprocessing): Xử lý các chỉ thị #include, #define
2. Biên dịch (Compilation): Chuyển mã nguồn thành mã assembly
3. Hợp dịch (Assembly): Chuyển mã assembly thành mã máy (object file)
4. Liên kết (Linking): Liên kết các object file thành file thực thi

# Chương 2: Kiểu dữ liệu và Biến

## 2.1 Các kiểu dữ liệu cơ bản
C có các kiểu dữ liệu cơ bản sau:
- int: Số nguyên (4 bytes, phạm vi -2^31 đến 2^31-1)
- float: Số thực dấu phẩy động đơn (4 bytes)
- double: Số thực dấu phẩy động kép (8 bytes)
- char: Ký tự (1 byte, phạm vi -128 đến 127)
- void: Không có giá trị

## 2.2 Khai báo biến
Cú pháp khai báo biến: kiểu_dữ_liệu tên_biến;
Ví dụ:
```c
int tuoi = 20;
float diem = 8.5;
char kyTu = 'A';
double pi = 3.14159265;
```

## 2.3 Hằng số
Hằng số được khai báo bằng từ khóa const hoặc #define:
```c
const int MAX = 100;
#define PI 3.14159
```

## 2.4 Phạm vi biến
- Biến cục bộ (local): Khai báo trong hàm, chỉ có hiệu lực trong hàm đó
- Biến toàn cục (global): Khai báo ngoài hàm, có hiệu lực trong toàn bộ chương trình
- Biến static: Giữ giá trị giữa các lần gọi hàm

# Chương 3: Toán tử và Biểu thức

## 3.1 Toán tử số học
- Cộng (+), Trừ (-), Nhân (*), Chia (/), Chia lấy dư (%)
- Toán tử tăng (++) và giảm (--)

## 3.2 Toán tử so sánh
- Bằng (==), Khác (!=), Lớn hơn (>), Nhỏ hơn (<)
- Lớn hơn hoặc bằng (>=), Nhỏ hơn hoặc bằng (<=)

## 3.3 Toán tử logic
- AND (&&), OR (||), NOT (!)
- Toán tử bit: AND (&), OR (|), XOR (^), NOT (~), Dịch trái (<<), Dịch phải (>>)

# Chương 4: Cấu trúc điều khiển

## 4.1 Câu lệnh điều kiện if-else
```c
if (điều_kiện) {
    // khối lệnh khi đúng
} else if (điều_kiện_2) {
    // khối lệnh khi điều kiện 2 đúng
} else {
    // khối lệnh khi tất cả sai
}
```

## 4.2 Câu lệnh switch-case
```c
switch (biểu_thức) {
    case giá_trị_1:
        // khối lệnh 1
        break;
    case giá_trị_2:
        // khối lệnh 2
        break;
    default:
        // khối lệnh mặc định
}
```

## 4.3 Vòng lặp
### Vòng lặp for
```c
for (khởi_tạo; điều_kiện; cập_nhật) {
    // thân vòng lặp
}
```

### Vòng lặp while
```c
while (điều_kiện) {
    // thân vòng lặp
}
```

### Vòng lặp do-while
```c
do {
    // thân vòng lặp
} while (điều_kiện);
```

## 4.4 Lệnh break và continue
- break: Thoát khỏi vòng lặp ngay lập tức
- continue: Bỏ qua phần còn lại của vòng lặp hiện tại, chuyển sang vòng lặp tiếp theo

# Chương 5: Hàm (Functions)

## 5.1 Định nghĩa hàm
```c
kiểu_trả_về tên_hàm(danh_sách_tham_số) {
    // thân hàm
    return giá_trị;
}
```

## 5.2 Truyền tham số
- Truyền theo giá trị (pass by value): Hàm nhận bản sao của giá trị
- Truyền theo địa chỉ (pass by reference): Hàm nhận địa chỉ của biến, có thể thay đổi giá trị gốc

```c
void swap(int *a, int *b) {
    int temp = *a;
    *a = *b;
    *b = temp;
}
```

## 5.3 Hàm đệ quy
Hàm đệ quy là hàm gọi lại chính nó. Ví dụ tính giai thừa:
```c
int giaiThua(int n) {
    if (n <= 1) return 1;
    return n * giaiThua(n - 1);
}
```

# Chương 6: Mảng (Arrays)

## 6.1 Mảng một chiều
```c
int arr[5] = {1, 2, 3, 4, 5};
// Truy cập phần tử: arr[0], arr[1], ...
```
Lưu ý: Chỉ số mảng bắt đầu từ 0. Mảng có kích thước n thì chỉ số từ 0 đến n-1.

## 6.2 Mảng hai chiều
```c
int matrix[3][3] = {
    {1, 2, 3},
    {4, 5, 6},
    {7, 8, 9}
};
```

## 6.3 Chuỗi ký tự
Chuỗi trong C là mảng các ký tự kết thúc bằng ký tự null '\0'.
```c
char str[] = ""Hello"";
// Tương đương: char str[] = {'H','e','l','l','o','\0'};
```

Các hàm xử lý chuỗi trong string.h:
- strlen(): Độ dài chuỗi
- strcpy(): Sao chép chuỗi
- strcat(): Nối chuỗi
- strcmp(): So sánh chuỗi

# Chương 7: Con trỏ (Pointers)

## 7.1 Khái niệm con trỏ
Con trỏ là biến lưu trữ địa chỉ bộ nhớ của biến khác.
```c
int x = 10;
int *ptr = &x;  // ptr lưu địa chỉ của x
printf(""%d"", *ptr);  // In giá trị tại địa chỉ ptr trỏ tới: 10
```

## 7.2 Con trỏ và mảng
Tên mảng chính là con trỏ trỏ đến phần tử đầu tiên:
```c
int arr[5] = {10, 20, 30, 40, 50};
int *p = arr;  // p trỏ đến arr[0]
printf(""%d"", *(p+2));  // In arr[2] = 30
```

## 7.3 Cấp phát bộ nhớ động
```c
int *p = (int*)malloc(n * sizeof(int));  // Cấp phát n phần tử int
if (p == NULL) {
    printf(""Không đủ bộ nhớ!"");
}
// Sử dụng...
free(p);  // Giải phóng bộ nhớ
```

## 7.4 Con trỏ hàm
Con trỏ hàm cho phép gọi hàm thông qua con trỏ:
```c
int (*funcPtr)(int, int) = &add;
int result = funcPtr(3, 5);  // Gọi hàm add(3,5)
```

# Chương 8: Cấu trúc (Structures)

## 8.1 Định nghĩa cấu trúc
```c
struct SinhVien {
    char ten[50];
    int tuoi;
    float diem;
};

struct SinhVien sv1;
sv1.tuoi = 20;
sv1.diem = 8.5;
```

## 8.2 typedef
```c
typedef struct {
    int x;
    int y;
} Point;

Point p1 = {10, 20};
```

## 8.3 Con trỏ cấu trúc
```c
struct SinhVien *ptr = &sv1;
printf(""%s"", ptr->ten);  // Truy cập thành viên qua con trỏ
```

# Chương 9: File I/O

## 9.1 Mở và đóng file
```c
FILE *fp = fopen(""data.txt"", ""r"");  // Mở file đọc
if (fp == NULL) {
    printf(""Không thể mở file!"");
}
// Đọc/ghi file...
fclose(fp);  // Đóng file
```

## 9.2 Các chế độ mở file
- ""r"": Đọc (read)
- ""w"": Ghi (write) — tạo mới hoặc ghi đè
- ""a"": Ghi thêm (append)
- ""rb"", ""wb"": Đọc/ghi file nhị phân

## 9.3 Đọc và ghi file
```c
// Ghi file text
fprintf(fp, ""Xin chào %s\n"", ten);
fputs(""Hello"", fp);

// Đọc file text
fscanf(fp, ""%s"", buffer);
fgets(buffer, sizeof(buffer), fp);
```
";

    public Task<string> ParseAsync(string filePath)
    {
        // In a real implementation, this would use iText7 for PDF or OpenXml for DOCX.
        // For demo purposes, we return sample C programming content.
        return Task.FromResult(SampleCProgrammingContent);
    }
}
