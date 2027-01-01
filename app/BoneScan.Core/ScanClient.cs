using System.Net.Sockets;

namespace BoneScan.Core;

/// 장비에 접속해 스캔 한 장을 받습니다. TCP는 데이터를 나눠 보내므로 정해진 길이를 다 받을 때까지 읽습니다.
public static class ScanClient
{
    public static async Task<ScanFrame> ScanAsync(string host, int port, TimeSpan timeout)
    {
        using var cts = new CancellationTokenSource(timeout);
        try
        {
            using var client = new TcpClient();
            await client.ConnectAsync(host, port, cts.Token);
            await using var stream = client.GetStream();
            await stream.WriteAsync("SCAN\n"u8.ToArray(), cts.Token);
            var head = new byte[ScanProtocol.HeaderSize];
            await stream.ReadExactlyAsync(head, cts.Token);
            var header = ScanProtocol.ParseHeader(head);
            var payload = new byte[header.PayloadBytes];
            await stream.ReadExactlyAsync(payload, cts.Token);
            return ScanProtocol.ParsePayload(header, payload);
        }
        catch (EndOfStreamException e) { throw new IOException("스캔 도중 연결이 끊겼습니다.", e); }
        catch (OperationCanceledException e) { throw new IOException("장비가 제시간에 응답하지 않습니다.", e); }
        catch (SocketException e) { throw new IOException("장비에 연결할 수 없습니다.", e); }
    }
}
