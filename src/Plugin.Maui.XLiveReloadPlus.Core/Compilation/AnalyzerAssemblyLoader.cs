using System.Collections.Generic;
using System.Reflection;
using Microsoft.CodeAnalysis;

namespace Plugin.Maui.XLiveReloadPlus.Runtime.Compilation
{
    // Această clasă înlocuiește cea internă din Roslyn
    public sealed class AnalyzerAssemblyLoader : IAnalyzerAssemblyLoader
    {
        private readonly Dictionary<string, Assembly> _loadedAssemblies = new();

        public void AddDependencyLocation(string fullPath)
        {
            // Poți ignora — Roslyn îl folosește pentru caching
        }

        public Assembly LoadFromPath(string fullPath)
        {
            if (_loadedAssemblies.TryGetValue(fullPath, out var asm))
                return asm;

            var assembly = Assembly.LoadFrom(fullPath);
            _loadedAssemblies[fullPath] = assembly;
            return assembly;
        }
    }
}
