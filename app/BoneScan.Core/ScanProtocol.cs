using System.Buffers.Binary;
using System.Runtime.InteropServices;
using System.Text;

namespace BoneScan.Core;

/// 로그 감쇠 영상 한 쌍. 실제 값 = 정수 * ScanProtocol.Scale
public sealed record ScanFrame(string Name, int Rows, int Cols, float PixelMm, short[] Low, short[] High);

public sealed record ScanHeader(string Name, int Rows, int Cols, float PixelMm, int PayloadBytes, uint Crc32);

/// 장비가 보낸 바이트를 검사하고 해석합니다. 형식은 app/simulator.py 맨 위에 있습니다.
public static class ScanProtocol
{
    public const int HeaderSize = 40;
    public const int MaxSide = 4096;
    public const double Scale = 1e-4;

    public static ScanHeader ParseHeader(ReadOnlySpan<byte> h)
    {
        if (h.Length != HeaderSize) throw new InvalidDataException("머리말 길이가 다릅니다.");
        if (!h[..4].SequenceEqual("DXR1"u8)) throw new InvalidDataException("지원하지 않는 장비 신호입니다.");
        int rows = BinaryPrimitives.ReadUInt16LittleEndian(h[4..]);
        int cols = BinaryPrimitives.ReadUInt16LittleEndian(h[6..]);
        float pixel = BinaryPrimitives.ReadSingleLittleEndian(h[8..]);
        string name = Encoding.ASCII.GetString(h[12..28]).TrimEnd('\0');
        uint bytes = BinaryPrimitives.ReadUInt32LittleEndian(h[28..]);
        uint crc = BinaryPrimitives.ReadUInt32LittleEndian(h[32..]);
        if (rows is 0 or > MaxSide || cols is 0 or > MaxSide || bytes != (long)rows * cols * 4)
            throw new InvalidDataException("영상 크기와 데이터 길이가 맞지 않습니다.");
        if (!(pixel > 0 && pixel < 10)) throw new InvalidDataException("픽셀 크기가 올바르지 않습니다.");
        return new ScanHeader(name, rows, cols, pixel, (int)bytes, crc);
    }

    public static ScanFrame ParsePayload(ScanHeader header, byte[] payload)
    {
        if (payload.Length != header.PayloadBytes) throw new InvalidDataException("데이터가 중간에 끊겼습니다.");
        if (Crc32(payload) != header.Crc32) throw new InvalidDataException("데이터가 손상됐습니다(CRC 불일치).");
        var all = MemoryMarshal.Cast<byte, short>(payload);
        int n = header.Rows * header.Cols;
        return new ScanFrame(header.Name, header.Rows, header.Cols, header.PixelMm, all[..n].ToArray(), all[n..].ToArray());
    }

    public static uint Crc32(ReadOnlySpan<byte> data)
    {
        uint crc = 0xFFFFFFFF;
        foreach (byte b in data)
        {
            crc ^= b;
            for (int k = 0; k < 8; k++) crc = (crc & 1) != 0 ? (crc >> 1) ^ 0xEDB88320 : crc >> 1;
        }
        return ~crc;
    }
}
