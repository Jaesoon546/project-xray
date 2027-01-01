using System.Buffers.Binary;
using System.Net;
using System.Net.Sockets;
using BoneScan.Core;
using FellowOakDicom;
using FellowOakDicom.Imaging;
using Xunit;

static class Sample
{
    public static byte[] Frame(int rows = 2, int cols = 3, Func<int, short>? value = null)
    {
        int n = rows * cols;
        var f = new byte[ScanProtocol.HeaderSize + n * 4];
        for (int i = 0; i < 2 * n; i++) BinaryPrimitives.WriteInt16LittleEndian(f.AsSpan(40 + i * 2), value?.Invoke(i) ?? (short)(i - 2));
        "DXR1"u8.CopyTo(f);
        BinaryPrimitives.WriteUInt16LittleEndian(f.AsSpan(4), (ushort)rows);
        BinaryPrimitives.WriteUInt16LittleEndian(f.AsSpan(6), (ushort)cols);
        BinaryPrimitives.WriteSingleLittleEndian(f.AsSpan(8), 0.28f);
        "S-01"u8.CopyTo(f.AsSpan(12));
        BinaryPrimitives.WriteUInt32LittleEndian(f.AsSpan(28), (uint)(n * 4));
        BinaryPrimitives.WriteUInt32LittleEndian(f.AsSpan(32), ScanProtocol.Crc32(f.AsSpan(40)));
        return f;
    }

    public static ScanFrame Parse(byte[] f) => ScanProtocol.ParsePayload(ScanProtocol.ParseHeader(f.AsSpan(0, 40)), f[40..]);

    /// 두께가 변하는 조직에 뼈 조각(40, 60) 하나가 있는 모의 영상. 잡음은 고정된 난수입니다.
    public static ScanFrame WithBone(double bone)
    {
        const int rows = 96, cols = 128;
        var rng = new Random(1);
        short[] low = new short[rows * cols], high = new short[rows * cols];
        for (int r = 0; r < rows; r++)
            for (int c = 0; c < cols; c++)
            {
                double tissue = 0.3 + 0.1 * Math.Sin(r / 15.0) + 0.1 * Math.Cos(c / 20.0);
                double b = Math.Abs(r - 40) <= 4 && Math.Abs(c - 60) <= 4 ? bone : 0;
                low[r * cols + c] = (short)((1.7 * tissue + 3 * b + 0.01 * (rng.NextDouble() - 0.5)) * 1e4);
                high[r * cols + c] = (short)((tissue + b + 0.01 * (rng.NextDouble() - 0.5)) * 1e4);
            }
        return new ScanFrame("S-01", rows, cols, 0.28f, low, high);
    }
}

public class ProtocolTests
{
    [Fact]
    public void Crc_matches_known_value() => Assert.Equal(0xCBF43926u, ScanProtocol.Crc32("123456789"u8));

    [Fact]
    public void Good_frame_is_parsed()
    {
        var s = Sample.Parse(Sample.Frame());
        Assert.Equal(("S-01", 2, 3, 0.28f), (s.Name, s.Rows, s.Cols, s.PixelMm));
        Assert.Equal<short>([-2, -1, 0, 1, 2, 3], s.Low);
        Assert.Equal<short>([4, 5, 6, 7, 8, 9], s.High);
    }

    [Theory]
    [InlineData(0)]   // magic
    [InlineData(4)]   // rows
    [InlineData(11)]  // 픽셀 크기
    [InlineData(28)]  // 데이터 길이
    [InlineData(33)]  // CRC
    [InlineData(45)]  // 데이터
    public void Changed_byte_is_rejected(int index)
    {
        var f = Sample.Frame();
        f[index] ^= 0xFF;
        Assert.Throws<InvalidDataException>(() => Sample.Parse(f));
    }

    [Fact]
    public void Short_payload_is_rejected()
    {
        var f = Sample.Frame();
        var h = ScanProtocol.ParseHeader(f.AsSpan(0, 40));
        Assert.Throws<InvalidDataException>(() => ScanProtocol.ParsePayload(h, f[40..^4]));
    }
}

public class ClientTests
{
    static async Task<ScanFrame> ScanFrom(byte[]? reply, double seconds = 5)
    {
        using var server = new TcpListener(IPAddress.Loopback, 0);
        server.Start();
        using var done = new CancellationTokenSource();
        var serve = Task.Run(async () =>
        {
            using var c = await server.AcceptTcpClientAsync();
            await using var s = c.GetStream();
            await s.ReadExactlyAsync(new byte[5]);
            if (reply is null) { try { await Task.Delay(-1, done.Token); } catch (OperationCanceledException) { } return; }
            foreach (var part in reply.Chunk(10)) { await s.WriteAsync(part); await s.FlushAsync(); }
        });
        try { return await ScanClient.ScanAsync("127.0.0.1", ((IPEndPoint)server.LocalEndpoint).Port, TimeSpan.FromSeconds(seconds)); }
        finally { done.Cancel(); await serve; }
    }

    [Fact]
    public async Task Frame_split_into_small_parts_is_received() => Assert.Equal(6, (await ScanFrom(Sample.Frame())).Low.Length);

    [Fact]
    public async Task Disconnect_becomes_a_readable_error() =>
        Assert.Contains("끊겼습니다", (await Assert.ThrowsAsync<IOException>(() => ScanFrom(Sample.Frame()[..50]))).Message);

    [Fact]
    public async Task Silent_device_times_out() =>
        Assert.Contains("제시간에", (await Assert.ThrowsAsync<IOException>(() => ScanFrom(null, 0.3))).Message);
}

public class AnalyzerTests  // 실패하면 native/를 Release로 먼저 빌드했는지 확인하세요
{
    [Fact]
    public void Bone_is_located()
    {
        var a = BoneAnalyzer.Analyze(Sample.WithBone(0.05));
        Assert.True(a.BoneSuspected, $"score {a.PeakScore}");
        Assert.InRange(a.Row, 36, 44);
        Assert.InRange(a.Col, 56, 64);
    }

    [Fact]
    public void Tissue_only_is_not_reported() => Assert.False(BoneAnalyzer.Analyze(Sample.WithBone(0)).BoneSuspected);

    [Fact]
    public void Empty_scan_is_an_error()
    {
        var f = new ScanFrame("air", 64, 64, 0.28f, new short[4096], new short[4096]);
        Assert.Contains("조직", Assert.Throws<InvalidOperationException>(() => BoneAnalyzer.Analyze(f)).Message);
    }
}

public class StorageTests
{
    static readonly Analysis Result = new(15.5, 1, 2, 0.4, 14.51, []);

    [Fact]
    public void Saved_result_can_be_read_back()
    {
        var path = Path.Combine(Path.GetTempPath(), $"bone_{Guid.NewGuid():N}.db");
        try
        {
            var store = new ResultStore(path);
            store.Save("S-01'); DROP TABLE result;--", Result, DateTime.UtcNow);
            var row = Assert.Single(store.Recent());
            Assert.Equal("S-01'); DROP TABLE result;--", row.ScanName);
            Assert.Equal((15.5, 1, 2, 14.51, true), (row.PeakScore, row.Row, row.Col, row.Threshold, row.BoneSuspected));
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void Dicom_keeps_size_and_pixels()
    {
        var path = Path.Combine(Path.GetTempPath(), $"bone_{Guid.NewGuid():N}.dcm");
        try
        {
            var f = Sample.Parse(Sample.Frame());
            DicomExport.Save(path, f, Result, new DateTime(2027, 1, 2));
            var ds = DicomFile.Open(path, FileReadOption.ReadAll).Dataset;
            Assert.Equal((2, 3), (ds.GetSingleValue<int>(DicomTag.Rows), ds.GetSingleValue<int>(DicomTag.Columns)));
            var bytes = DicomPixelData.Create(ds).GetFrame(0).Data;
            Assert.Equal(f.Low, Enumerable.Range(0, 6).Select(i => BitConverter.ToInt16(bytes, i * 2)));
        }
        finally { File.Delete(path); }
    }
}
