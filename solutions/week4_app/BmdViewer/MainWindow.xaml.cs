using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using BmdCore;

namespace BmdViewer;

public partial class MainWindow : Window
{
    readonly ResultStore _store = new(Path.Combine(AppContext.BaseDirectory, "results.db"));

    public MainWindow()
    {
        InitializeComponent();
        ShowHistory();
    }

    async void OnScanClick(object sender, RoutedEventArgs e)
    {
        var subject = SubjectBox.Text.Trim();
        if (subject.Length == 0) { StatusText.Text = "대상 번호를 입력하세요."; return; }
        ScanButton.IsEnabled = false;
        StatusText.Text = "스캔 중입니다.";
        try
        {
            var frame = await ScanClient.ScanAsync("127.0.0.1", 5005, TimeSpan.FromSeconds(5));
            var result = await Task.Run(() => BmdCalculator.Compute(frame));
            _store.Save(subject, result, DateTime.UtcNow);
            Show(result);
            ShowHistory();
            StatusText.Text = "완료했습니다.";
        }
        catch (Exception ex)
        {
            ScanImage.Source = null;
            ResultText.Text = "결과 없음";
            StatusText.Text = $"실패: {ex.Message}";
        }
        finally { ScanButton.IsEnabled = true; }
    }

    void Show(BmdResult r)
    {
        // 0~1.6 g/cm2를 검정~흰색으로 표시합니다.
        var pixels = Array.ConvertAll(r.Map, v => (byte)(Math.Clamp(v / 1.6, 0, 1) * 255));
        ScanImage.Source = BitmapSource.Create(r.Cols, r.Rows, 96, 96, PixelFormats.Gray8, null, pixels, r.Cols);
        ResultText.Text = $"BMD  {r.MeanBmd:F3} g/cm²\n면적  {r.AreaCm2:F2} cm²\nBMC  {r.BmcG:F2} g";
    }

    void ShowHistory() =>
        HistoryList.ItemsSource = _store.Recent().Select(x => $"{x.SubjectId}   {x.MeanBmd:F3} g/cm²").ToList();
}
