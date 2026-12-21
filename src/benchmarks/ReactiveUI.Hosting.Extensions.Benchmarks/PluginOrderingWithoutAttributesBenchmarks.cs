// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.CompilerServices;
using BenchmarkDotNet.Attributes;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileSystemGlobbing;
using ReactiveUI.Hosting.Extensions.Plugins;

namespace ReactiveUI.Hosting.Extensions.Benchmarks;

/// <summary>Measures the plugin ordering path for plugins that carry no order attribute, which is how most plugins are written.</summary>
[MemoryDiagnoser]
[DebuggerDisplay("Plugin count = {PluginCount}")]
public class PluginOrderingWithoutAttributesBenchmarks
{
    /// <summary>The number of plugin types in the benchmark fixture.</summary>
    private const int PluginTypeVariants = 2;

    /// <summary>Stores the assemblies passed to the production ordering path.</summary>
    private readonly HashSet<Assembly> _assemblies = [typeof(PluginOrderingWithoutAttributesBenchmarks).Assembly];

    /// <summary>Stores the configured plugin builder.</summary>
    private PlainPluginBuilder _pluginBuilder = null!;

    /// <summary>Gets or sets the number of discovered plugins to order.</summary>
    [Params(2, 32)]
    public int PluginCount { get; set; }

    /// <summary>Creates the plugin sequence used by each benchmark invocation.</summary>
    [GlobalSetup]
    public void Setup()
    {
        var plugins = new IPlugin?[PluginCount];
        for (var index = 0; index < plugins.Length; index++)
        {
            plugins[index] = index % PluginTypeVariants == 0 ? new FirstPlainPlugin() : new SecondPlainPlugin();
        }

        _pluginBuilder = new() { AssemblyScanFunc = _ => plugins };
    }

    /// <summary>Filters nullable results and orders plugins that have no order attribute.</summary>
    /// <returns>The ordered plugin list.</returns>
    [Benchmark]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public List<IPlugin> OrderPlugins() =>
        HostBuilderPluginExtensions.GetOrderedPlugins(_pluginBuilder, _assemblies);

    /// <summary>Provides the minimal builder needed by the production ordering path.</summary>
    private sealed class PlainPluginBuilder : IPluginBuilder
    {
        /// <inheritdoc />
        public IList<string> PluginDirectories { get; } = [];

        /// <inheritdoc />
        public IList<string> FrameworkDirectories { get; } = [];

        /// <inheritdoc />
        public bool UseContentRoot { get; set; }

        /// <inheritdoc />
        public bool FailIfNoPlugins { get; set; }

        /// <inheritdoc />
        public Matcher FrameworkMatcher { get; } = new();

        /// <inheritdoc />
        public Matcher PluginMatcher { get; } = new();

        /// <inheritdoc />
        public Func<string, bool> ValidatePlugin { get; set; } = static _ => true;

        /// <inheritdoc />
        public Func<Assembly, IEnumerable<IPlugin?>?> AssemblyScanFunc { get; set; } = static _ => [];
    }

    /// <summary>A plugin without an order attribute.</summary>
    private sealed class FirstPlainPlugin : IPlugin
    {
        /// <inheritdoc />
        public void ConfigureHost(object hostBuilderContext, IServiceCollection serviceCollection)
        {
        }
    }

    /// <summary>A second plugin type without an order attribute.</summary>
    private sealed class SecondPlainPlugin : IPlugin
    {
        /// <inheritdoc />
        public void ConfigureHost(object hostBuilderContext, IServiceCollection serviceCollection)
        {
        }
    }
}
