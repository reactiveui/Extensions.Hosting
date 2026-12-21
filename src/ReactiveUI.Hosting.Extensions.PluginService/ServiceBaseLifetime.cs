// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.ServiceProcess;
using Microsoft.Extensions.Hosting;

#if REACTIVE_SHIM
namespace ReactiveUI.Hosting.Extensions.Reactive.PluginService;
#else
namespace ReactiveUI.Hosting.Extensions.PluginService;
#endif

/// <summary>Provides an <see cref="IHostLifetime"/> implementation backed by <see cref="ServiceBase"/>.</summary>
/// <seealso cref="ServiceBase" />
/// <seealso cref="IHostLifetime" />
[DebuggerDisplay("Service = {ServiceName,nq}, Start = {_delayStart.Task.Status}")]
public class ServiceBaseLifetime : ServiceBase, IHostLifetime
{
    /// <summary>Stores the delay start value.</summary>
    private readonly TaskCompletionSource<object> _delayStart = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>Stores the operating-system service runtime.</summary>
    private readonly IServiceHostRuntime _runtime;

    /// <summary>Initializes a new instance of the <see cref="ServiceBaseLifetime"/> class.</summary>
    /// <param name="applicationLifetime">The application lifetime.</param>
    public ServiceBaseLifetime(IHostApplicationLifetime applicationLifetime)
        : this(applicationLifetime, ServiceHost.Runtime)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="ServiceBaseLifetime"/> class with a service runtime.</summary>
    /// <param name="applicationLifetime">The application lifetime.</param>
    /// <param name="runtime">The operating-system service runtime.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="applicationLifetime"/> or <paramref name="runtime"/> is null.</exception>
    internal ServiceBaseLifetime(IHostApplicationLifetime applicationLifetime, IServiceHostRuntime runtime)
    {
        ArgumentExceptionHelper.ThrowIfNull(applicationLifetime);
        ApplicationLifetime = applicationLifetime;
        ArgumentExceptionHelper.ThrowIfNull(runtime);
        _runtime = runtime;
    }

    /// <summary>Gets the host application lifetime used to stop the application from service callbacks.</summary>
    private IHostApplicationLifetime ApplicationLifetime { get; }

    /// <summary>Called at the start of <see cref="IHost.StartAsync(CancellationToken)" /> and waits until startup is signaled by an external event.</summary>
    /// <param name="cancellationToken">Used to indicate when stop should no longer be graceful.</param>
    /// <returns>
    /// A <see cref="Task" />.
    /// </returns>
    public Task WaitForStartAsync(CancellationToken cancellationToken)
    {
#if NETFRAMEWORK
        // .NET Framework callbacks do not receive the token, so the state carries it.
        _ = cancellationToken.Register(
            static state =>
            {
                var cancellation = (StartCancellation)state!;
                _ = cancellation.DelayStart.TrySetCanceled(cancellation.Token);
            },
            new StartCancellation(_delayStart, cancellationToken));
#else
        _ = cancellationToken.UnsafeRegister(
            static (state, token) => _ = ((TaskCompletionSource<object>)state!).TrySetCanceled(token),
            _delayStart);
#endif

        // Custom service runtimes can use the host's ambient execution context.
        _ = ApplicationLifetime.ApplicationStopping.Register(
            static state => ((ServiceBaseLifetime)state!).StopService(),
            this,
            useSynchronizationContext: false);

        new Thread(Run).Start(); // Otherwise this would block and prevent IHost.StartAsync from finishing.
        return _delayStart.Task;
    }

    /// <summary>Called from <see cref="IHost.StopAsync(CancellationToken)" /> to indicate that the host is stopping and it's time to shut down.</summary>
    /// <param name="cancellationToken">Used to indicate when stop should no longer be graceful.</param>
    /// <returns>
    /// A <see cref="Task" />.
    /// </returns>
    public Task StopAsync(CancellationToken cancellationToken)
    {
        StopService();
        return Task.CompletedTask;
    }

    /// <summary>
    /// When implemented in a derived class, executes when a Start command is sent to the service by the Service Control
    /// Manager or when the operating system starts. Specifies actions to take when the service starts.
    /// </summary>
    /// <param name="args">Data passed by the start command.</param>
    protected override void OnStart(string[] args)
    {
        _ = _delayStart.TrySetResult(null!);
        base.OnStart(args);
    }

    /// <inheritdoc/>
    protected override void OnStop()
    {
        ApplicationLifetime.StopApplication();
        base.OnStop();
    }

    /// <summary>Runs the service control loop on a background thread.</summary>
    private void Run()
    {
        try
        {
            _runtime.RunService(this); // This blocks until the service is stopped.
            _ = _delayStart.TrySetException(new InvalidOperationException("Stopped without starting"));
        }
        catch (Exception ex)
        {
            _ = _delayStart.TrySetException(ex);
        }
    }

    /// <summary>Requests that the configured runtime stops this service.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void StopService() => _runtime.StopService(this);

#if NETFRAMEWORK
    /// <summary>Holds what the startup cancellation callback needs.</summary>
    /// <param name="DelayStart">The startup task source to cancel.</param>
    /// <param name="Token">The token that cancels startup.</param>
    private sealed record StartCancellation(TaskCompletionSource<object> DelayStart, CancellationToken Token);
#endif
}
