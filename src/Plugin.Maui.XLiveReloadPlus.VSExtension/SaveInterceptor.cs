//using Microsoft.VisualStudio;
//using Microsoft.VisualStudio.Editor;
//using Microsoft.VisualStudio.OLE.Interop;
//using Microsoft.VisualStudio.Shell;
//using Microsoft.VisualStudio.Text.Editor;
//using Microsoft.VisualStudio.TextManager.Interop;
//using Microsoft.VisualStudio.Utilities;
//using System;
//using System.ComponentModel.Composition;
//using System.Net.WebSockets;
//using System.Text;
//using System.Threading;
//using System.Threading.Tasks;

//namespace Plugin.Maui.XLiveReloadPlus.VSExtension
//{
//    [Export(typeof(IWpfTextViewCreationListener))]
//    [ContentType("CSharp")]
//    [TextViewRole(PredefinedTextViewRoles.Editable)]
//    internal sealed class SaveInterceptor :   IOleCommandTarget, IWpfTextViewCreationListener
//    {
//        public const int OLECMDERR_E_NOTSUPPORTED = unchecked((int)0x80040100);

//        private IOleCommandTarget _next;
//        private IVsTextView _textView;
//        private static readonly Uri _runtimeUri = new("ws://localhost:5228");
//        private static ClientWebSocket? _socket; 


//        public void Detach()
//        {
//            _next = null;
//        }




//        public int QueryStatus(ref Guid pguidCmdGroup, uint cCmds, OLECMD[] prgCmds, IntPtr pCmdText)
//        {
//            Microsoft.VisualStudio.Shell.ThreadHelper.ThrowIfNotOnUIThread();

//            try
//            {
//                if (_next != null)
//                    return _next.QueryStatus(ref pguidCmdGroup, cCmds, prgCmds, pCmdText);
//            }
//            catch (Exception ex)
//            {
//                System.Diagnostics.Debug.WriteLine($"[SaveInterceptor] QueryStatus error: {ex}");
//            }



//            // fallback dacă lanțul s-a rupt (de exemplu, view-ul s-a închis)
//            return (int)OLECMDERR_E_NOTSUPPORTED;
//        }


//        public int Exec(ref Guid pguidCmdGroup, uint nCmdID, uint nCmdexecopt, IntPtr pvaIn, IntPtr pvaOut)
//        {
//            System.Diagnostics.Debug.WriteLine("[XLR.VS] EXEC");
//            //System.Diagnostics.Debug.WriteLine("[XLR.VS] EXEC-pguidCmdGroup" + pguidCmdGroup);
//            //System.Diagnostics.Debug.WriteLine("[XLR.VS] EXEC-nCmdID" + nCmdID);
//            Microsoft.VisualStudio.Shell.ThreadHelper.ThrowIfNotOnUIThread();


//            // interceptăm doar “Save”
//            if (pguidCmdGroup == VSConstants.GUID_VSStandardCommandSet97 &&
//                nCmdID == (uint)VSConstants.VSStd97CmdID.SaveProjectItem)
//            {
//                System.Diagnostics.Debug.WriteLine("[XLR.VS] ####EXEC-ENTERED########################################");
//                ThreadHelper.JoinableTaskFactory.RunAsync(async () =>
//                {
//                    await OnDocumentSavedAsync();
//                }).FileAndForget("XLRPlus.Save");
//            }

//            return _next.Exec(ref pguidCmdGroup, nCmdID, nCmdexecopt, pvaIn, pvaOut);
//        }

//        private async Task OnDocumentSavedAsync()
//        {
//            try
//            {
//                System.Diagnostics.Debug.WriteLine("[XLR.VS] OnDocumentSavedAsync");
//                if (_textView == null)
//                    return;

//                _textView.GetBuffer(out var lines);
//                lines.GetLastLineIndex(out int lastLine, out int lastCol);
//                lines.GetLineText(0, 0, lastLine, lastCol, out string text);
//                Guid guidDocumentMoniker = new Guid("0E1B7E86-7E3B-4A07-82A7-0D6B2A1E9A6A");
//                // Obține path-ul real
//                System.Diagnostics.Debug.WriteLine("[XLR.VS] OnDocumentSavedAsync BEFORE");
//                //if (_textView is IVsUserData userData &&
//                //    userData.GetData(ref guidDocumentMoniker, out object docPathObj) == 0 &&
//                //    docPathObj is string filePath)
//                if (_textView is IVsUserData userData)
//                {
//                    System.Diagnostics.Debug.WriteLine("[XLR.VS] OnDocumentSavedAsync BEFORE - ENTERED #########");
//                    // Extragem namespace + clasă simplu cu Regex
//                    string ns = System.Text.RegularExpressions.Regex.Match(text, @"namespace\s+([\w\.]+)").Groups[1].Value;
//                    string cls = System.Text.RegularExpressions.Regex.Match(text, @"class\s+(\w+)").Groups[1].Value;

//                    var payload = new
//                    {
//                        FilePath = "",
//                        Namespace = ns,
//                        ClassName = cls,
//                        Code = text
//                    };

//                    string json = System.Text.Json.JsonSerializer.Serialize(payload);


//                    System.Diagnostics.Debug.WriteLine("[XLR.VS] OnDocumentSavedAsync : " + json);
//                    await SendToRuntimeAsync(json);
//                }
//            }
//            catch (Exception ex)
//            {
//                System.Diagnostics.Debug.WriteLine("[XLR.VS] Save hook failed: " + ex.Message);
//            }
//        }


//        private static async Task SendToRuntimeAsync(string json)
//        {
//            try
//            {
//                if (_socket == null || _socket.State != WebSocketState.Open)
//                {
//                    _socket = new ClientWebSocket();
//                    await _socket.ConnectAsync(_runtimeUri, CancellationToken.None);
//                }

//                var bytes = Encoding.UTF8.GetBytes(json);
//                await _socket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, CancellationToken.None);

//                System.Diagnostics.Debug.WriteLine("[XLR.VS] Sent JSON payload: " + json.Length + " bytes");
//            }
//            catch (Exception ex)
//            {
//                System.Diagnostics.Debug.WriteLine("[XLR.VS] Send failed: " + ex.Message);
//            }
//        }

//        public void TextViewCreated(IWpfTextView textView)
//        {
//            var interceptor = new SaveInterceptor();
//            textView.Closed += (s, e) => interceptor.Detach();
//        }
//    }
//}



using Microsoft.VisualStudio;
using Microsoft.VisualStudio.OLE.Interop;
using Microsoft.VisualStudio.Shell;
using Microsoft.VisualStudio.Text;
using Microsoft.VisualStudio.Text.Editor;
using System;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Plugin.Maui.XLiveReloadPlus.VSExtension
{
    internal sealed class SaveInterceptor : IOleCommandTarget
    {
        public const int OLECMDERR_E_NOTSUPPORTED = unchecked((int)0x80040100);
        private IOleCommandTarget _next;
        private readonly IWpfTextView _wpfTextView;

        private static readonly Uri _runtimeUri = new("ws://localhost:5228");
        private static ClientWebSocket? _socket;

        public SaveInterceptor(IWpfTextView wpfTextView)
        {
            _wpfTextView = wpfTextView;
        }

        public void SetNext(IOleCommandTarget next) => _next = next;

        public int QueryStatus(ref Guid pguidCmdGroup, uint cCmds, OLECMD[] prgCmds, IntPtr pCmdText)
        {
            ThreadHelper.ThrowIfNotOnUIThread();

            return _next != null
                ? _next.QueryStatus(ref pguidCmdGroup, cCmds, prgCmds, pCmdText)
                : OLECMDERR_E_NOTSUPPORTED;
        }

        public int Exec(ref Guid pguidCmdGroup, uint nCmdID, uint nCmdexecopt,
                        IntPtr pvaIn, IntPtr pvaOut)
        {
            ThreadHelper.ThrowIfNotOnUIThread();

             
            // Interceptează comanda Save
            if (pguidCmdGroup == VSConstants.GUID_VSStandardCommandSet97 &&
                nCmdID == (uint)VSConstants.VSStd97CmdID.SaveProjectItem)
            {



                var code = _wpfTextView.TextSnapshot.GetText();
                var filePath = _wpfTextView.TextBuffer.Properties
                    .TryGetProperty(typeof(ITextDocument), out ITextDocument document)
                    ? document.FilePath
                    : "(unknown file)";

                System.Diagnostics.Debug.WriteLine($"[XLR.VS] Saved {filePath}");
                System.Diagnostics.Debug.WriteLine($"[XLR.VS] Code:\n{code}");

                // 🔥 aici poți trimite codul prin WebSocket la runtime
                // await _socket.SendAsync(...);


                var payload = new
                {
                    FilePath = filePath,
                    Namespace = "",
                    ClassName = "",
                    Code = code
                };

                string json = System.Text.Json.JsonSerializer.Serialize(payload);


                System.Diagnostics.Debug.WriteLine("[XLR.VS] OnDocumentSavedAsync : " + json);
                SendToRuntimeAsync(json);
            }

            return _next != null
                ? _next.Exec(ref pguidCmdGroup, nCmdID, nCmdexecopt, pvaIn, pvaOut)
                : OLECMDERR_E_NOTSUPPORTED;
        }




        private static async Task SendToRuntimeAsync(string json)
        {
            try
            {
                if (_socket == null || _socket.State != WebSocketState.Open)
                {
                    _socket = new ClientWebSocket();
                    await _socket.ConnectAsync(_runtimeUri, CancellationToken.None);
                }

                var bytes = Encoding.UTF8.GetBytes(json);
                await _socket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, CancellationToken.None);

                System.Diagnostics.Debug.WriteLine("[XLR.VS] Sent JSON payload: " + json.Length + " bytes");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("[XLR.VS] Send failed: " + ex.Message);
            }
        }

        public void Detach() => _next = null;
    }
}
