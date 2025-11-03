using System;
using System.Net.WebSockets;
using System.Threading;
using System.Threading.Tasks;

public class SolanaWebSocketClient
{
    private ClientWebSocket _webSocket;
    private Uri _uri;

    public SolanaWebSocketClient(string uri)
    {
        _uri = new Uri(uri);
        _webSocket = new ClientWebSocket();
    }

    public async Task ConnectAsync(CancellationToken cancellationToken)
    {
        await _webSocket.ConnectAsync(_uri, cancellationToken);
    }

    public async Task SendAsync(string message, CancellationToken cancellationToken)
    {
        var bytes = System.Text.Encoding.UTF8.GetBytes(message);
        var buffer = new ArraySegment<byte>(bytes);
        await _webSocket.SendAsync(buffer, WebSocketMessageType.Text, true, cancellationToken);
    }

    public async Task<string> ReceiveAsync(CancellationToken cancellationToken)
    {
        var buffer = new ArraySegment<byte>(new byte[1024]);
        var result = await _webSocket.ReceiveAsync(buffer, cancellationToken);
        return System.Text.Encoding.UTF8.GetString(buffer.Array, 0, result.Count);
    }

    public async Task DisconnectAsync(CancellationToken cancellationToken)
    {
        await _webSocket.CloseAsync(WebSocketCloseStatus.NormalClosure, "Closing", cancellationToken);
    }
}