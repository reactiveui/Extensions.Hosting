// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Microsoft.Extensions.DependencyInjection;
using ReactivePlugin = ReactiveUI.Hosting.Extensions.Reactive.Plugins.IPlugin;
using StandardPlugin = ReactiveUI.Hosting.Extensions.Plugins.IPlugin;

namespace ReactiveUI.Hosting.Extensions.Tests;

/// <summary>Conventional plugin type used to cover naming-convention scanners.</summary>
public sealed class Plugin : StandardPlugin, ReactivePlugin
{
    /// <inheritdoc />
    public void ConfigureHost(object hostBuilderContext, IServiceCollection serviceCollection)
    {
    }
}
