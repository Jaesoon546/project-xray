using System.Buffers.Binary;
using System.Net;
using System.Net.Sockets;
using BmdCore;
using Xunit;

public class ProtocolTests
{
    internal static byte[] Frame(int rows = 2, int cols = 3, Func<int, float>? value = null)
    {
        int n = rows * cols;
        var payload = new byte[n * 8];
        for (int i = 0; i < 2 * n; i++) BinaryPrimitives.WriteSingleLittleEndian(payload.AsSpan(i * 4), value?.Invoke(i) ?? i + 1);
        var f = new byte[28 + payload.Length];
        "OSTL"u8.CopyTo(f);
        BinaryPrimitives.WriteUInt16LittleEndian(f.AsSpan(4), 1);
        BinaryPrimitives.WriteUInt16LittleEndian(f.AsSpan(6), (ushort)rows);
        BinaryPrimitives.WriteUInt16LittleEndian(f.AsSpan(8), (ushort)cols);
        BinaryPrimitives.WriteSingleLittleEndian(f.AsSpan(12), 1000);
        BinaryPrimitives.WriteSingleLittleEndian(f.AsSpan(16), 2000);
        BinaryPrimitives.WriteUInt32LittleEndian(f.AsSpan(20), (uint)payload.Length);
        BinaryPrimitives.WriteUInt32LittleEndian(f.AsSpan(24), ScanProtocol.Crc32(payload));
        payload.CopyTo(f, 28);
        return f;
    }

    static ScanFrame Parse(byte[] f) => ScanProtocol.ParsePayload(ScanProtocol.ParseHeader(f.AsSpan(0, 28)), f[28..]);

    [Fact]
    public void Crc_matches_known_value() => Assert.Equal(0xCBF43926u, ScanProtocol.Crc32("123456789"u8));

    [Fact]
    public void Good_frame_is_parsed()
    {
        var s = Parse(Frame());
        Assert.Equal((2, 3), (s.Rows, s.Cols));
        Assert.Equal((1000f, 2000f), (s.I0Low, s.I0High));
        Assert.Equal([1f, 2, 3, 4, 5, 6], s.Low);
        Assert.Equal([7f, 8, 9, 10, 11, 12], s.High);
    }

    [Theory]
    [InlineData(0)]   // magic
    [InlineData(4)]   // version
    [InlineData(6)]   // rows
    [InlineData(20)]  // payload length
    [InlineData(40)]  // 데이터 손상
    public void Changed_byte_is_rejected(int index)
    {
        var f = Frame();
        f[index] ^= 0x7F;
        Assert.Throws<InvalidDataException>(() => Parse(f));
    }

    [Fact]
    public void Short_payload_is_rejected()
    {
        var f = Frame();
        var h = ScanProtocol.ParseHeader(f.AsSpan(0, 28));
        Assert.Throws<InvalidDataException>(() => ScanProtocol.ParsePayload(h, f[28..^4]));
    }
}

public class ClientTests
{
    static async Task<ScanFrame> ScanFrom(byte[] reply)
    {
        using var server = new TcpListener(IPAddress.Loopback, 0);
        server.Start();
        var serve = Task.Run(async () =>
        {
            using var c = await server.AcceptTcpClientAsync();
            await using var s = c.GetStream();
            await s.ReadExactlyAsync(new byte[5]);
            foreach (var part in reply.Chunk(10)) { await s.WriteAsync(part); await s.FlushAsync(); }
        });
        try { return await ScanClient.ScanAsync("127.0.0.1", ((IPEndPoint)server.LocalEndpoint).Port, TimeSpan.FromSeconds(5)); }
        finally { await serve; }
    }

    [Fact]
    public async Task Frame_split_into_small_parts_is_received() => Assert.Equal(6, (await ScanFrom(ProtocolTests.Frame())).Low.Length);

    [Fact]
    public async Task Disconnect_becomes_a_readable_error()
    {
        var e = await Assert.ThrowsAsync<IOException>(() => ScanFrom(ProtocolTests.Frame()[..50]));
        Assert.Contains("끊겼습니다", e.Message);
    }
}

public class StoreTests
{
    [Fact]
    public void Saved_result_can_be_read_back()
    {
        var path = Path.Combine(Path.GetTempPath(), $"bmd_{Guid.NewGuid():N}.db");
        try
        {
            var store = new ResultStore(path);
            store.Save("S-01'); DROP TABLE result;--", new BmdResult([], 0, 0, 1.01, 6.4, 6.46), DateTime.UtcNow);
            var row = Assert.Single(store.Recent());
            Assert.Equal("S-01'); DROP TABLE result;--", row.SubjectId);
            Assert.Equal(1.01, row.MeanBmd);
        }
        finally { File.Delete(path); }
    }
}

public class NativeTests
{
    [Fact]  // 실패하면 week3_cpp를 Release로 먼저 빌드했는지 확인하세요
    public void Native_dll_computes_uniform_bone()
    {
        // 연부조직 18, 뼈 1.0 g/cm2 일 때의 광자 수
        double low = 2e5 * Math.Exp(-(0.261830 * 18 + 0.987600)), high = 2e5 * Math.Exp(-(0.190596 * 18 + 0.313118));
        var img = Enumerable.Repeat((float)low, 100).ToArray();
        var img2 = Enumerable.Repeat((float)high, 100).ToArray();
        var r = BmdCalculator.Compute(new ScanFrame(10, 10, 2e5f, 2e5f, img, img2));
        Assert.Equal(1.0, r.MeanBmd, 4);
        Assert.Equal(1.0, r.AreaCm2, 6);
    }
}
