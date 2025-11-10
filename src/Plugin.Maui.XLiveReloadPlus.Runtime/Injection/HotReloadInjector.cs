using System;
using System.Linq;
using System.Reflection;
using Plugin.Maui.XLiveReloadPlus.Runtime.Logging;

namespace Plugin.Maui.XLiveReloadPlus.Runtime.Injection
{
    public static class HotReloadInjector
    {
        public static void ApplyAssembly(Assembly asm)
        {
            try
            {
                var types = asm.GetTypes();
                foreach (var type in types)
                {
                    RuntimeLogger.Info($"[Injector] Loaded type: {type.FullName}");

                    // Caută ViewModel-uri cunoscute și aplică replace-ul
                    var existingType = AppDomain.CurrentDomain
                        .GetAssemblies()
                        .SelectMany(a => a.GetTypes())
                        .FirstOrDefault(t => t.FullName == type.FullName);

                    if (existingType != null)
                    {
                        RuntimeLogger.Info($"[Injector] Found match for {type.FullName}");
                        ReplaceType(existingType, type);
                    }
                }
            }
            catch (Exception ex)
            {
                RuntimeLogger.Error("[Injector] Error: " + ex.Message);
            }
        }

        private static void ReplaceType(Type oldType, Type newType)
        {
            // momentan doar logăm – viitor: IL merge sau delegate injection
            RuntimeLogger.Info($"[Injector] Replace simulated for {oldType.Name}");
        }
    }
}
