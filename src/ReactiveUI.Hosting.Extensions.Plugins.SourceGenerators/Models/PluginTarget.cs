// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Microsoft.CodeAnalysis;

namespace ReactiveUI.Hosting.Extensions.Plugins.SourceGenerators.Models;

/// <summary>What the generator needs from a compilation that references one plug-in package.</summary>
/// <param name="Library">The plug-in package.</param>
/// <param name="ProviderNamespace">The namespace of the compilation's own provider, named after its assembly.</param>
/// <param name="ReferencedProviders">The <c>global::</c>-qualified names of the providers in referenced assemblies, in reference order.</param>
internal sealed record PluginTarget(PluginLibrary Library, string ProviderNamespace, EquatableArray<string> ReferencedProviders)
{
    /// <summary>Gets the <c>global::</c>-qualified name of the compilation's own provider.</summary>
    internal string ProviderTypeName => ToProviderTypeName(ProviderNamespace);

    /// <summary>Reads a compilation for one plug-in package.</summary>
    /// <param name="compilation">The compilation.</param>
    /// <param name="library">The plug-in package.</param>
    /// <param name="cancellationToken">Cancels the read when the compilation changes.</param>
    /// <returns>The target, or null when the compilation does not reference the package.</returns>
    internal static PluginTarget? Create(Compilation compilation, PluginLibrary library, CancellationToken cancellationToken)
    {
        var symbols = PluginLibrarySymbols.Resolve(compilation, library);
        if (symbols is null)
        {
            return null;
        }

        // Each referenced assembly's provider has a name known from the assembly name, so one lookup per reference finds it
        // without walking any types. The model holds only strings, so it compares equal until a reference changes and the
        // outputs after it stay cached.
        var providers = new List<string>();
        foreach (var assembly in compilation.SourceModule.ReferencedAssemblySymbols)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var providerNamespace = GeneratedNames.ToProviderNamespace(library, assembly.Identity.Name);
            var provider = assembly.GetTypeByMetadataName($"{providerNamespace}.{GeneratedNames.ProviderClassName}");
            if (IsReferencedProvider(provider, symbols.PluginProvider))
            {
                providers.Add(ToProviderTypeName(providerNamespace));
            }
        }

        return new(
            library,
            GeneratedNames.ToProviderNamespace(library, compilation.AssemblyName),
            new([.. providers]));
    }

    /// <summary>Determines whether a referenced assembly's type is a generated provider that other assemblies can create.</summary>
    /// <param name="type">The type with the generated provider's name, or null when the assembly has none.</param>
    /// <param name="providerInterface">The package's <c>IPluginProvider</c> interface.</param>
    /// <returns>true when the type is a public class that implements <paramref name="providerInterface"/> itself.</returns>
    internal static bool IsReferencedProvider(INamedTypeSymbol? type, INamedTypeSymbol providerInterface)
    {
        if (type is not { DeclaredAccessibility: Accessibility.Public, TypeKind: TypeKind.Class })
        {
            return false;
        }

        foreach (var implemented in type.Interfaces)
        {
            if (SymbolEqualityComparer.Default.Equals(implemented, providerInterface))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Builds the <c>global::</c>-qualified name of the provider in a provider namespace.</summary>
    /// <param name="providerNamespace">The provider's namespace.</param>
    /// <returns>The qualified type name.</returns>
    private static string ToProviderTypeName(string providerNamespace) =>
        $"global::{providerNamespace}.{GeneratedNames.ProviderClassName}";
}
