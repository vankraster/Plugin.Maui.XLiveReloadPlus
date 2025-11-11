// VSIX – Server WebSocket simplu (într-o clasă statică, pornit la load)
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

public static class XlrVsServer
{
    private static readonly HttpListener _listener = new();
    private static readonly List<WebSocket> _clients = new();
    private static bool first = true;
    public static void Start(int port = 5260)
    {
        if (!first)
            return;

        first = false;
        _listener.Prefixes.Add($"http://localhost:{port}/");
        //_listener.Prefixes.Add($"http://+:{port}/");
        _listener.Start();
        _ = AcceptLoop();
    }

    private static async Task AcceptLoop()
    {
        while (true)
        {
            try
            {
                var ctx = await _listener.GetContextAsync();
                if (!ctx.Request.IsWebSocketRequest)
                {
                    ctx.Response.StatusCode = 400; ctx.Response.Close(); continue;
                }

                var wsCtx = await ctx.AcceptWebSocketAsync(null);
                var socket = wsCtx.WebSocket;
                lock (_clients) _clients.Add(socket);
                _ = Task.Run(() => ReceiveLoop(socket));
            }
            catch (Exception e)
            {
                _ = e;
            }

        }
    }

    private static async Task ReceiveLoop(WebSocket socket)
    {
        var buf = new byte[1024];
        try
        {
            while (socket.State == WebSocketState.Open)
            {
                var r = await socket.ReceiveAsync(new ArraySegment<byte>(buf), CancellationToken.None);
                if (r.MessageType == WebSocketMessageType.Close) break;
                // (opțional) procesează mesaje din app → VSIX
            }
        }
        finally
        {
            lock (_clients) _clients.Remove(socket);
            try { await socket.CloseAsync(WebSocketCloseStatus.NormalClosure, "bye", CancellationToken.None); } catch { }
        }
    }

    // apelezi asta din SaveInterceptor.OnDocumentSavedAsync(json)
    public static async Task BroadcastAsync(string json)
    {
        var bytes = Encoding.UTF8.GetBytes(json);
        List<WebSocket> copy;
        lock (_clients) copy = _clients.ToList();

        foreach (var c in copy)
        {
            if (c.State != WebSocketState.Open) continue;
            try
            {
                await c.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, CancellationToken.None);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("[XLR.VS] BroadcastAsync Error : " + ex.Message);

                /* dacă pică, îl scoatem la următoarea iterație */
            }
        }
    }
}
