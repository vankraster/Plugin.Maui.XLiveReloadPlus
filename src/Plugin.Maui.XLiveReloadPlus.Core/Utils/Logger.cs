namespace Plugin.Maui.XLiveReloadPlus.Core.Utils;

using System;
using System.Diagnostics;

public static class Logger
{
    public static Action<string>? Output { get; set; } = msg => Debug.WriteLine(msg);

    public static void Info(string msg) => Output?.Invoke($"[XLR.Core] {msg}");
    public static void Warn(string msg) => Output?.Invoke($"[XLR.Core][WARN] {msg}");
    public static void Error(string msg) => Output?.Invoke($"[XLR.Core][ERR] {msg}");
}
