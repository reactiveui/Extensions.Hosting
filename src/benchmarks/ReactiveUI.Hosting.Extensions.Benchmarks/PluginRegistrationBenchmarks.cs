// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Diagnostics;
using BenchmarkDotNet.Attributes;
using Microsoft.Extensions.Hosting;
using ReactiveUI.Hosting.Extensions.Plugins;
using FixtureProvider = ReactiveUI.Hosting.Extensions.Plugins.Generated.ReactiveUI.Hosting.Extensions.GeneratedPlugins.Fixture.GeneratedPluginProvider;

namespace ReactiveUI.Hosting.Extensions.Benchmarks;

/// <summary>Measures plugin registration on a host application builder, from the builder lookup to configuring each plugin.</summary>
[MemoryDiagnoser]
[DebuggerDisplay("Scan directory = {_scanDirectory,nq}")]
public class PluginRegistrationBenchmarks
{
    /// <summary>The file name of the assembly the scan finds.</summary>
    private const string BenchmarkAssemblyFile = "ReactiveUI.Hosting.Extensions.Benchmarks.dll";

    /// <summary>The file name of the assembly whose plug-ins come from a generated provider.</summary>
    private const string GeneratedPluginAssemblyFile = "ReactiveUI.Hosting.Extensions.GeneratedPlugins.Fixture.dll";

    /// <summary>The folder that holds the benchmark assembly.</summary>
    private static readonly string _scanDirectory = AppContext.BaseDirectory;

    /// <summary>The generated provider of the fixture assembly.</summary>
    private readonly FixtureProvider _generatedProvider = new();

    /// <summary>The hosting environment shared by every builder.</summary>
    private IHostEnvironment _environment = null!;

    /// <summary>Takes the hosting environment from a host builder created once.</summary>
    [GlobalSetup]
    public void Setup() => _environment = Host.CreateEmptyApplicationBuilder(settings: null).Environment;

    /// <summary>Registers plugins when no scan directory is configured, so the scan has nothing to visit.</summary>
    /// <returns>The number of services registered.</returns>
    [Benchmark]
    public int ConfigureWithoutDirectories()
    {
        var builder = new BenchmarkHostApplicationBuilder(_environment);
        _ = builder.ConfigurePlugins(static pluginBuilder => pluginBuilder?.RequirePlugins(failIfNone: false));
        return builder.Services.Count;
    }

    /// <summary>Registers plugins by scanning the benchmark assembly's folder and loading the matching assembly.</summary>
    /// <returns>The number of services registered.</returns>
    [Benchmark]
    public int ConfigureWithAssemblyScan()
    {
        var builder = new BenchmarkHostApplicationBuilder(_environment);
        _ = builder.ConfigurePlugins(static pluginBuilder =>
        {
            pluginBuilder!.FrameworkDirectories.Add(_scanDirectory);
            pluginBuilder.IncludeFrameworks(BenchmarkAssemblyFile);
            pluginBuilder.AssemblyScanFunc = PluginScanner.ByNamingConvention;
        });
        return builder.Services.Count;
    }

    /// <summary>Registers plugins by scanning a folder whose matching assembly has a generated provider.</summary>
    /// <returns>The number of services registered.</returns>
    [Benchmark]
    public int ConfigureWithGeneratedProviderScan()
    {
        var builder = new BenchmarkHostApplicationBuilder(_environment);
        _ = builder.ConfigurePlugins(static pluginBuilder =>
        {
            pluginBuilder!.FrameworkDirectories.Add(_scanDirectory);
            pluginBuilder.IncludeFrameworks(GeneratedPluginAssemblyFile);
        });
        return builder.Services.Count;
    }

    /// <summary>Registers the plug-ins of a generated provider directly, as generated ConfigureGeneratedPlugins code does.</summary>
    /// <returns>The number of services registered.</returns>
    [Benchmark]
    public int ConfigureGeneratedProviders()
    {
        var builder = new BenchmarkHostApplicationBuilder(_environment);
        _ = builder.ConfigurePluginProviders(_generatedProvider);
        return builder.Services.Count;
    }

    /// <summary>Registers one explicit plugin instance.</summary>
    /// <returns>The number of services registered.</returns>
    [Benchmark]
    public int ConfigureExplicitPlugin()
    {
        var builder = new BenchmarkHostApplicationBuilder(_environment);
        _ = builder.ConfigurePlugin(new Plugin());
        return builder.Services.Count;
    }

    /// <summary>Adds scan directories and glob rules to a plugin builder.</summary>
    /// <returns>The number of directories configured.</returns>
    [Benchmark]
    public int ConfigureBuilderRules()
    {
        var pluginBuilder = new ReactiveUI.Hosting.Extensions.Plugins.Internals.PluginBuilder();
        pluginBuilder.AddScanDirectories(_scanDirectory);
        pluginBuilder.IncludePlugins("*.dll");
        pluginBuilder.ExcludePlugins("System.*.dll");
        pluginBuilder.IncludeFrameworks("Microsoft.*.dll");
        pluginBuilder.ExcludeFrameworks("*.Tests.dll");
        pluginBuilder.RequirePlugins();
        return pluginBuilder.PluginDirectories.Count + pluginBuilder.FrameworkDirectories.Count;
    }
}
