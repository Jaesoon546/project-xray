using System.Windows;

namespace BoneScan.Viewer;

public partial class App : Application
{
    // --screenshot 파일.png : 스캔을 한 번 하고 화면을 저장한 뒤 끝냅니다(자동 시험용).
    async void OnStartup(object sender, StartupEventArgs e)
    {
        var w = new MainWindow();
        w.Show();
        if (e.Args is ["--screenshot", var path])
        {
            await w.ScanAsync();
            w.SaveScreenshot(path);
            Shutdown(w.LastScanSucceeded ? 0 : 1);
        }
    }
}
