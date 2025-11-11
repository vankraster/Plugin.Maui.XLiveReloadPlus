using Microsoft.VisualStudio;
using Microsoft.VisualStudio.Shell;
using System;
using System.Runtime.InteropServices;
using System.Threading;
using Task = System.Threading.Tasks.Task;

namespace Plugin.Maui.XLiveReloadPlus.VSExtension
{
    [PackageRegistration(UseManagedResourcesOnly = true, AllowsBackgroundLoading = true)]
    [InstalledProductRegistration("XLiveReloadPlus", "Hot reload for MAUI ViewModels", "1.0")]
    [ProvideAutoLoad(VSConstants.UICONTEXT.NoSolution_string, PackageAutoLoadFlags.BackgroundLoad)]
    [Guid("B8BDE18F-DA47-4F46-BE63-2B2D795B03AC")]
    public sealed class XLRPackage : AsyncPackage
    {
        protected override async Task InitializeAsync(CancellationToken cancellationToken, IProgress<ServiceProgressData> progress)
        {
            await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);

            System.Diagnostics.Debug.WriteLine("[XLR.VS] Package loaded");
            //try
            //{
            //    System.Diagnostics.Debug.WriteLine("[XLR.VS] WebSocket server before starting on port 5260");
            //    XlrVsServer.Start(5260);
            //    System.Diagnostics.Debug.WriteLine("[XLR.VS] WebSocket server started on port 5260");
            //}
            //catch (Exception ex)
            //{
            //    System.Diagnostics.Debug.WriteLine("[XLR.VS] Failed to start server: " + ex.Message);
            //}
        }
    }
}
