using System.Collections.ObjectModel;
using System.Net.Http;
using System.Net.Http.Json;
using System.Windows;
using System.Windows.Controls;
using Microsoft.AspNetCore.SignalR.Client;

namespace EduChatbot.WPF.Views;

public partial class DocumentView : UserControl
{
    private readonly HttpClient _http = new() { BaseAddress = new Uri("http://localhost:5050") };
    private HubConnection? _progressHub;

    public ObservableCollection<DocItem> Documents { get; } = new();

    public DocumentView()
    {
        InitializeComponent();
        DocList.ItemsSource = Documents;
        _ = ConnectSignalR();
        _ = LoadDocuments();
    }

    private async Task ConnectSignalR()
    {
        try
        {
            _progressHub = new HubConnectionBuilder()
                .WithUrl("http://localhost:5050/hubs/progress")
                .WithAutomaticReconnect()
                .Build();

            _progressHub.On<int, int, string>("ReceiveProgress", (jobId, percent, message) =>
            {
                Dispatcher.Invoke(() =>
                {
                    ProgressOverlay.Visibility = Visibility.Visible;
                    ProgressBar.Value = percent;
                    ProgressPercent.Text = $"{percent}%";
                    ProgressText.Text = message;
                });
            });

            _progressHub.On<int, string>("JobCompleted", (jobId, message) =>
            {
                Dispatcher.Invoke(() =>
                {
                    ProgressOverlay.Visibility = Visibility.Collapsed;
                    MessageBox.Show(message, "✅ Hoàn thành", MessageBoxButton.OK, MessageBoxImage.Information);
                    _ = LoadDocuments();
                });
            });

            _progressHub.On<int, string>("JobFailed", (jobId, error) =>
            {
                Dispatcher.Invoke(() =>
                {
                    ProgressOverlay.Visibility = Visibility.Collapsed;
                    MessageBox.Show(error, "❌ Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                });
            });

            await _progressHub.StartAsync();
        }
        catch { /* Server may not be running yet */ }
    }

    private async Task LoadDocuments()
    {
        try
        {
            var docs = await _http.GetFromJsonAsync<List<DocApiItem>>("/api/documents");
            if (docs == null) return;

            Dispatcher.Invoke(() =>
            {
                Documents.Clear();
                foreach (var d in docs)
                {
                    Documents.Add(new DocItem
                    {
                        FileName = d.FileName,
                        Subject = d.Subject,
                        Chapter = d.Chapter,
                        StatusDisplay = d.Status switch
                        {
                            0 => "🟡 Pending",
                            1 => "🔵 Processing",
                            2 => "🟢 Completed",
                            3 => "🔴 Failed",
                            _ => "?"
                        },
                        StatusColor = d.Status switch
                        {
                            0 => "#f59e0b",
                            2 => "#22c55e",
                            3 => "#ef4444",
                            _ => "#60a5fa"
                        },
                        ChunkCount = d.TotalChunks > 0 ? $"{d.TotalChunks} chunks" : ""
                    });
                }
            });
        }
        catch { }
    }

    private async void BtnUpload_Click(object sender, RoutedEventArgs e) => await UploadDoc();
    private async void UploadZone_Click(object sender, System.Windows.Input.MouseButtonEventArgs e) => await UploadDoc();

    private async Task UploadDoc()
    {
        // Open file picker
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Filter = "PDF files (*.pdf)|*.pdf|Text files (*.txt)|*.txt|All files (*.*)|*.*",
            Title = "Chọn tài liệu để upload"
        };

        if (dialog.ShowDialog() != true) return;

        try
        {
            var filePath = dialog.FileName;
            var fileName = System.IO.Path.GetFileName(filePath);

            // Build multipart form data
            using var content = new MultipartFormDataContent();
            var fileBytes = await System.IO.File.ReadAllBytesAsync(filePath);
            var fileContent = new ByteArrayContent(fileBytes);
            fileContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("application/octet-stream");
            content.Add(fileContent, "file", fileName);
            content.Add(new StringContent("Lập trình C"), "subject");

            ProgressOverlay.Visibility = Visibility.Visible;
            ProgressText.Text = $"Đang upload '{fileName}'...";
            ProgressBar.Value = 5;

            var response = await _http.PostAsync("/api/documents/upload", content);

            if (response.IsSuccessStatusCode)
            {
                ProgressText.Text = "Đã upload! Worker đang xử lý (parse → chunk → embed)...";
                ProgressBar.Value = 10;
                await LoadDocuments();
            }
            else
            {
                var error = await response.Content.ReadAsStringAsync();
                ProgressOverlay.Visibility = Visibility.Collapsed;
                MessageBox.Show($"Upload thất bại: {error}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        catch (Exception ex)
        {
            ProgressOverlay.Visibility = Visibility.Collapsed;
            MessageBox.Show($"Không kết nối được server: {ex.Message}\nHãy chạy EduChatbot.Server trước.",
                "Lỗi kết nối", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    public class DocItem
    {
        public string FileName { get; set; } = "";
        public string Subject { get; set; } = "";
        public string Chapter { get; set; } = "";
        public string StatusDisplay { get; set; } = "";
        public string StatusColor { get; set; } = "#64748b";
        public string ChunkCount { get; set; } = "";
    }

    private class DocApiItem
    {
        public string FileName { get; set; } = "";
        public string Subject { get; set; } = "";
        public string Chapter { get; set; } = "";
        public int Status { get; set; }
        public int TotalChunks { get; set; }
    }
}
