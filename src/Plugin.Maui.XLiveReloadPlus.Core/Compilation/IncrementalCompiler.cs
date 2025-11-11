using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Plugin.Maui.XLiveReloadPlus.Core.Analysis;
using Plugin.Maui.XLiveReloadPlus.Runtime.Compilation;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Threading.Channels;

namespace Plugin.Maui.XLiveReloadPlus.Core.Compilation;

public class IncrementalCompiler
{
    private readonly FileChangeAnalyzer _analyzer = new();

    public CompileResult CompileFile(
        string filePath,
        string? previousSnapshotPath = null,
        IEnumerable<MetadataReference>? extraReferences = null)
    {
        if (!File.Exists(filePath))
            throw new FileNotFoundException(filePath);

        // --- Citește fișierul sursă
        var code = File.ReadAllText(filePath);
        var syntax = CSharpSyntaxTree.ParseText(code, path: filePath);

        // --- Creează lista inițială de referințe (assemblies deja încărcate)
        var references = AppDomain.CurrentDomain.GetAssemblies()
            .Where(a => !a.IsDynamic && !string.IsNullOrWhiteSpace(a.Location))
            .DistinctBy(a => a.Location)
            .Select(a => MetadataReference.CreateFromFile(a.Location))
            .Cast<PortableExecutableReference>()
            .ToList();

        // --- Adaugă referințele suplimentare (dacă există)
        if (extraReferences != null)
        {
            foreach (var r in extraReferences)
            {
                if (r is PortableExecutableReference peRef)
                    references.Add(peRef);
            }
        }

        // --- Detectează automat librăriile folosite de fișier (inclusiv CommunityToolkit)
        var dynamicRefs = ResolveDynamicReferences(code);
        foreach (var r in dynamicRefs)
        {
            if (!references.Any(x => x.FilePath == r.FilePath))
                references.Add(r);
        }

        // --- Creează compilarea de bază
        var compilation = CSharpCompilation.Create(
            assemblyName: $"{Path.GetFileNameWithoutExtension(filePath)}_XLR_{Guid.NewGuid():N}",
            syntaxTrees: new[] { syntax },
            references: references,
            options: new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary)
                .WithOptimizationLevel(OptimizationLevel.Debug)
                .WithAllowUnsafe(true)
        );

        // --- Rulează generatorii (ex: CommunityToolkit.Mvvm.SourceGenerators)
        try
        {
            var toolkitGenPath = FindToolkitGeneratorPath();
            if (toolkitGenPath != null && File.Exists(toolkitGenPath))
            {
                Console.WriteLine("[XLR.Core] Running CommunityToolkit.MVVM source generators...");

                var genAsm = Assembly.LoadFrom(toolkitGenPath);
                var genTypes = genAsm
                    .GetTypes()
                    .Where(t => typeof(ISourceGenerator).IsAssignableFrom(t) && !t.IsAbstract)
                    .ToArray();

                if (genTypes.Length > 0)
                {
                    var generators = genTypes.Select(t => (ISourceGenerator)Activator.CreateInstance(t)!).ToArray();
                    var driver = CSharpGeneratorDriver.Create(generators);
                    driver.RunGeneratorsAndUpdateCompilation(compilation, out var updatedCompilation, out var generatorDiagnostics);
                    compilation = (CSharpCompilation)updatedCompilation;

                    foreach (var d in generatorDiagnostics)
                        Console.WriteLine($"[GENERATOR] {d}");
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[XLR.Core] Generator execution failed: {ex.Message}");
        }

        // --- Compilează și generează assembly-ul
        using var ms = new MemoryStream();
        var emitResult = compilation.Emit(ms);

        var result = new CompileResult
        {
            Diagnostics = emitResult.Diagnostics.ToArray()
        };

        if (!emitResult.Success)
        {
            foreach (var d in result.Diagnostics)
                Console.WriteLine($"[XLR.Core][ERR] {d}");
            return result;
        }

        ms.Seek(0, SeekOrigin.Begin);
        var asm = Assembly.Load(ms.ToArray());

        // --- Analizează modificările față de snapshot (dacă există)
        var changed = new Dictionary<string, string[]>();
        if (previousSnapshotPath != null && File.Exists(previousSnapshotPath))
        {
            var diff = _analyzer.CompareFiles(previousSnapshotPath, filePath);
            if (!diff.HasStructuralChanges)
                changed["UnknownType"] = diff.ChangedMethods;
        }

        Console.WriteLine($"[XLR.Core] Compilation OK: {Path.GetFileName(filePath)}");

        return new CompileResult
        {
            Assembly = asm,
            Diagnostics = emitResult.Diagnostics.ToArray(),
            ChangedMethodsByType = changed
        };
    }





    public CompileResult CompileSource(string code, string? sourceFilePath = null, IEnumerable<MetadataReference>? extraReferences = null)
    {
        try
        {
            var syntax = CSharpSyntaxTree.ParseText(code, path: sourceFilePath);

            var references = AppDomain.CurrentDomain.GetAssemblies()
                .Where(a => !a.IsDynamic && !string.IsNullOrWhiteSpace(a.Location))
                .DistinctBy(a => a.Location)
                .Select(a => MetadataReference.CreateFromFile(a.Location))
                .Cast<PortableExecutableReference>()
                .ToList();

            if (extraReferences != null)
            {
                foreach (var r in extraReferences)
                {
                    if (r is PortableExecutableReference peRef)
                        references.Add(peRef);
                }
            }

            // 🔍 Detectează librăriile externe folosite în cod
            var dynamicRefs = ResolveDynamicReferences(code);
            foreach (var r in dynamicRefs)
            {
                if (!references.Any(x => x.FilePath == r.FilePath))
                    references.Add(r);
            }

            // ⚙️ Creează compilarea din sursă
            var compilation = CSharpCompilation.Create(
                assemblyName: $"XLR_Dynamic_{Guid.NewGuid():N}",
                syntaxTrees: new[] { syntax },
                references: references,
                options: new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary)
                    .WithOptimizationLevel(OptimizationLevel.Debug)
                    .WithAllowUnsafe(true)
            );

            // 🧠 Rulează generatorii (CommunityToolkit etc.)
            // 🧠 Rulează generatorii (CommunityToolkit etc.)
            try
            {
                var toolkitGenPath = FindToolkitGeneratorPath();
                if (toolkitGenPath != null && File.Exists(toolkitGenPath))
                {
                    var genAsm = Assembly.LoadFrom(toolkitGenPath);
                    var genTypes = genAsm.GetTypes()
                        .Where(t => typeof(IIncrementalGenerator).IsAssignableFrom(t) && !t.IsAbstract)
                        .ToArray();
                    //var genTypes = genAsm
                    //    .GetTypes(BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static)
                    //    .Where(t => typeof(IIncrementalGenerator).IsAssignableFrom(t) && !t.IsAbstract)
                    //    .ToArray();

                    //var loader = new AnalyzerAssemblyLoader();
                    //var analyzerRef = new AnalyzerFileReference(toolkitGenPath, loader);
                    //var generators = analyzerRef.GetGenerators(LanguageNames.CSharp).ToArray();

                    if (genTypes.Length > 0)
                    {
                        foreach (var g in genTypes)
                        {
                            var incGen = (IIncrementalGenerator)Activator.CreateInstance(g)!;
                            var srcGen = incGen.AsSourceGenerator();
                            var driver = CSharpGeneratorDriver.Create(srcGen);

                            // Rulează generatorii
                            var runResult = driver.RunGenerators(compilation).GetRunResult();

                            foreach (var resultRun in runResult.Results)
                            {
                                foreach (var generated in resultRun.GeneratedSources)
                                {
                                    var genCode = generated.SourceText.ToString();
                                    var genTree = CSharpSyntaxTree.ParseText(genCode);
                                    compilation = compilation.AddSyntaxTrees(genTree);

                                    Console.WriteLine($"[GENERATOR] Added {generated.HintName}");
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[GENERATOR][ERR] {ex}");
            }

            //try
            //{
            //    var toolkitGenPath = FindToolkitGeneratorPath();

            //    if (toolkitGenPath != null && File.Exists(toolkitGenPath))
            //    {
            //        var genAsm = Assembly.LoadFrom(toolkitGenPath);

            //        // Caută toți generatorii incrementali
            //        var genTypes = genAsm.GetTypes()
            //            .Where(t => typeof(IIncrementalGenerator).IsAssignableFrom(t) && !t.IsAbstract)
            //            .ToArray();

            //        if (genTypes.Length > 0)
            //        {
            //            foreach (var g in genTypes)
            //            {
            //                try
            //                {
            //                    var incGen = (IIncrementalGenerator)Activator.CreateInstance(g)!;
            //                    var srcGen = incGen.AsSourceGenerator();
            //                    var driver = CSharpGeneratorDriver.Create(srcGen);
            //                    driver.RunGeneratorsAndUpdateCompilation(compilation, out var updatedCompilation, out var diags);
            //                    compilation = (CSharpCompilation)updatedCompilation;

            //                    foreach (var d in diags)
            //                        Console.WriteLine($"[GENERATOR] {d.Id}: {d.GetMessage()}");
            //                }
            //                catch (Exception ex)
            //                {
            //                    Console.WriteLine($"[GENERATOR][ERR] {g.Name}: {ex.Message}");
            //                }
            //            }
            //        }
            //        else
            //        {
            //            Console.WriteLine("[GENERATOR] Nu s-au găsit generatori în CommunityToolkit.Mvvm.SourceGenerators.dll");
            //        }
            //    }

            //    //if (toolkitGenPath != null && File.Exists(toolkitGenPath))
            //    //{
            //    //    var genAsm = Assembly.LoadFrom(toolkitGenPath);
            //    //    var genTypes = genAsm
            //    //        .GetTypes()
            //    //        .Where(t => typeof(ISourceGenerator).IsAssignableFrom(t) && !t.IsAbstract)
            //    //        .ToArray();

            //    //    if (genTypes.Length > 0)
            //    //    {
            //    //        var generators = genTypes.Select(t => (ISourceGenerator)Activator.CreateInstance(t)!).ToArray();
            //    //        var driver = CSharpGeneratorDriver.Create(generators);
            //    //        driver.RunGeneratorsAndUpdateCompilation(compilation, out var updatedCompilation, out var generatorDiagnostics);
            //    //        compilation = (CSharpCompilation)updatedCompilation;

            //    //        foreach (var d in generatorDiagnostics)
            //    //            Console.WriteLine($"[GENERATOR] {d}");
            //    //    }
            //    //}

            //    //if (toolkitGenPath != null && File.Exists(toolkitGenPath))
            //    //{
            //    //    var loader = new AnalyzerAssemblyLoader(); // clasa ta care implementează IAnalyzerAssemblyLoader
            //    //    var analyzerRef = new AnalyzerFileReference(toolkitGenPath, loader);

            //    //    // IA-I GENERATORII PENTRU C#
            //    //    var generators = analyzerRef.GetGenerators(LanguageNames.CSharp).ToArray();

            //    //    if (generators.Length > 0)
            //    //    {
            //    //        var driver = CSharpGeneratorDriver.Create(generators);
            //    //        driver.RunGeneratorsAndUpdateCompilation(compilation, out var updatedCompilation, out var diagnostics);
            //    //        compilation = (CSharpCompilation)updatedCompilation;

            //    //        foreach (var d in diagnostics)
            //    //            Console.WriteLine($"[GENERATOR] {d.Id}: {d.GetMessage()}");
            //    //    }
            //    //    else
            //    //    {
            //    //        Console.WriteLine("[GENERATOR] Nu s-au găsit generatori în CommunityToolkit.Mvvm.SourceGenerators.dll");
            //    //    }
            //    //}
            //}
            //catch (Exception ex)
            //{
            //    Console.WriteLine($"[XLR.Core] Generator exec failed: {ex.Message}");
            //}

            // 🧱 Compilează în memorie
            using var ms = new MemoryStream();
            var emitResult = compilation.Emit(ms);

            var result = new CompileResult
            {
                Diagnostics = emitResult.Diagnostics.ToArray()
            };

            if (!emitResult.Success)
            {
                foreach (var d in result.Diagnostics)
                    Console.WriteLine($"[XLR.Core][ERR] {d}");
                return result;
            }

            ms.Seek(0, SeekOrigin.Begin);
            var asm = Assembly.Load(ms.ToArray());

            Console.WriteLine($"[XLR.Core] In-memory compilation OK for {sourceFilePath ?? "inline code"}");
            //return result;


            return new CompileResult
            {
                Assembly = asm,
                Diagnostics = emitResult.Diagnostics.ToArray() 
            };
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[XLR.Core][ERR] {ex.Message}");
            return new CompileResult
            {
                Diagnostics = new[]
                {
                Microsoft.CodeAnalysis.Diagnostic.Create(
                    new Microsoft.CodeAnalysis.DiagnosticDescriptor("XLR999", "Error", ex.Message, "Runtime", Microsoft.CodeAnalysis.DiagnosticSeverity.Error, true),
                    Microsoft.CodeAnalysis.Location.None)
            }
            };
        }
    }


    // -------------------------------------------------------------------------------------
    // 🔍 Detectează automat DLL-urile externe folosite în fișier (third-party references)
    // -------------------------------------------------------------------------------------
    private static IEnumerable<PortableExecutableReference> ResolveDynamicReferences(string code)
    {
        var resolved = new List<PortableExecutableReference>();

        // 1️⃣ Extrage toate directivele "using ..."
        var matches = Regex.Matches(code, @"using\s+([A-Za-z0-9_.]+);");
        var namespaces = matches.Select(m => m.Groups[1].Value).Distinct().ToList();

        // 2️⃣ Colectează asamblările deja încărcate
        var loadedAssemblies = AppDomain.CurrentDomain.GetAssemblies()
            .Where(a => !a.IsDynamic && !string.IsNullOrWhiteSpace(a.Location))
            .DistinctBy(a => a.Location)
            .ToDictionary(a => a.GetName().Name!, a => a.Location);

        foreach (var ns in namespaces)
        {
            // sărim peste namespace-uri standard
            if (IsSystemNamespace(ns))
                continue;

            // caută o asamblare deja încărcată care corespunde namespace-ului
            var match = loadedAssemblies.Keys.FirstOrDefault(k =>
                ns.StartsWith(k, StringComparison.OrdinalIgnoreCase));

            if (match != null)
            {
                try
                {
                    resolved.Add(MetadataReference.CreateFromFile(loadedAssemblies[match]));
                    continue;
                }
                catch { }
            }

            // fallback: caută DLL-uri în bin directory
            var baseDir = AppDomain.CurrentDomain.BaseDirectory;
            var dllName = ns.Split('.')[0];
            var possible = Directory.GetFiles(baseDir, $"{dllName}*.dll", SearchOption.AllDirectories);

            foreach (var dll in possible)
            {
                try
                {
                    resolved.Add(MetadataReference.CreateFromFile(dll));
                }
                catch { }
            }
        }

        return resolved;
    }

    // -------------------------------------------------------------------------------------
    // 🧠 Găsește calea completă a CommunityToolkit.Mvvm.SourceGenerators.dll (dacă există)
    // -------------------------------------------------------------------------------------
    private static string? FindToolkitGeneratorPath()
    {
        try
        {
            var asm = AppDomain.CurrentDomain.GetAssemblies()
                .FirstOrDefault(a => a.GetName().Name == "CommunityToolkit.Mvvm");

            if (asm == null || string.IsNullOrEmpty(asm.Location))
                return null;


            return asm.Location;

            //var dir = Path.GetDirectoryName(asm.Location)!;
            //var genPath = Path.Combine(dir, "CommunityToolkit.Mvvm.SourceGenerators.dll");
            //return File.Exists(genPath) ? genPath : null;
        }
        catch
        {
            return null;
        }
    }

    private static bool IsSystemNamespace(string ns) =>
        ns.StartsWith("System", StringComparison.OrdinalIgnoreCase)
        || ns.StartsWith("Microsoft", StringComparison.OrdinalIgnoreCase)
        || ns.StartsWith("netstandard", StringComparison.OrdinalIgnoreCase);
}
