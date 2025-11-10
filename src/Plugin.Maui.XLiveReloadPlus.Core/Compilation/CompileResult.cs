namespace Plugin.Maui.XLiveReloadPlus.Core.Compilation;

using Microsoft.CodeAnalysis;
using System.Reflection;
using System.Collections.Generic;

/// <summary>
/// Rezultatul unei compilări incrementale.
/// </summary>
public sealed class CompileResult
{
    public Assembly? Assembly { get; init; }
    public IReadOnlyList<Diagnostic> Diagnostics { get; init; } = System.Array.Empty<Diagnostic>();

    /// <summary>
    /// Map: nume complet tip → metode modificate detectate.
    /// </summary>
    public IReadOnlyDictionary<string, string[]> ChangedMethodsByType { get; init; } =
        new Dictionary<string, string[]>();
}
