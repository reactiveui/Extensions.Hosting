// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using System.ServiceProcess;
using System.Threading;
using Microsoft.Extensions.Hosting;
#if REACTIVE_SHIM
using ReactiveUI.Hosting.Extensions.Reactive.PluginService;
#else
using ReactiveUI.Hosting.Extensions.PluginService;
#endif

namespace ReactiveUI.Hosting.Extensions.PluginService.Platform.Tests;

/// <summary>A service host runtime that records every call and never starts a real host or Windows service.</summary>
internal sealed class RecordingServiceHostRuntime : IServiceHostRuntime, IDisposable
{
    /// <summary>Releases a blocked service run.</summary>
    private readonly ManualResetEventSlim _release = new(false);

    /// <summary>Completes when a service run begins.</summary>
    private readonly TaskCompletionSource _serviceRunEntered = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>Counts service runs.</summary>
    private int _runServiceCalls;

    /// <summary>Counts service stops.</summary>
    private int _stopServiceCalls;

    /// <summary>Gets the hosts passed to <see cref="RunAsync"/>, in call order.</summary>
    public List<IHost> Hosts { get; } = [];

    /// <summary>Gets the cancellation tokens passed to <see cref="RunAsync"/>, in call order.</summary>
    public List<CancellationToken> Tokens { get; } = [];

    /// <summary>Gets how a service run behaves.</summary>
    public ServiceRunBehavior Behavior { get; init; }

    /// <summary>Gets the exception a throwing service run throws.</summary>
    public Exception? RunServiceException { get; init; }

    /// <summary>Gets how many service runs began.</summary>
    public int RunServiceCalls => Volatile.Read(ref _runServiceCalls);

    /// <summary>Gets how many service stops were requested.</summary>
    public int StopServiceCalls => Volatile.Read(ref _stopServiceCalls);

    /// <inheritdoc/>
    public Task RunAsync(IHost host, CancellationToken cancellationToken)
    {
        Hosts.Add(host);
        Tokens.Add(cancellationToken);
        return Task.CompletedTask;
    }

    /// <inheritdoc/>
    public void RunService(ServiceBase service)
    {
        _ = Interlocked.Increment(ref _runServiceCalls);
        _ = _serviceRunEntered.TrySetResult();
        if (Behavior == ServiceRunBehavior.Throw)
        {
            throw RunServiceException!;
        }

        if (Behavior == ServiceRunBehavior.Block)
        {
            _release.Wait();
        }
    }

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void StopService(ServiceBase service) => Interlocked.Increment(ref _stopServiceCalls);

    /// <inheritdoc/>
    public void Dispose()
    {
        _release.Set();
        _release.Dispose();
        foreach (var host in Hosts)
        {
            host.Dispose();
        }
    }

    /// <summary>Waits until a service run has begun.</summary>
    /// <param name="timeout">The longest time to wait.</param>
    /// <returns>A task that completes when the run has begun.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal Task WaitForServiceRunAsync(TimeSpan timeout) => _serviceRunEntered.Task.WaitAsync(timeout);

    /// <summary>Releases a blocked service run.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void ReleaseServiceRun() => _release.Set();
}
