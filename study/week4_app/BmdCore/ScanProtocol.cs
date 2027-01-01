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
        // 1) 길이, magic("OSTL"u8), version(1) 확인. 다르면 InvalidDataException
        // 2) BinaryPrimitives.ReadUInt16LittleEndian(h[6..]) 처럼 값 읽기
        // 3) rows*cols가 1~MaxPixels이고 payload_bytes == rows*cols*8 인지 확인
        throw new NotImplementedException("4주차 실습 1");
    }

    public static ScanFrame ParsePayload(ScanHeader header, byte[] payload)
    {
        // 1) 길이 확인  2) Crc32(payload) 비교  3) MemoryMarshal.Cast<byte, float>로 바꿔 앞은 Low, 뒤는 High
        throw new NotImplementedException("4주차 실습 1");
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
