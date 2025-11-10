namespace Plugin.Maui.XLiveReloadPlus.Core.Analysis;

/// <summary>
/// Reprezintă diferențele dintre două versiuni de fișier.
/// </summary>
public class ReloadDiff
{
    public bool HasStructuralChanges { get; set; }
    public string[] ChangedMethods { get; set; } = System.Array.Empty<string>();
    public string[] ChangedProperties { get; set; } = System.Array.Empty<string>();
    public string[] NewMembers { get; set; } = System.Array.Empty<string>();
    public string[] RemovedMembers { get; set; } = System.Array.Empty<string>();

    public override string ToString() =>
        $"Structural={HasStructuralChanges}, ChangedMethods={ChangedMethods.Length}, Props={ChangedProperties.Length}";
}
