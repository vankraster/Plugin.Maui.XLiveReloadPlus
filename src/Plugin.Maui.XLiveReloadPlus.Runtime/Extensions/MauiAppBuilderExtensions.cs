namespace Plugin.Maui.XLiveReloadPlus.Runtime.Extensions
{
    public static class MauiAppBuilderExtensions
    {
        public static MauiAppBuilder UseXLiveReloadPlus(this MauiAppBuilder builder)
        {
            XLiveReloadManager.Initialize();
            return builder;
        }
    }
}
