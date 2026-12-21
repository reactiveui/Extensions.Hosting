// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Microsoft.Extensions.DependencyInjection;

#if REACTIVE_SHIM
using ReactiveUI.Hosting.Extensions.Reactive.Plugins;

namespace ReactiveUI.Hosting.Extensions.PluginLoading.Reactive.Fixture;
#else
using ReactiveUI.Hosting.Extensions.Plugins;

namespace ReactiveUI.Hosting.Extensions.PluginLoading.Fixture;
#endif

/// <summary>Provides an external-path plugin fixture that is intentionally absent from the test host dependency graph.</summary>
public sealed class ExternalPathPlugin : IPlugin
{
    /// <inheritdoc />
    public void ConfigureHost(object hostBuilderContext, IServiceCollection serviceCollection)
    {
    }
}
