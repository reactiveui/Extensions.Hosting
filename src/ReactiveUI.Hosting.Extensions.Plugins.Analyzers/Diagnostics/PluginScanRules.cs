// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Microsoft.CodeAnalysis;

namespace ReactiveUI.Hosting.Extensions.Plugins.Analyzers.Diagnostics;

/// <summary>Decides which classes reflection scanning finds and which carry the plug-in marker.</summary>
internal static class PluginScanRules
{
    /// <summary>Determines whether reflection scanning would create a class: public, concrete, non-generic and implementing <c>IPlugin</c>.</summary>
    /// <param name="type">The type to check.</param>
    /// <param name="pluginInterface">The <c>IPlugin</c> interface.</param>
    /// <returns>true when reflection scanning finds the type.</returns>
    internal static bool IsScannablePlugin(INamedTypeSymbol type, INamedTypeSymbol pluginInterface) =>
        type.TypeKind == TypeKind.Class
        && !type.IsAbstract
        && !type.IsStatic
        && !type.IsGenericType
        && IsPublic(type)
        && PluginTypeRules.Implements(type, pluginInterface);

    /// <summary>Determines whether a type has an attribute of the given class.</summary>
    /// <param name="type">The type to check.</param>
    /// <param name="attributeClass">The attribute class.</param>
    /// <returns>true when the type has the attribute.</returns>
    internal static bool HasAttribute(INamedTypeSymbol type, INamedTypeSymbol attributeClass)
    {
        foreach (var attribute in type.GetAttributes())
        {
            if (SymbolEqualityComparer.Default.Equals(attribute.AttributeClass, attributeClass))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Determines whether a type and every type it is nested in are public.</summary>
    /// <param name="type">The type to check.</param>
    /// <returns>true when the type is exported from its assembly.</returns>
    private static bool IsPublic(INamedTypeSymbol type)
    {
        for (INamedTypeSymbol? current = type; current is not null; current = current.ContainingType)
        {
            if (current.DeclaredAccessibility != Accessibility.Public)
            {
                return false;
            }
        }

        return true;
    }
}
