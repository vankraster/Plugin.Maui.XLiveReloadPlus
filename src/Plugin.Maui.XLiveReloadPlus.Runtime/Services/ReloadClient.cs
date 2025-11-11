using Plugin.Maui.XLiveReloadPlus.Core.Compilation;
using Plugin.Maui.XLiveReloadPlus.Runtime.Injection;
using Plugin.Maui.XLiveReloadPlus.Runtime.Logging;
using Plugin.Maui.XLiveReloadPlus.Runtime.Models;

// Runtime – Client WebSocket (pornește în UseXLiveReloadPlus)
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;

namespace Plugin.Maui.XLiveReloadPlus.Runtime.Services
{ 
    public class ReloadClient
    {
        private readonly Uri _uri;
        private ClientWebSocket? _ws;

        public ReloadClient(string uri) => _uri = new Uri(uri);

        public async Task StartAsync(CancellationToken token = default)
        {
            _ws = new ClientWebSocket();
            await _ws.ConnectAsync(_uri, token);

            var buffer = new byte[64 * 1024];
            while (!token.IsCancellationRequested && _ws.State == WebSocketState.Open)
            {
                var result = await _ws.ReceiveAsync(new ArraySegment<byte>(buffer), token);
                if (result.MessageType == WebSocketMessageType.Close) break;

                var json = Encoding.UTF8.GetString(buffer, 0, result.Count);
                var msg = JsonSerializer.Deserialize<FileChangeMessage>(json);
                if (msg == null) continue;

                var compile = _compiler.CompileSource(msg.Code, msg.FilePath);
                if (compile.Assembly != null)
                    HotReloadInjector.ApplyAssembly(compile.Assembly);
                else
                    foreach (var d in compile.Diagnostics)
                        RuntimeLogger.Error(d.ToString());
            }
        }

        private readonly IncrementalCompiler _compiler = new();
    }

}
