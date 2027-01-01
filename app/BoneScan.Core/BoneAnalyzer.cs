using System.Runtime.InteropServices;

namespace BoneScan.Core;

/// PeakScore가 Threshold보다 크면 BoneSuspected입니다. 위치는 영상의 행·열(0부터)입니다.
public sealed record Analysis(double PeakScore, int Row, int Col, double MaxShiftPx, double Threshold, double[] ScoreMap)
{
    public bool BoneSuspected => PeakScore > Threshold;
}

/// C++ DLL을 불러 영상을 분석합니다.
public static class BoneAnalyzer
{
    /// 개발용 데이터에서 특이도 90%로 정한 값. results/thresholds.json의 "dual + motion"과 같아야 합니다.
    public const double DefaultThreshold = 14.51;

    [StructLayout(LayoutKind.Sequential)]
    struct BsResult { public double Peak, MaxShift; public int Row, Col; }

    [DllImport("bonescan", CallingConvention = CallingConvention.Cdecl)]
    static extern int bs_analyze(double[] low, double[] high, int rows, int cols, double[] score, double[] bone, out BsResult result);

    public static Analysis Analyze(ScanFrame f, double threshold = DefaultThreshold)
    {
        int n = f.Rows * f.Cols;
        if (f.Low.Length != n || f.High.Length != n) throw new ArgumentException("영상 크기가 맞지 않습니다.");
        double[] score = new double[n], bone = new double[n];
        int status = bs_analyze(ToReal(f.Low), ToReal(f.High), f.Rows, f.Cols, score, bone, out var r);
        if (status != 0) throw new InvalidOperationException(status switch
        {
            -1 => "영상 값이 올바르지 않습니다.",
            -2 => "조직 영역을 찾지 못했습니다.",
            -99 => "C++ 함수가 아직 구현되지 않았습니다.",
            _ => $"계산할 수 없는 영상입니다(코드 {status}).",
        });
        return new Analysis(r.Peak, r.Row, r.Col, r.MaxShift, threshold, score);
    }

    static double[] ToReal(short[] v) => Array.ConvertAll(v, x => x * ScanProtocol.Scale);
}
