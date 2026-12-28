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
        // 4주차 실습 3. 아래 순서로 채우세요.
        // 1) 버튼을 잠그고 상태 문구 바꾸기
        // 2) await ScanClient.ScanAsync("127.0.0.1", 5005, TimeSpan.FromSeconds(5))
        // 3) await Task.Run(() => BmdCalculator.Compute(frame))
        // 4) _store.Save(...), Show(result), ShowHistory()
        // 5) catch: 이전 결과가 남지 않게 화면을 비우고 오류를 표시
        // 6) finally: 버튼 다시 켜기
        await Task.CompletedTask;
        StatusText.Text = "OnScanClick을 구현하세요.";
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
