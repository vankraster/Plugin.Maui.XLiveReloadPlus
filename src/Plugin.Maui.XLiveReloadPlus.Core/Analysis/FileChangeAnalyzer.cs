namespace Plugin.Maui.XLiveReloadPlus.Core.Analysis;

using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System.IO;
using System.Linq;

/// <summary>
/// Analizează două fișiere C# și determină ce metode / proprietăți s-au modificat.
/// </summary>
public class FileChangeAnalyzer
{
    public ReloadDiff CompareFiles(string oldPath, string newPath)
    {
        if (!File.Exists(oldPath) || !File.Exists(newPath))
            return new ReloadDiff { HasStructuralChanges = true };

        var oldCode = File.ReadAllText(oldPath);
        var newCode = File.ReadAllText(newPath);

        var oldTree = CSharpSyntaxTree.ParseText(oldCode);
        var newTree = CSharpSyntaxTree.ParseText(newCode);

        var oldRoot = oldTree.GetRoot();
        var newRoot = newTree.GetRoot();

        var oldMethods = oldRoot.DescendantNodes().OfType<MethodDeclarationSyntax>().ToList();
        var newMethods = newRoot.DescendantNodes().OfType<MethodDeclarationSyntax>().ToList();

        var changedMethods = newMethods
            .Where(newM =>
            {
                var oldM = oldMethods.FirstOrDefault(o => o.Identifier.Text == newM.Identifier.Text);
                return oldM != null && !oldM.Body?.ToFullString().Equals(newM.Body?.ToFullString()) == true;
            })
            .Select(m => m.Identifier.Text)
            .ToArray();

        // detectăm și proprietăți noi / eliminate
        var oldProps = oldRoot.DescendantNodes().OfType<PropertyDeclarationSyntax>().Select(p => p.Identifier.Text).ToHashSet();
        var newProps = newRoot.DescendantNodes().OfType<PropertyDeclarationSyntax>().Select(p => p.Identifier.Text).ToHashSet();

        var addedProps = newProps.Except(oldProps).ToArray();
        var removedProps = oldProps.Except(newProps).ToArray();

        return new ReloadDiff
        {
            HasStructuralChanges = addedProps.Length > 0 || removedProps.Length > 0,
            ChangedMethods = changedMethods,
            ChangedProperties = addedProps.Concat(removedProps).ToArray(),
            NewMembers = addedProps,
            RemovedMembers = removedProps
        };
    }
}
