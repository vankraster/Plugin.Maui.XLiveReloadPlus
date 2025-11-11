using Plugin.Maui.XLiveReloadPlus.Runtime.Logging;
using Plugin.Maui.XLiveReloadPlus.Runtime.Services;

namespace Plugin.Maui.XLiveReloadPlus.Runtime
{
    public static class XLiveReloadManager
    {
        private static ReloadClient? _client;

        public static void Initialize()
        {
            try
            {
                //var compiler = new IncrementalCompiler();
                _client = new ReloadClient("ws://localhost:5260/");

                _ = Task.Run(async () =>
                {
                    await Task.Delay(4000); // așteaptă 2 secunde
                    await _client.StartAsync(CancellationToken.None);
                });

                RuntimeLogger.Info("[Runtime] XLiveReload Manager initialized.");
            }
            catch (Exception ex)
            {
                RuntimeLogger.Error("[Runtime] Failed to initialize: " + ex.Message);
            }
        }
    }
}
