// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Reflection;
using Microsoft.Extensions.FileSystemGlobbing;
#if REACTIVE_SHIM
using ReactiveUI.Hosting.Extensions.Reactive.Plugins;
#else
using ReactiveUI.Hosting.Extensions.Plugins;
#endif

namespace ReactiveUI.Hosting.Extensions.PluginService.Platform.Tests;

/// <summary>A plugin builder that keeps the scan directories and matchers the service host configures.</summary>
internal sealed class ScanRecordingPluginBuilder : IPluginBuilder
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
    public Func<Assembly, IEnumerable<IPlugin?>?> AssemblyScanFunc { get; set; } = PluginScanner.ScanForPluginInstances;
}
