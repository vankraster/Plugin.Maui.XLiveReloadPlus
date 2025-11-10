using System;

namespace Plugin.Maui.XLiveReloadPlus.Runtime.Logging
{
    public static class RuntimeLogger
    {
        public static void Info(string message) => Write("INFO", message);
        public static void Warn(string message) => Write("WARN", message);
        public static void Error(string message) => Write("ERR", message);

        private static void Write(string tag, string message)
        {
            Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] [{tag}] {message}");
        }
    }
}
