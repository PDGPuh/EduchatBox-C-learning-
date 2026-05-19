using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.AspNetCore.SignalR.Client;

namespace EduChatbot.WPF.Views;

public partial class ChatView : UserControl
{
    private HubConnection? _chatHub;
    private int _currentSessionId;
    private TextBlock? _currentBotTextBlock;
    private readonly StringBuilder _currentBotText = new();

    public ChatView()
    {
        InitializeComponent();
        _ = ConnectAndCreateSession();
    }

    private async Task ConnectAndCreateSession()
    {
        try
        {
            _chatHub = new HubConnectionBuilder()
                .WithUrl("http://localhost:5050/hubs/chat")
                .WithAutomaticReconnect()
                .Build();

            _chatHub.On<string>("ReceiveToken", token =>
            {
                Dispatcher.Invoke(() =>
                {
                    _currentBotText.Append(token);
                    if (_currentBotTextBlock != null)
                        _currentBotTextBlock.Text = _currentBotText.ToString();
                    MessagesScroll.ScrollToEnd();
                });
            });

            _chatHub.On<string>("MessageComplete", sourcesJson =>
            {
                Dispatcher.Invoke(() =>
                {
                    // Add sources if available
                    if (!string.IsNullOrEmpty(sourcesJson) && sourcesJson != "[]")
                    {
                        AddSourcesBlock(sourcesJson);
                    }
                    _currentBotTextBlock = null;
                    _currentBotText.Clear();
                    BtnSend.IsEnabled = true;
                    TxtInput.IsEnabled = true;
                    SessionInfo.Text = "Sẵn sàng trả lời câu hỏi...";
                });
            });

            _chatHub.On<int, string>("SessionCreated", (id, title) =>
            {
                _currentSessionId = id;
            });

            await _chatHub.StartAsync();
            await _chatHub.InvokeAsync("CreateSession");
            SessionInfo.Text = "Đã kết nối server ✓";
        }
        catch
        {
            SessionInfo.Text = "⚠ Chưa kết nối server — Hãy chạy EduChatbot.Server trước";
        }
    }

    private void TxtInput_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && !string.IsNullOrWhiteSpace(TxtInput.Text))
        {
            BtnSend_Click(sender, e);
        }
    }

    private async void BtnSend_Click(object sender, RoutedEventArgs e)
    {
        var message = TxtInput.Text.Trim();
        if (string.IsNullOrWhiteSpace(message) || _chatHub?.State != HubConnectionState.Connected)
            return;

        // Add user message
        AddUserBubble(message);
        TxtInput.Text = "";
        BtnSend.IsEnabled = false;
        TxtInput.IsEnabled = false;
        SessionInfo.Text = "🤖 Đang trả lời...";

        // Prepare bot bubble for streaming
        _currentBotText.Clear();
        _currentBotTextBlock = AddStreamingBotBubble();

        try
        {
            await _chatHub.InvokeAsync("SendMessage", _currentSessionId, message);
        }
        catch (Exception ex)
        {
            if (_currentBotTextBlock != null)
                _currentBotTextBlock.Text = $"❌ Lỗi: {ex.Message}";
            BtnSend.IsEnabled = true;
            TxtInput.IsEnabled = true;
        }
    }

    private async void BtnNewSession_Click(object sender, RoutedEventArgs e)
    {
        MessagesPanel.Children.Clear();
        EmptyStatePanel.Visibility = Visibility.Visible;
        if (_chatHub?.State == HubConnectionState.Connected)
            await _chatHub.InvokeAsync("CreateSession");
    }

    private void AddUserBubble(string text)
    {
        EmptyStatePanel.Visibility = Visibility.Collapsed;
        var border = new Border
        {
            Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#eff6ff")), // Pastel Blue
            CornerRadius = new CornerRadius(20, 20, 4, 20),
            Padding = new Thickness(18, 12, 18, 12),
            Margin = new Thickness(100, 8, 0, 8),
            HorizontalAlignment = HorizontalAlignment.Right
        };

        border.Child = new TextBlock
        {
            Text = text,
            Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#1e3a8a")),
            FontSize = 15,
            TextWrapping = TextWrapping.Wrap,
            FontFamily = new FontFamily("Segoe UI")
        };

        MessagesPanel.Children.Add(border);
        MessagesScroll.ScrollToEnd();
    }

    private void AddBotBubble(string text)
    {
        EmptyStatePanel.Visibility = Visibility.Collapsed;
        var border = new Border
        {
            Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#ffffff")),
            BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#e2e8f0")),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(20, 20, 20, 4),
            Padding = new Thickness(18, 12, 18, 12),
            Margin = new Thickness(0, 8, 100, 8),
            HorizontalAlignment = HorizontalAlignment.Left
        };

        // Add soft shadow
        var shadow = new System.Windows.Media.Effects.DropShadowEffect
        {
            BlurRadius = 15,
            ShadowDepth = 2,
            Direction = 270,
            Color = (Color)ColorConverter.ConvertFromString("#1e293b"),
            Opacity = 0.04
        };
        border.Effect = shadow;

        border.Child = new TextBlock
        {
            Text = text,
            Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#334155")),
            FontSize = 15,
            TextWrapping = TextWrapping.Wrap,
            FontFamily = new FontFamily("Segoe UI")
        };

        MessagesPanel.Children.Add(border);
        MessagesScroll.ScrollToEnd();
    }

    private TextBlock AddStreamingBotBubble()
    {
        EmptyStatePanel.Visibility = Visibility.Collapsed;
        var border = new Border
        {
            Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#ffffff")),
            BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#e2e8f0")),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(20, 20, 20, 4),
            Padding = new Thickness(18, 12, 18, 12),
            Margin = new Thickness(0, 8, 100, 8),
            HorizontalAlignment = HorizontalAlignment.Left
        };
        
        var shadow = new System.Windows.Media.Effects.DropShadowEffect
        {
            BlurRadius = 15,
            ShadowDepth = 2,
            Direction = 270,
            Color = (Color)ColorConverter.ConvertFromString("#1e293b"),
            Opacity = 0.04
        };
        border.Effect = shadow;

        var tb = new TextBlock
        {
            Text = "▌",
            Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#334155")),
            FontSize = 15,
            TextWrapping = TextWrapping.Wrap,
            FontFamily = new FontFamily("Segoe UI")
        };

        border.Child = tb;
        MessagesPanel.Children.Add(border);
        MessagesScroll.ScrollToEnd();
        return tb;
    }

    private void AddSourcesBlock(string sourcesJson)
    {
        var expander = new Expander
        {
            Header = "📚 Nguồn tài liệu tham khảo",
            Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#64748b")),
            FontSize = 13,
            Margin = new Thickness(0, 4, 100, 12),
            FontFamily = new FontFamily("Segoe UI"),
            FontWeight = FontWeights.SemiBold
        };

        var border = new Border
        {
            Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#f8fafc")),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(12),
            Margin = new Thickness(0, 8, 0, 0),
            BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#e2e8f0")),
            BorderThickness = new Thickness(1)
        };

        var tb = new TextBlock
        {
            Text = sourcesJson.Replace("[", "").Replace("]", "").Replace("{", "").Replace("}", "\n"),
            Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#475569")),
            FontSize = 12,
            TextWrapping = TextWrapping.Wrap,
            FontFamily = new FontFamily("Consolas")
        };

        border.Child = tb;
        expander.Content = border;
        MessagesPanel.Children.Add(expander);
    }
}
