using System.Buffers.Binary;
using System.Runtime.InteropServices;

namespace BmdCore;

public sealed record ScanFrame(int Rows, int Cols, float I0Low, float I0High, float[] Low, float[] High);

public sealed record ScanHeader(int Rows, int Cols, float I0Low, float I0High, int PayloadBytes, uint Crc32);

/// 장비가 보낸 바이트를 검사하고 해석합니다. 형식은 simulator/scan_simulator.py 맨 위에 있습니다.
public static class ScanProtocol
{
    public const int HeaderSize = 28;
    public const int MaxPixels = 4_000_000;

    public static ScanHeader ParseHeader(ReadOnlySpan<byte> h)
    {
        if (h.Length != HeaderSize) throw new InvalidDataException("머리말 길이가 다릅니다.");
        if (!h[..4].SequenceEqual("OSTL"u8)) throw new InvalidDataException("장비 신호가 아닙니다.");
        int version = BinaryPrimitives.ReadUInt16LittleEndian(h[4..]);
        if (version != 1) throw new InvalidDataException($"지원하지 않는 버전입니다: {version}");
        int rows = BinaryPrimitives.ReadUInt16LittleEndian(h[6..]);
        int cols = BinaryPrimitives.ReadUInt16LittleEndian(h[8..]);
        float i0Low = BinaryPrimitives.ReadSingleLittleEndian(h[12..]);
        float i0High = BinaryPrimitives.ReadSingleLittleEndian(h[16..]);
        uint bytes = BinaryPrimitives.ReadUInt32LittleEndian(h[20..]);
        uint crc = BinaryPrimitives.ReadUInt32LittleEndian(h[24..]);
        long pixels = (long)rows * cols;
        if (pixels == 0 || pixels > MaxPixels || bytes != pixels * 8)
            throw new InvalidDataException("영상 크기와 데이터 길이가 맞지 않습니다.");
        return new ScanHeader(rows, cols, i0Low, i0High, (int)bytes, crc);
    }

    public static ScanFrame ParsePayload(ScanHeader header, byte[] payload)
    {
        if (payload.Length != header.PayloadBytes) throw new InvalidDataException("데이터가 중간에 끊겼습니다.");
        if (Crc32(payload) != header.Crc32) throw new InvalidDataException("데이터가 손상됐습니다(CRC 불일치).");
        var all = MemoryMarshal.Cast<byte, float>(payload);
        int n = header.Rows * header.Cols;
        return new ScanFrame(header.Rows, header.Cols, header.I0Low, header.I0High, all[..n].ToArray(), all[n..].ToArray());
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
