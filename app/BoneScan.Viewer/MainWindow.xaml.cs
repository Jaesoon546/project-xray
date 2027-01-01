using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using BoneScan.Core;
using Microsoft.Win32;
using Path = System.IO.Path;

namespace BoneScan.Viewer;

public partial class MainWindow : Window
{
    readonly ResultStore _store = new(Path.Combine(AppContext.BaseDirectory, "results.db"));
    ScanFrame? _frame;
    Analysis? _analysis;

    public bool LastScanSucceeded => _analysis is not null;

    public MainWindow()
    {
        InitializeComponent();
        ShowHistory();
    }

    async void OnScanClick(object sender, RoutedEventArgs e) => await ScanAsync();

    public async Task ScanAsync()
    {
        ScanButton.IsEnabled = false;
        Clear();  // 실패했을 때 이전 대상의 결과가 남지 않도록 먼저 지웁니다
        StatusText.Text = "스캔 중입니다.";
        try
        {
            var frame = await ScanClient.ScanAsync("127.0.0.1", 5005, TimeSpan.FromSeconds(5));
            StatusText.Text = "분석 중입니다.";
            var clock = System.Diagnostics.Stopwatch.StartNew();
            var analysis = await Task.Run(() => BoneAnalyzer.Analyze(frame));
            clock.Stop();
            _store.Save(frame.Name, analysis, DateTime.UtcNow);
            (_frame, _analysis) = (frame, analysis);
            ShowResult();
            ShowHistory();
            StatusText.Text = $"완료했습니다. 계산 시간 {clock.ElapsedMilliseconds} ms";
        }
        catch (Exception ex)
        {
            Clear();
            StatusText.Text = $"실패: {ex.Message}";
        }
        finally { ScanButton.IsEnabled = true; }
    }

    void Clear()
    {
        (_frame, _analysis) = (null, null);
        ScanImage.Source = null;
        Overlay.Children.Clear();
        VerdictText.Text = "결과 없음";
        VerdictText.Foreground = Brushes.Black;
        DetailText.Text = "";
        DicomButton.IsEnabled = false;
    }

    void ShowResult()
    {
        if (_frame is not { } f || _analysis is not { } a) return;
        ScanImage.Source = ScoreCheck.IsChecked == true
            ? Gray(f, i => a.ScoreMap[i] / a.Threshold)
            : Gray(f, i => f.Low[i] * ScanProtocol.Scale);
        Overlay.Children.Clear();
        var color = a.BoneSuspected ? Brushes.OrangeRed : Brushes.Gold;
        var ring = new Ellipse { Width = 36, Height = 36, Stroke = color, StrokeThickness = 2 };
        Canvas.SetLeft(ring, a.Col - 18);
        Canvas.SetTop(ring, a.Row - 18);
        Overlay.Children.Add(ring);
        VerdictText.Text = a.BoneSuspected ? "뼈 의심" : "기준 미만";
        VerdictText.Foreground = a.BoneSuspected ? Brushes.OrangeRed : Brushes.Black;
        DetailText.Text = $"스캔 번호  {f.Name}\n최고 점수  {a.PeakScore:F2} (기준 {a.Threshold:F2})\n" +
                          $"위치  {a.Col * f.PixelMm:F1}, {a.Row * f.PixelMm:F1} mm\n움직임 보정  최대 {a.MaxShiftPx * f.PixelMm:F2} mm";
        DicomButton.IsEnabled = true;
    }

    static BitmapSource Gray(ScanFrame f, Func<int, double> value)
    {
        var pixels = new byte[f.Rows * f.Cols];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = (byte)(Math.Clamp(value(i), 0, 1) * 255);
        return BitmapSource.Create(f.Cols, f.Rows, 96, 96, PixelFormats.Gray8, null, pixels, f.Cols);
    }

    void OnViewChanged(object sender, RoutedEventArgs e) => ShowResult();

    void OnDicomClick(object sender, RoutedEventArgs e)
    {
        if (_frame is not { } f || _analysis is not { } a) return;
        var dialog = new SaveFileDialog { Filter = "DICOM (*.dcm)|*.dcm", FileName = $"{f.Name}.dcm" };
        if (dialog.ShowDialog(this) != true) return;
        try
        {
            DicomExport.Save(dialog.FileName, f, a, DateTime.Now);
            StatusText.Text = $"저장했습니다: {dialog.FileName}";
        }
        catch (Exception ex) { StatusText.Text = $"저장하지 못했습니다: {ex.Message}"; }
    }

    void ShowHistory() => HistoryList.ItemsSource = _store.Recent()
        .Select(x => $"{x.ScanName}   {x.PeakScore:F2}   {(x.BoneSuspected ? "뼈 의심" : "기준 미만")}").ToList();

    public void SaveScreenshot(string path)
    {
        UpdateLayout();
        var root = (FrameworkElement)Content;
        var visual = new DrawingVisual();
        double w = root.ActualWidth + 32, h = root.ActualHeight + 32;
        using (var c = visual.RenderOpen())
        {
            c.DrawRectangle(Brushes.White, null, new Rect(0, 0, w, h));
            c.DrawRectangle(new VisualBrush(root), null, new Rect(16, 16, root.ActualWidth, root.ActualHeight));
        }
        var bitmap = new RenderTargetBitmap((int)(w * 2), (int)(h * 2), 192, 192, PixelFormats.Pbgra32);
        bitmap.Render(visual);
        var png = new PngBitmapEncoder();
        png.Frames.Add(BitmapFrame.Create(bitmap));
        using var file = File.Create(path);
        png.Save(file);
    }
}
