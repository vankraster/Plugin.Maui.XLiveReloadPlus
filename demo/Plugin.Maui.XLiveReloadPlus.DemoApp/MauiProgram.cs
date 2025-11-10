using CommunityToolkit.Maui;
using Microsoft.Extensions.Logging;
using Plugin.Maui.XLiveReloadPlus.DemoApp.ViewModels;
using Plugin.Maui.XLiveReloadPlus.Runtime.Extensions;

namespace Plugin.Maui.XLiveReloadPlus.DemoApp
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
                .UseMauiCommunityToolkit()
                .RegisterViewModels()
                .UseXLiveReloadPlus()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                });

#if DEBUG
            builder.Logging.AddDebug();
#endif

            return builder.Build();
        }



        public static MauiAppBuilder RegisterViewModels(this MauiAppBuilder mauiAppBuilder)
        {
            mauiAppBuilder.Services.AddTransient<MainPageViewModel>();

            return mauiAppBuilder;
        }
    }
}
