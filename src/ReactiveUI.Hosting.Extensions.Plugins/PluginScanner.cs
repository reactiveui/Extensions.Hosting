// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;
using System.Reflection;
#if REACTIVE_SHIM
using ReactiveUI.Hosting.Extensions.Reactive.Plugins.Internals;
#else
using ReactiveUI.Hosting.Extensions.Plugins.Internals;
#endif

#if REACTIVE_SHIM
namespace ReactiveUI.Hosting.Extensions.Reactive.Plugins;
#else
namespace ReactiveUI.Hosting.Extensions.Plugins;
#endif

/// <summary>Provides methods for discovering and instantiating plugin implementations from assemblies using naming conventions or type scanning.</summary>
/// <remarks>The PluginScanner class is intended for use in scenarios where plugins implementing the IPlugin
/// interface need to be dynamically located and instantiated from assemblies. All methods are static and
/// thread-safe.</remarks>
public static class PluginScanner
{
    /// <summary>The name of the provider class the plug-in source generator writes into each assembly with marked plug-ins.</summary>
    internal const string GeneratedProviderClassName = "GeneratedPluginProvider";

    /// <summary>Discovers and instantiates plugins from the specified assembly using a naming convention.</summary>
    /// <param name="pluginAssembly">The assembly to search for a type named 'Plugin' within its root namespace. Cannot be null.</param>
    /// <returns>An enumerable containing the instantiated plugin if a matching type is found; otherwise, an empty enumerable.</returns>
    /// <exception cref="ArgumentNullException">Thrown if <paramref name="pluginAssembly"/> is null.</exception>
    /// <remarks>This method looks for a type named 'Plugin' in the root namespace of the provided assembly.
    /// The type must implement the IPlugin interface and have a public parameterless constructor. If no such type
    /// exists, the method returns an empty sequence.</remarks>
    public static IEnumerable<IPlugin> ByNamingConvention(Assembly pluginAssembly)
    {
        ArgumentExceptionHelper.ThrowIfNull(pluginAssembly);

        return ByNamingConventionCore(pluginAssembly);
    }

    /// <summary>Scans the specified assembly for types that implement the IPlugin interface and creates instances of each discovered plugin type.</summary>
    /// <param name="pluginAssembly">The assembly to scan for types implementing the IPlugin interface. Cannot be null.</param>
    /// <returns>An enumerable collection of IPlugin instances representing each non-abstract, public class in the assembly that
    /// implements IPlugin. Instances are created lazily while the sequence is enumerated.</returns>
    /// <exception cref="ArgumentNullException">Thrown if <paramref name="pluginAssembly"/> is null.</exception>
    /// <remarks>When the assembly holds the <c>GeneratedPluginProvider</c> the plug-in source generator writes, the
    /// provider creates the classes marked with <see cref="RegisterPluginAttribute"/>, internal ones included. Otherwise only
    /// non-abstract, non-generic, public classes that implement IPlugin are considered. Each type is
    /// instantiated using its parameterless constructor. If instantiation fails, enumeration throws and no null
    /// element is produced.</remarks>
    public static IEnumerable<IPlugin> ScanForPluginInstances(Assembly pluginAssembly)
    {
        ArgumentExceptionHelper.ThrowIfNull(pluginAssembly);

        return ScanForPluginInstancesCore(pluginAssembly);
    }

    /// <summary>Creates the provider the plug-in source generator wrote into an assembly, found among its exported types.</summary>
    /// <param name="exportedTypes">The assembly's exported types.</param>
    /// <returns>A new provider, or null when the assembly has none.</returns>
    internal static IPluginProvider? CreateGeneratedProvider(Type[] exportedTypes)
    {
        // The generated provider is public, so it is among the types a scan reads anyway. The interface check allocates
        // nothing and rules out almost every type before its name is read.
        foreach (var type in exportedTypes)
        {
            if (typeof(IPluginProvider).IsAssignableFrom(type) && type.Name == GeneratedProviderClassName)
            {
                return (IPluginProvider)Activator.CreateInstance(type)!;
            }
        }

        return null;
    }

    /// <summary>Creates a plugin for every concrete, non-generic plugin class among an assembly's exported types.</summary>
    /// <param name="plugins">The list that receives the plugins.</param>
    /// <param name="exportedTypes">The assembly's exported types.</param>
    internal static void AddPlugins(List<IPlugin> plugins, Type[] exportedTypes)
    {
        foreach (var type in exportedTypes)
        {
            if (TryCreatePlugin(type) is { } plugin)
            {
                plugins.Add(plugin);
            }
        }
    }

    /// <summary>Gets the exported types of an assembly as an array, so iterating them needs no enumerator object.</summary>
    /// <param name="assembly">The assembly to read.</param>
    /// <returns>The array the runtime returns, or a copy for assembly types that return another sequence.</returns>
    internal static Type[] GetExportedTypeArray(Assembly assembly)
    {
        var exportedTypes = assembly.ExportedTypes;
        return exportedTypes as Type[] ?? new List<Type>(exportedTypes).ToArray();
    }

    /// <summary>Discovers a plugin using the conventional root namespace Plugin type name.</summary>
    /// <param name="pluginAssembly">The assembly to scan.</param>
    /// <returns>The discovered plugin, or an empty sequence when no conventional plugin type exists.</returns>
    private static IEnumerable<IPlugin> ByNamingConventionCore(Assembly pluginAssembly)
    {
        var type = pluginAssembly.GetType(AssemblySimpleName.CreateTypeName(pluginAssembly, ".Plugin"), false, false);
        if (type is null || Activator.CreateInstance(type) is not IPlugin plugin)
        {
            yield break;
        }

        yield return plugin;
    }

    /// <summary>Creates a plugin from an exported type when it is a concrete, non-generic plugin class.</summary>
    /// <param name="type">The exported type to inspect.</param>
    /// <returns>The new plugin, or null when the type is not a concrete plugin class.</returns>
    private static IPlugin? TryCreatePlugin(Type type) =>
        !typeof(IPlugin).IsAssignableFrom(type) || !type.IsClass || type.IsAbstract || type.ContainsGenericParameters
            ? null
            : Activator.CreateInstance(type) as IPlugin;

    /// <summary>Scans the supplied assembly for concrete plugin implementations.</summary>
    /// <param name="pluginAssembly">The assembly to scan.</param>
    /// <returns>The plugin instances created by the assembly's generated provider, or else from matching exported types.</returns>
    private static IEnumerable<IPlugin> ScanForPluginInstancesCore(Assembly pluginAssembly)
    {
        var exportedTypes = GetExportedTypeArray(pluginAssembly);
        if (CreateGeneratedProvider(exportedTypes) is { } provider)
        {
            for (var index = 0; index < provider.Count; index++)
            {
                yield return provider.CreatePlugin(index);
            }

            yield break;
        }

        foreach (var type in exportedTypes)
        {
            if (TryCreatePlugin(type) is { } plugin)
            {
                yield return plugin;
            }
        }
    }
}
