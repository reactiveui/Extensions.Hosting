// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Microsoft.Extensions.DependencyInjection;
using ReactiveUI.Hosting.Extensions.Plugins;

namespace ReactiveUI.Hosting.Extensions.Tests;

/// <summary>A plugin with a custom order attribute for testing plugin ordering.</summary>
[PluginOrder(100)]
public class OrderedTestPlugin : IPlugin
{
    /// <inheritdoc />
    public void ConfigureHost(object hostBuilderContext, IServiceCollection serviceCollection)
    {
    }
}
