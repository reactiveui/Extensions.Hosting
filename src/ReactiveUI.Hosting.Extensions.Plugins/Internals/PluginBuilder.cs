// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;
using System.Reflection;
using Microsoft.Extensions.FileSystemGlobbing;

#if REACTIVE_SHIM
namespace ReactiveUI.Hosting.Extensions.Reactive.Plugins.Internals;
#else
namespace ReactiveUI.Hosting.Extensions.Plugins.Internals;
#endif

/// <summary>Provides configuration and matching logic for plugin discovery and loading within the application.</summary>
/// <remarks>The PluginBuilder class exposes properties and delegates that allow customization of plugin scanning,
/// validation, and directory management. It is typically used to configure how plugins are identified and loaded at
/// runtime. This class is intended for internal use and is not designed for direct consumption by external
/// code.</remarks>
internal sealed class PluginBuilder : IPluginBuilder
{
    /// <summary>The default assembly scan, cached so the scan can tell when <see cref="AssemblyScanFunc"/> has not been replaced.</summary>
    internal static readonly Func<Assembly, IEnumerable<IPlugin?>?> DefaultAssemblyScan = PluginScanner.ScanForPluginInstances;

    /// <summary>Holds the framework matcher, created on first use because most hosts never add a glob.</summary>
    private Matcher? _frameworkMatcher;

    /// <summary>Holds the plugin matcher, created on first use because most hosts never add a glob.</summary>
    private Matcher? _pluginMatcher;

    /// <inheritdoc />
    public Matcher FrameworkMatcher => _frameworkMatcher ??= new();

    /// <inheritdoc />
    public Matcher PluginMatcher => _pluginMatcher ??= new();

    /// <inheritdoc />
    public Func<string, bool> ValidatePlugin { get; set; } = static _ => true;

    /// <inheritdoc />
    public Func<Assembly, IEnumerable<IPlugin?>?> AssemblyScanFunc { get; set; } = DefaultAssemblyScan;

    /// <inheritdoc />
    public IList<string> PluginDirectories { get; } = [];

    /// <inheritdoc />
    public IList<string> FrameworkDirectories { get; } = [];

    /// <inheritdoc />
    public bool UseContentRoot { get; set; }

    /// <inheritdoc />
    public bool FailIfNoPlugins { get; set; }
}
