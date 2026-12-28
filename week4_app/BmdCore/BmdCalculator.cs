using System.Runtime.InteropServices;

namespace BmdCore;

public sealed record BmdResult(double[] Map, int Rows, int Cols, double MeanBmd, double AreaCm2, double BmcG);

/// 3주차에 만든 C++ DLL을 불러 BMD를 계산합니다.
public static class BmdCalculator
{
    // 단일 에너지 40, 70 keV 기준. data/reference_params.csv와 같은 값입니다.
    const double R = 1.3737434153917187, MuBoneLow = 0.987600, MuBoneHigh = 0.313118;
    const double PixelAreaCm2 = 0.01, BoneThreshold = 0.3;

    [DllImport("bmd_core", CallingConvention = CallingConvention.Cdecl)]
    static extern int bmd_log_attenuation(float[] counts, double i0, int n, double[] outJ);

    [DllImport("bmd_core", CallingConvention = CallingConvention.Cdecl)]
    static extern int bmd_decompose(double[] jl, double[] jh, int n, double r, double muBl, double muBh, double[] outBmd);

    [DllImport("bmd_core", CallingConvention = CallingConvention.Cdecl)]
    static extern int bmd_roi_stats(double[] bmd, byte[] mask, int n, double pixelArea,
                                    out double mean, out double area, out double bmc);

    public static BmdResult Compute(ScanFrame f)
    {
        int n = f.Rows * f.Cols;
        double[] jl = new double[n], jh = new double[n], bmd = new double[n];
        Check(bmd_log_attenuation(f.Low, f.I0Low, n, jl));
        Check(bmd_log_attenuation(f.High, f.I0High, n, jh));
        Check(bmd_decompose(jl, jh, n, R, MuBoneLow, MuBoneHigh, bmd));
        byte[] mask = Array.ConvertAll(bmd, v => (byte)(v > BoneThreshold ? 1 : 0));
        Check(bmd_roi_stats(bmd, mask, n, PixelAreaCm2, out var mean, out var area, out var bmc));
        return new BmdResult(bmd, f.Rows, f.Cols, mean, area, bmc);
    }

    static void Check(int status)
    {
        if (status != 0) throw new InvalidOperationException($"계산 오류 코드 {status} (week3_cpp/include/bmd_core.h 참고)");
    }
}
