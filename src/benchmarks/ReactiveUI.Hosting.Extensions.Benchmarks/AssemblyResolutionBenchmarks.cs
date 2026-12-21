// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using BenchmarkDotNet.Attributes;
using ReactiveUI.Hosting.Extensions.Plugins.Internals;

namespace ReactiveUI.Hosting.Extensions.Benchmarks;

/// <summary>Measures looking up already loaded assemblies and resolving assembly files next to a plugin.</summary>
[MemoryDiagnoser]
[DebuggerDisplay("Resolves assemblies next to {_resolver}")]
public class AssemblyResolutionBenchmarks
{
    /// <summary>The name of an assembly that is loaded, with the benchmark assembly as the match.</summary>
    private readonly AssemblyName _loadedName = new(typeof(AssemblyResolutionBenchmarks).Assembly.GetName().Name!);

    /// <summary>The name of an assembly that is not loaded.</summary>
    private readonly AssemblyName _missingName = new("ReactiveUI.Hosting.Extensions.NotLoaded");

    /// <summary>Resolves files in the folder of the benchmark assembly.</summary>
    private readonly AssemblyDependencyResolver _resolver =
        new(Path.Combine(AppContext.BaseDirectory, "plugin.dll"));

    /// <summary>The unmanaged library name that has no file extension.</summary>
    private readonly string _unmanagedName = "ReactiveUI.Hosting.Extensions.Benchmarks";

    /// <summary>Looks up a loaded assembly by simple name.</summary>
    /// <returns>Whether the assembly was found.</returns>
    [Benchmark]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool TryGetLoadedAssembly() => AssemblyLoadContext.Default.TryGetAssembly(_loadedName, out _);

    /// <summary>Looks up an assembly that is not loaded, which visits every loaded assembly.</summary>
    /// <returns>Whether the assembly was found.</returns>
    [Benchmark]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool TryGetMissingAssembly() => AssemblyLoadContext.Default.TryGetAssembly(_missingName, out _);

    /// <summary>Resolves a managed assembly file that exists next to the plugin.</summary>
    /// <returns>The path, or null.</returns>
    [Benchmark]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public string? ResolveExistingAssembly() => _resolver.ResolveAssemblyToPath(_loadedName);

    /// <summary>Resolves a managed assembly file that does not exist next to the plugin.</summary>
    /// <returns>The path, or null.</returns>
    [Benchmark]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public string? ResolveMissingAssembly() => _resolver.ResolveAssemblyToPath(_missingName);

    /// <summary>Resolves an unmanaged library name that has no extension.</summary>
    /// <returns>The path, or null.</returns>
    [Benchmark]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public string? ResolveUnmanagedLibrary() => _resolver.ResolveUnmanagedDllToPath(_unmanagedName);
}
