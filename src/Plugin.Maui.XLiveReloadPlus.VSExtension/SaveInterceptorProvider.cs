using Microsoft.VisualStudio.Editor;
using Microsoft.VisualStudio.Shell;
using Microsoft.VisualStudio.Text.Editor;
using Microsoft.VisualStudio.TextManager.Interop;
using Microsoft.VisualStudio.Utilities;
using System.ComponentModel.Composition;

namespace Plugin.Maui.XLiveReloadPlus.VSExtension
{
    [Export(typeof(IVsTextViewCreationListener))]
    [ContentType("CSharp")]
    [TextViewRole(PredefinedTextViewRoles.Editable)]
    internal sealed class SaveInterceptorProvider : IVsTextViewCreationListener
    {
        [Import]
        internal IVsEditorAdaptersFactoryService EditorAdapterFactory = null;

        public void VsTextViewCreated(IVsTextView textViewAdapter)
        {
            ThreadHelper.ThrowIfNotOnUIThread();

            // Obține view-ul WPF asociat pentru a citi textul ulterior
            var wpfTextView = EditorAdapterFactory.GetWpfTextView(textViewAdapter);
            if (wpfTextView == null)
                return;

            System.Diagnostics.Debug.WriteLine("[XLR.VS] SaveInterceptor attached.");

            var interceptor = new SaveInterceptor(wpfTextView);
            textViewAdapter.AddCommandFilter(interceptor, out var next);
            interceptor.SetNext(next);
        }
    }
}
