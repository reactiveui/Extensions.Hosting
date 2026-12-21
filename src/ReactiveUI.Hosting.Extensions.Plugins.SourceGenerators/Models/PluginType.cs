// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Microsoft.CodeAnalysis;

namespace ReactiveUI.Hosting.Extensions.Plugins.SourceGenerators.Models;

/// <summary>A plug-in class the generated provider creates.</summary>
/// <param name="TypeName">The class's <c>global::</c>-qualified name.</param>
/// <param name="Order">The class's <c>PluginOrderAttribute</c> value.</param>
internal readonly record struct PluginType(string TypeName, int Order)
{
    /// <summary>Reads a class marked with <c>RegisterPluginAttribute</c>.</summary>
    /// <param name="context">The marked class.</param>
    /// <param name="library">The plug-in package whose attribute marks it.</param>
    /// <param name="cancellationToken">Cancels the read when the compilation changes.</param>
    /// <returns>The plug-in, or null when generated code cannot create it; the analyzers report why.</returns>
    internal static PluginType? Create(in GeneratorAttributeSyntaxContext context, PluginLibrary library, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        // The marker resolved, but a compilation can still lack the package's other types, for example when it declares
        // its own attribute with the same name.
        var symbols = PluginLibrarySymbols.Resolve(context.SemanticModel.Compilation, library);
        var type = (INamedTypeSymbol)context.TargetSymbol;
        return symbols is null || PluginTypeRules.Validate(type, symbols, out var order) != PluginTypeViolation.None
            ? null
            : new PluginType(type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat), order);
    }

    /// <summary>Drops the classes generated code cannot create and sorts the rest by order, then by name.</summary>
    /// <param name="plugins">The marked classes, null where generated code cannot create one.</param>
    /// <returns>The sorted plug-ins, in an order that does not depend on file order.</returns>
    internal static EquatableArray<PluginType> Sort(ImmutableArray<PluginType?> plugins)
    {
        var sorted = new List<PluginType>(plugins.Length);
        foreach (var plugin in plugins)
        {
            if (plugin is { } value)
            {
                sorted.Add(value);
            }
        }

        sorted.Sort(static (left, right) =>
        {
            var byOrder = left.Order.CompareTo(right.Order);
            return byOrder != 0 ? byOrder : string.CompareOrdinal(left.TypeName, right.TypeName);
        });
        return new([.. sorted]);
    }
}
