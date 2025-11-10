using Plugin.Maui.XLiveReloadPlus.Core.Compilation;
using Plugin.Maui.XLiveReloadPlus.Runtime.Injection;
using Plugin.Maui.XLiveReloadPlus.Runtime.Logging;
using Plugin.Maui.XLiveReloadPlus.Runtime.Models;
using System.Net;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;

namespace Plugin.Maui.XLiveReloadPlus.Runtime.Services
{
    public class ReloadServer
    {
        private readonly HttpListener _listener;
        private readonly IncrementalCompiler _compiler;

        public ReloadServer(IncrementalCompiler compiler)
        {
            _compiler = compiler;
            _listener = new HttpListener();
            _listener.Prefixes.Add("http://localhost:5228/");
        }

        public async Task StartAsync(CancellationToken token)
        {
            _listener.Start();
            RuntimeLogger.Info("[Runtime] Listening on ws://localhost:5228/");

            while (!token.IsCancellationRequested)
            {
                var ctx = await _listener.GetContextAsync();
                if (!ctx.Request.IsWebSocketRequest)
                {
                    ctx.Response.StatusCode = 400;
                    ctx.Response.Close();
                    continue;
                }

                var wsContext = await ctx.AcceptWebSocketAsync(null);
                _ = HandleClientAsync(wsContext.WebSocket, token);
            }
        }

        private async Task HandleClientAsync(WebSocket socket, CancellationToken token)
        {
            var buffer = new byte[32768];

            while (socket.State == WebSocketState.Open && !token.IsCancellationRequested)
            {
                var result = await socket.ReceiveAsync(new ArraySegment<byte>(buffer), token);
                if (result.MessageType == WebSocketMessageType.Close)
                {
                    await socket.CloseAsync(WebSocketCloseStatus.NormalClosure, "Closing", token);
                    break;
                }

                var json = Encoding.UTF8.GetString(buffer, 0, result.Count);
                OnMessageReceived(json);
            }
        }

        private void OnMessageReceived(string json)
        {
            try
            {
                var msg = JsonSerializer.Deserialize<FileChangeMessage>(json);
                if (msg == null)
                    return;

                RuntimeLogger.Info($"[Runtime] Received update for: {msg.ClassName}");

                var result = _compiler.CompileSource(msg.Code);
                if (result.Assembly != null)
                {
                    RuntimeLogger.Info($"[Runtime] Compiled OK: {msg.ClassName}");
                    HotReloadInjector.ApplyAssembly(result.Assembly);
                }
                else
                {
                    foreach (var d in result.Diagnostics)
                        RuntimeLogger.Error(d.ToString());
                }
            }
            catch (Exception ex)
            {
                RuntimeLogger.Error("[Runtime] Error: " + ex.Message);
            }
        }
    }
}
