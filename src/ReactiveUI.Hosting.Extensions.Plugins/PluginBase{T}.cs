// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

#if REACTIVE_SHIM
namespace ReactiveUI.Hosting.Extensions.Reactive.Plugins;
#else
namespace ReactiveUI.Hosting.Extensions.Plugins;
#endif

/// <summary>Provides a base implementation for plugins that register a hosted service of the specified type with the application's dependency injection container.</summary>
/// <typeparam name="T">The type of the hosted service to register. Must implement <see cref="IHostedService"/>.</typeparam>
public class PluginBase<T> : IPlugin
    where T : class, IHostedService
{
    /// <inheritdoc />
    public virtual void ConfigureHost(object hostBuilderContext, IServiceCollection serviceCollection) =>
        _ = serviceCollection.AddHostedService<T>();
}
