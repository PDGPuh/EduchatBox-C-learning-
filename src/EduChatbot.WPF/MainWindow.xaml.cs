using System.Windows;
using EduChatbot.WPF.Views;

namespace EduChatbot.WPF;

public partial class MainWindow : Window
{
    private readonly DocumentView _documentView;
    private readonly ChatView _chatView;
    private readonly DashboardView _dashboardView;

    public MainWindow()
    {
        InitializeComponent();
        _documentView = new DocumentView();
        _chatView = new ChatView();
        _dashboardView = new DashboardView();

        // Start with Chat view
        MainContent.Content = _chatView;
        HighlightButton(BtnChat);
    }

    private void BtnDocuments_Click(object sender, RoutedEventArgs e)
    {
        MainContent.Content = _documentView;
        HighlightButton(BtnDocuments);
    }

    private void BtnChat_Click(object sender, RoutedEventArgs e)
    {
        MainContent.Content = _chatView;
        HighlightButton(BtnChat);
    }

    private void BtnDashboard_Click(object sender, RoutedEventArgs e)
    {
        MainContent.Content = _dashboardView;
        HighlightButton(BtnDashboard);
    }

    private void HighlightButton(System.Windows.Controls.Button active)
    {
        var inactive = FindResource("NavButton") as Style;
        var activeStyle = FindResource("NavButtonActive") as Style;

        BtnDocuments.Style = inactive;
        BtnChat.Style = inactive;
        BtnDashboard.Style = inactive;
        active.Style = activeStyle;
    }
}