using Plugin.Maui.XLiveReloadPlus.Runtime;

namespace Plugin.Maui.XLiveReloadPlus.DemoApp
{
    public partial class App : Application
    {
        public App()
        {
            InitializeComponent(); 
        }

        protected override Window CreateWindow(IActivationState? activationState)
        {
            return new Window(new AppShell());
        }
    }
}