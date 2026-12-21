// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.CompilerServices;
using BenchmarkDotNet.Attributes;
using Microsoft.Extensions.FileSystemGlobbing;
using ReactiveUI.Hosting.Extensions.GeneratedPlugins.Fixture;
using ReactiveUI.Hosting.Extensions.Plugins;

namespace ReactiveUI.Hosting.Extensions.Benchmarks;

/// <summary>Measures plugin discovery over an assembly that holds plugins and one that holds none.</summary>
[MemoryDiagnoser]
[DebuggerDisplay("Scans plugin assemblies")]
public class PluginScannerBenchmarks
{
    /// <summary>An assembly with a few exported types and no plugin.</summary>
    private readonly Assembly _assemblyWithoutPlugins = typeof(Matcher).Assembly;

    /// <summary>The benchmark assembly, which exports two plugins and one that follows the naming convention.</summary>
    private readonly Assembly _assemblyWithPlugins = typeof(Plugin).Assembly;

    /// <summary>An assembly whose two plug-ins the source generator registered, so scanning creates them through its provider.</summary>
    private readonly Assembly _assemblyWithProvider = typeof(LateGeneratedPlugin).Assembly;

    /// <summary>Scans an assembly that has no type named after the convention.</summary>
    /// <returns>The number of plugins found.</returns>
    [Benchmark]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int NamingConventionMissing() => Count(PluginScanner.ByNamingConvention(_assemblyWithoutPlugins));

    /// <summary>Scans an assembly that has a type named after the convention.</summary>
    /// <returns>The number of plugins found.</returns>
    [Benchmark]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int NamingConventionFound() => Count(PluginScanner.ByNamingConvention(_assemblyWithPlugins));

    /// <summary>Scans the exported types of an assembly that holds no plugin.</summary>
    /// <returns>The number of plugins found.</returns>
    [Benchmark]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int TypeScanNone() => Count(PluginScanner.ScanForPluginInstances(_assemblyWithoutPlugins));

    /// <summary>Scans the exported types of an assembly that holds two plugins.</summary>
    /// <returns>The number of plugins found.</returns>
    [Benchmark]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int TypeScanTwo() => Count(PluginScanner.ScanForPluginInstances(_assemblyWithPlugins));

    /// <summary>Scans an assembly whose two plug-ins come from a generated provider rather than its exported types.</summary>
    /// <returns>The number of plugins found.</returns>
    [Benchmark]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int GeneratedProviderScan() => Count(PluginScanner.ScanForPluginInstances(_assemblyWithProvider));

    /// <summary>Counts a scan result the way the host does, through its read-only list when it has one.</summary>
    /// <param name="plugins">The scan result.</param>
    /// <returns>The number of plugins.</returns>
    private static int Count(IEnumerable<IPlugin> plugins)
    {
        if (plugins is IReadOnlyList<IPlugin> list)
        {
            return list.Count;
        }

        var count = 0;
        foreach (var plugin in plugins)
        {
            _ = plugin;
            count++;
        }

        return count;
    }
}
