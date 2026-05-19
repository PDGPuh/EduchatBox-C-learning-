using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Net.Http;
using System.Net.Http.Json;
using System.Windows;
using System.Windows.Controls;
using LiveChartsCore;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using Microsoft.AspNetCore.SignalR.Client;
using SkiaSharp;

namespace EduChatbot.WPF.Views;

public partial class DashboardView : UserControl, INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;
    private readonly HttpClient _http = new() { BaseAddress = new Uri("http://localhost:5050") };
    private HubConnection? _progressHub;

    public ObservableCollection<BenchmarkCard> Cards { get; } = new();

    private ISeries[] _chartSeries = Array.Empty<ISeries>();
    public ISeries[] ChartSeries
    {
        get => _chartSeries;
        set { _chartSeries = value; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ChartSeries))); }
    }

    private Axis[] _xAxes = Array.Empty<Axis>();
    public Axis[] XAxes
    {
        get => _xAxes;
        set { _xAxes = value; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(XAxes))); }
    }

    public Axis[] YAxes { get; set; } = { new Axis { MinLimit = 0, MaxLimit = 1, LabelsPaint = new SolidColorPaint(SKColors.LightSlateGray) } };
    public SolidColorPaint LegendTextPaint { get; set; } = new SolidColorPaint(SKColors.LightSlateGray);

    public DashboardView()
    {
        InitializeComponent();
        DataContext = this;
        ScoreCards.ItemsSource = Cards;
        _ = ConnectSignalR();
        _ = LoadResults();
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
                    BenchmarkProgress.Visibility = Visibility.Visible;
                    BenchProgressBar.Value = percent;
                    BenchProgressText.Text = message;
                });
            });

            _progressHub.On<int, string>("JobCompleted", (jobId, message) =>
            {
                Dispatcher.Invoke(() =>
                {
                    BenchmarkProgress.Visibility = Visibility.Collapsed;
                    BtnRunBenchmark.IsEnabled = true;
                    _ = LoadResults();
                });
            });

            await _progressHub.StartAsync();
        }
        catch { }
    }

    private async Task LoadResults()
    {
        try
        {
            var runs = await _http.GetFromJsonAsync<List<BenchmarkRunDto>>("/api/benchmark/summary");
            if (runs == null || runs.Count == 0) return;

            Dispatcher.Invoke(() =>
            {
                Cards.Clear();
                EmptyState.Visibility = Visibility.Collapsed;

                var names = new List<string>();
                var faithfulnessValues = new List<double>();
                var relevancyValues = new List<double>();
                var precisionValues = new List<double>();
                var recallValues = new List<double>();

                foreach (var r in runs.OrderByDescending(x => x.OverallScore))
                {
                    Cards.Add(new BenchmarkCard
                    {
                        Name = r.Name,
                        EmbeddingModel = r.EmbeddingModel,
                        PipelineType = r.PipelineType,
                        Faithfulness = r.AvgFaithfulness.ToString("F3"),
                        Relevancy = r.AvgAnswerRelevancy.ToString("F3"),
                        Precision = r.AvgContextPrecision.ToString("F3"),
                        Recall = r.AvgContextRecall.ToString("F3"),
                        Overall = r.OverallScore.ToString("F3")
                    });

                    names.Add(r.Name);
                    faithfulnessValues.Add(r.AvgFaithfulness);
                    relevancyValues.Add(r.AvgAnswerRelevancy);
                    precisionValues.Add(r.AvgContextPrecision);
                    recallValues.Add(r.AvgContextRecall);
                }

                ChartSeries = new ISeries[]
                {
                    new ColumnSeries<double> { Name = "Faithfulness", Values = faithfulnessValues, Fill = new SolidColorPaint(SKColors.LightGreen) },
                    new ColumnSeries<double> { Name = "Relevancy", Values = relevancyValues, Fill = new SolidColorPaint(SKColors.LightBlue) },
                    new ColumnSeries<double> { Name = "Precision", Values = precisionValues, Fill = new SolidColorPaint(SKColors.Orange) },
                    new ColumnSeries<double> { Name = "Recall", Values = recallValues, Fill = new SolidColorPaint(SKColors.MediumPurple) }
                };

                XAxes = new Axis[] 
                { 
                    new Axis 
                    { 
                        Labels = names, 
                        LabelsPaint = new SolidColorPaint(SKColors.LightSlateGray) 
                    } 
                };
            });
        }
        catch { }
    }

    private async void BtnRunBenchmark_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            BtnRunBenchmark.IsEnabled = false;
            BenchmarkProgress.Visibility = Visibility.Visible;
            BenchProgressText.Text = "Đang gửi yêu cầu benchmark...";
            BenchProgressBar.Value = 0;

            var response = await _http.PostAsync("/api/benchmark/start", null);
            if (!response.IsSuccessStatusCode)
            {
                MessageBox.Show("Lỗi khi gửi yêu cầu benchmark!", "Lỗi");
                BtnRunBenchmark.IsEnabled = true;
                BenchmarkProgress.Visibility = Visibility.Collapsed;
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Không kết nối được server: {ex.Message}", "Lỗi");
            BtnRunBenchmark.IsEnabled = true;
            BenchmarkProgress.Visibility = Visibility.Collapsed;
        }
    }

    public class BenchmarkCard
    {
        public string Name { get; set; } = "";
        public string EmbeddingModel { get; set; } = "";
        public string PipelineType { get; set; } = "";
        public string Faithfulness { get; set; } = "0";
        public string Relevancy { get; set; } = "0";
        public string Precision { get; set; } = "0";
        public string Recall { get; set; } = "0";
        public string Overall { get; set; } = "0";
    }

    private class BenchmarkRunDto
    {
        public string Name { get; set; } = "";
        public string EmbeddingModel { get; set; } = "";
        public string ChunkingStrategy { get; set; } = "";
        public string PipelineType { get; set; } = "";
        public double AvgFaithfulness { get; set; }
        public double AvgAnswerRelevancy { get; set; }
        public double AvgContextPrecision { get; set; }
        public double AvgContextRecall { get; set; }
        public double OverallScore { get; set; }
    }
}
