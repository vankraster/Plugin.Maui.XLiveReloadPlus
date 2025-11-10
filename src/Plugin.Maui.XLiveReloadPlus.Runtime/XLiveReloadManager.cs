using Plugin.Maui.XLiveReloadPlus.Core;
using Plugin.Maui.XLiveReloadPlus.Core.Compilation;
using Plugin.Maui.XLiveReloadPlus.Runtime.Logging;
using Plugin.Maui.XLiveReloadPlus.Runtime.Services;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace Plugin.Maui.XLiveReloadPlus.Runtime
{
    public static class XLiveReloadManager
    {
        private static ReloadServer? _server;

        public static void Initialize()
        {
            try
            {
                var compiler = new IncrementalCompiler();
                _server = new ReloadServer(compiler);

                _ = Task.Run(() => _server.StartAsync(CancellationToken.None));

                RuntimeLogger.Info("[Runtime] XLiveReload Manager initialized.");
            }
            catch (Exception ex)
            {
                RuntimeLogger.Error("[Runtime] Failed to initialize: " + ex.Message);
            }
        }
    }
}
