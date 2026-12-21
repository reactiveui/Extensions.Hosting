// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace ReactiveUI.Hosting.Extensions.Plugins.SourceGenerators.Helpers;

/// <summary>The metadata names of one plug-in package's types, which differ only by namespace between the two packages.</summary>
/// <param name="Namespace">The package's plug-in namespace.</param>
/// <param name="PluginInterface">The metadata name of <c>IPlugin</c>.</param>
/// <param name="RegisterPluginAttribute">The metadata name of <c>RegisterPluginAttribute</c>.</param>
/// <param name="PluginOrderAttribute">The metadata name of <c>PluginOrderAttribute</c>.</param>
/// <param name="PluginProvider">The metadata name of <c>IPluginProvider</c>.</param>
internal sealed record PluginLibrary(
    string Namespace,
    string PluginInterface,
    string RegisterPluginAttribute,
    string PluginOrderAttribute,
    string PluginProvider)
{
    /// <summary>The ReactiveUI.Hosting.Extensions.Plugins package.</summary>
    internal static readonly PluginLibrary Core = Create("ReactiveUI.Hosting.Extensions.Plugins");

    /// <summary>The ReactiveUI.Hosting.Extensions.Plugins.Reactive package.</summary>
    internal static readonly PluginLibrary Reactive = Create("ReactiveUI.Hosting.Extensions.Reactive.Plugins");

    /// <summary>Builds the metadata names for a plug-in namespace.</summary>
    /// <param name="pluginNamespace">The package's plug-in namespace.</param>
    /// <returns>The package's metadata names.</returns>
    private static PluginLibrary Create(string pluginNamespace) =>
        new(
            pluginNamespace,
            $"{pluginNamespace}.IPlugin",
            $"{pluginNamespace}.RegisterPluginAttribute",
            $"{pluginNamespace}.PluginOrderAttribute",
            $"{pluginNamespace}.IPluginProvider");
}
