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

/// <summary>Provides a base implementation for plugins that register two hosted services with a dependency injection container.</summary>
/// <typeparam name="T1">The type of the first hosted service to register. Must implement <see cref="IHostedService"/>.</typeparam>
/// <typeparam name="T2">The type of the second hosted service to register. Must implement <see cref="IHostedService"/>.</typeparam>
/// <remarks>This class is intended to be used as a base for plugins that require multiple hosted services to be
/// added to the application's service collection. Both type parameters must be reference types implementing <see
/// cref="IHostedService"/>.</remarks>
public class PluginBase<T1, T2> : IPlugin
    where T1 : class, IHostedService
    where T2 : class, IHostedService
{
    /// <inheritdoc />
    public virtual void ConfigureHost(object hostBuilderContext, IServiceCollection serviceCollection) =>
        _ = serviceCollection.AddHostedService<T1>().AddHostedService<T2>();
}
