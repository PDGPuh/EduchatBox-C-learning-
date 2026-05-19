# 🎓 EduChatbot - LLM-Powered RAG System

EduChatbot là một hệ thống Trợ lý ảo AI ứng dụng kỹ thuật **RAG (Retrieval-Augmented Generation)**, được thiết kế đặc biệt cho việc hỏi đáp tài liệu môn học (ví dụ: Lập trình C) dành cho sinh viên. Hệ thống kết hợp giữa .NET Core, WPF, SignalR và sức mạnh của các mô hình ngôn ngữ lớn (Gemini, OpenRouter).

## ✨ Tính năng chính

- 📄 **Quản lý & Xử lý Tài liệu Thông minh**: Upload file PDF/TXT. Hệ thống tự động trích xuất nội dung (Parsing), cắt đoạn (Chunking) theo ngữ nghĩa, tạo Vector Embeddings bằng Gemini và lưu trữ để tìm kiếm.
- 💬 **Hỏi đáp thời gian thực (Real-time Chat)**: Giao diện trò chuyện giống ChatGPT, kết nối realtime qua **SignalR**, hỗ trợ stream từng chữ một từ AI.
- 🧠 **Cơ chế RAG (Retrieval-Augmented Generation)**: Tìm kiếm vector thông minh để đưa context từ tài liệu vào câu lệnh LLM, giúp AI trả lời chính xác và tránh bịa đặt (hallucination). Hỗ trợ **OpenRouter (Free Models)** và **Gemini API**.
- 📊 **RAGAS Benchmark & Đánh giá**: Tích hợp module chấm điểm chất lượng câu trả lời bằng phương pháp LLM-as-a-Judge (Faithfulness, Relevancy, Context Precision, Context Recall). Trực quan hóa dữ liệu bằng **LiveCharts**.
- 🚀 **Kiến trúc Background Workers**: Việc xử lý tài liệu nặng và chạy benchmark được giao cho các Background Services chạy ngầm, đảm bảo giao diện luôn mượt mà.

## 🏗️ Kiến trúc Hệ thống

- **Backend (Server)**: ASP.NET Core 8 Web API.
  - Entity Framework Core (SQLite) để lưu trữ metadata tài liệu, lịch sử chat, tiến trình xử lý.
  - Background Workers: Xử lý ngầm các tác vụ nặng.
  - SignalR Hubs: Truyền tải tiến trình xử lý (Progress) và stream tin nhắn về client.
- **Frontend (Client)**: WPF (Windows Presentation Foundation) chạy trên .NET 8.
  - Giao diện Dark Theme hiện đại, mượt mà.
  - LiveChartsCore: Vẽ biểu đồ so sánh RAGAS metrics.
- **AI/LLM Providers**:
  - `Gemini`: Sử dụng model `gemini-embedding-001` cho Vector Embedding (3072 dimensions).
  - `OpenRouter`: Sử dụng model free (`openrouter/free`) cho việc Chat và Benchmark, giải quyết triệt để vấn đề Rate Limit (429 Too Many Requests).

## ⚙️ Hướng dẫn cài đặt & Chạy ứng dụng

### 1. Cấu hình API Keys
Trước khi chạy, bạn cần điền API Keys cho Gemini và OpenRouter.
1. Mở file `src/EduChatbot.Server/appsettings.json`.
2. Thay thế `YOUR_GEMINI_API_KEY_HERE` bằng API key của Google Gemini.
3. Thay thế `YOUR_OPENROUTER_API_KEY_HERE` bằng API key của OpenRouter.

*(Trong môi trường phát triển, bạn nên sao chép `appsettings.json` thành `appsettings.Development.json` và lưu key ở đó để tránh bị commit lên git).*

### 2. Chạy ứng dụng bằng Visual Studio
1. Mở file `EduChatbot.sln` bằng Visual Studio 2022.
2. Chuột phải vào **Solution EduChatbot** trong Solution Explorer -> Chọn **Set Startup Projects...**
3. Chọn **Multiple startup projects**.
4. Set hành động **Start** cho cả 2 project: `EduChatbot.Server` và `EduChatbot.WPF`.
5. Bấm **F5** (Start) để chạy. Visual Studio sẽ bật cả Backend Server và cửa sổ giao diện WPF.

## 📂 Cấu trúc Thư mục

```text
EduChatbot/
├── src/
│   ├── EduChatbot.Core/      # Chứa Models, Interfaces, Enums chung
│   ├── EduChatbot.Server/    # Backend ASP.NET Core API & Workers & SignalR
│   └── EduChatbot.WPF/       # Client Desktop App (Giao diện người dùng)
├── uploads/                  # Nơi lưu trữ tạm các file PDF/TXT do admin tải lên
└── educhatbot.db             # Database SQLite tự động sinh ra khi chạy
```

---
*Phát triển bởi đam mê công nghệ và mong muốn nâng cao chất lượng giáo dục qua AI.*
