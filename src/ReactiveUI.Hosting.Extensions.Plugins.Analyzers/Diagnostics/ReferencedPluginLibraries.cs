// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Microsoft.CodeAnalysis;

namespace ReactiveUI.Hosting.Extensions.Plugins.Analyzers.Diagnostics;

/// <summary>Finds the plug-in packages a compilation references.</summary>
internal static class ReferencedPluginLibraries
{
    /// <summary>The number of plug-in packages: ReactiveUI.Hosting.Extensions.Plugins and its System.Reactive twin.</summary>
    private const int PluginLibraryCount = 2;

    /// <summary>Resolves the symbols of every plug-in package the compilation references.</summary>
    /// <param name="compilation">The compilation to search.</param>
    /// <returns>The packages' symbols; empty when the compilation references neither package.</returns>
    internal static List<PluginLibrarySymbols> Resolve(Compilation compilation)
    {
        var libraries = new List<PluginLibrarySymbols>(PluginLibraryCount);
        AddIfReferenced(libraries, compilation, PluginLibrary.Core);
        AddIfReferenced(libraries, compilation, PluginLibrary.Reactive);
        return libraries;
    }

    /// <summary>Adds a package's symbols when the compilation references it.</summary>
    /// <param name="libraries">The list that receives the symbols.</param>
    /// <param name="compilation">The compilation to search.</param>
    /// <param name="library">The package.</param>
    private static void AddIfReferenced(List<PluginLibrarySymbols> libraries, Compilation compilation, PluginLibrary library)
    {
        if (PluginLibrarySymbols.Resolve(compilation, library) is { } symbols)
        {
            libraries.Add(symbols);
        }
    }
}
