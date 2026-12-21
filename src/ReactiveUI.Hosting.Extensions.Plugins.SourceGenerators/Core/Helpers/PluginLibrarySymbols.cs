// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Microsoft.CodeAnalysis;

namespace ReactiveUI.Hosting.Extensions.Plugins.SourceGenerators.Helpers;

/// <summary>The symbols of one plug-in package in a compilation.</summary>
/// <param name="Library">The package's metadata names.</param>
/// <param name="PluginInterface">The <c>IPlugin</c> interface.</param>
/// <param name="RegisterPluginAttribute">The <c>RegisterPluginAttribute</c> class.</param>
/// <param name="PluginOrderAttribute">The <c>PluginOrderAttribute</c> class.</param>
/// <param name="PluginProvider">The <c>IPluginProvider</c> interface.</param>
internal sealed record PluginLibrarySymbols(
    PluginLibrary Library,
    INamedTypeSymbol PluginInterface,
    INamedTypeSymbol RegisterPluginAttribute,
    INamedTypeSymbol PluginOrderAttribute,
    INamedTypeSymbol PluginProvider)
{
    /// <summary>Resolves a plug-in package's symbols.</summary>
    /// <param name="compilation">The compilation to search.</param>
    /// <param name="library">The package to resolve.</param>
    /// <returns>The symbols, or null when the compilation does not reference a version of the package with generator support.</returns>
    internal static PluginLibrarySymbols? Resolve(Compilation compilation, PluginLibrary library)
    {
        var pluginInterface = compilation.GetTypeByMetadataName(library.PluginInterface);
        var registerPluginAttribute = compilation.GetTypeByMetadataName(library.RegisterPluginAttribute);
        var pluginOrderAttribute = compilation.GetTypeByMetadataName(library.PluginOrderAttribute);
        var pluginProvider = compilation.GetTypeByMetadataName(library.PluginProvider);
        return pluginInterface is null || registerPluginAttribute is null || pluginOrderAttribute is null || pluginProvider is null
            ? null
            : new(library, pluginInterface, registerPluginAttribute, pluginOrderAttribute, pluginProvider);
    }
}
