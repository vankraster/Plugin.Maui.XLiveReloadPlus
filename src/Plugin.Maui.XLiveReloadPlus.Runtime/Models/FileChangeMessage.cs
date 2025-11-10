namespace Plugin.Maui.XLiveReloadPlus.Runtime.Models
{
    public class FileChangeMessage
    {
        public string FilePath { get; set; } = string.Empty;
        public string Namespace { get; set; } = string.Empty;
        public string ClassName { get; set; } = string.Empty;
        public string Code { get; set; } = string.Empty;
    }
}
