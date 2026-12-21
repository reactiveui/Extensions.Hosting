// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using System.ServiceProcess;
using Microsoft.Extensions.Hosting;

#if REACTIVE_SHIM
namespace ReactiveUI.Hosting.Extensions.Reactive.PluginService;
#else
namespace ReactiveUI.Hosting.Extensions.PluginService;
#endif

/// <summary>Provides the production implementation of <see cref="IServiceHostRuntime"/>.</summary>
internal sealed class ServiceHostRuntime : IServiceHostRuntime
{
    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Task RunAsync(IHost host, CancellationToken cancellationToken) => host.RunAsync(cancellationToken);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void RunService(ServiceBase service) => ServiceBase.Run(service);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void StopService(ServiceBase service) => service.Stop();
}
