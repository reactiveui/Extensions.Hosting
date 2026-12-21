// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Dispatching;
using ReactiveUI.Hosting.Extensions.WinUI.Internals;

namespace ReactiveUI.Hosting.Extensions.WinUI;

/// <summary>Provides an implementation of <see cref="IHostedService"/> that manages the lifecycle of a WinUI application within a generic host environment.</summary>
/// <remarks>This service enables integration of a WinUI application with the .NET Generic Host, allowing the
/// application to participate in the host's startup and shutdown processes. It is typically registered as a singleton
/// in the application's dependency injection container.</remarks>
[DebuggerDisplay("Running = {_winUIContext.IsRunning}, Lifetime linked = {_winUIContext.IsLifetimeLinked}")]
public class WinUIHostedService : IHostedService
{
    /// <summary>Logs when the WinUI application is stopping.</summary>
    private static readonly Action<ILogger, Exception?> LogStoppingWinUI =
        LoggerMessage.Define(LogLevel.Debug, new(1, nameof(LogStoppingWinUI)), "Stopping WinUI due to application exit.");

    /// <summary>Stores the logger used to record lifecycle events.</summary>
    private readonly ILogger<WinUIHostedService> _logger;

    /// <summary>Stores the WinUI UI-thread starter.</summary>
    private readonly IUiThreadStarter _winUIThreadStarter;

    /// <summary>Stores the context for the WinUI application.</summary>
    private readonly IWinUIContext _winUIContext;

    /// <summary>Optionally stores a testable callback for scheduling work on the WinUI dispatcher.</summary>
    private readonly Func<Action, bool>? _tryEnqueue;

    /// <summary>Initializes a new instance of the <see cref="WinUIHostedService"/> class.</summary>
    /// <param name="logger">The logger used to record diagnostic messages and operational events for the hosted service.</param>
    /// <param name="winUIThread">The WinUI thread responsible for running the application's UI event loop.</param>
    /// <param name="winUIContext">The context that provides access to the WinUI application's dispatcher and lifecycle management.</param>
    public WinUIHostedService(ILogger<WinUIHostedService> logger, WinUIThread winUIThread, IWinUIContext winUIContext)
        : this(logger, (IUiThreadStarter)winUIThread, winUIContext)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="WinUIHostedService"/> class with a composed UI-thread starter.</summary>
    /// <param name="logger">The logger used to record diagnostic messages and operational events for the hosted service.</param>
    /// <param name="winUIThreadStarter">The component that starts the WinUI UI thread.</param>
    /// <param name="winUIContext">The context that provides access to the WinUI application's dispatcher and lifecycle management.</param>
    internal WinUIHostedService(ILogger<WinUIHostedService> logger, IUiThreadStarter winUIThreadStarter, IWinUIContext winUIContext)
        : this(logger, winUIThreadStarter, winUIContext, null)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="WinUIHostedService"/> class with a composed dispatcher callback.</summary>
    /// <param name="logger">The logger used to record diagnostic messages and operational events for the hosted service.</param>
    /// <param name="winUIThreadStarter">The component that starts the WinUI UI thread.</param>
    /// <param name="winUIContext">The context that provides access to the WinUI application's dispatcher and lifecycle management.</param>
    /// <param name="tryEnqueue">The callback that schedules work on the WinUI dispatcher, or <see langword="null"/> to use the context dispatcher.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="logger"/> or <paramref name="winUIThreadStarter"/> or <paramref name="winUIContext"/> is null.</exception>
    internal WinUIHostedService(ILogger<WinUIHostedService> logger, IUiThreadStarter winUIThreadStarter, IWinUIContext winUIContext, Func<Action, bool>? tryEnqueue)
    {
        ArgumentExceptionHelper.ThrowIfNull(logger);
        _logger = logger;
        ArgumentExceptionHelper.ThrowIfNull(winUIThreadStarter);
        _winUIThreadStarter = winUIThreadStarter;
        ArgumentExceptionHelper.ThrowIfNull(winUIContext);
        _winUIContext = winUIContext;
        _tryEnqueue = tryEnqueue;
    }

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Task StartAsync(CancellationToken cancellationToken) =>
        UiThreadStart.StartUnlessCancelled(_winUIThreadStarter, cancellationToken);

    /// <inheritdoc />
    public async Task StopAsync(CancellationToken cancellationToken)
    {
        if (!_winUIContext.IsRunning)
        {
            return;
        }

        LogStoppingWinUI(_logger, null);
        cancellationToken.ThrowIfCancellationRequested();
        var tryEnqueue = _tryEnqueue ?? CreateTryEnqueue(_winUIContext.Dispatcher)
            ?? throw new InvalidOperationException("The WinUI dispatcher is not available while the application is running.");

        await UiShutdownRequest<IWinUIContext>.QueueAsync(
            tryEnqueue,
            _winUIContext,
            static context => context.WinUIApplication?.Exit(),
            "The WinUI dispatcher rejected the application shutdown callback.",
            cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Adapts the WinUI dispatcher queue to the shared queue-a-callback shape.</summary>
    /// <param name="dispatcher">The WinUI dispatcher queue, or <see langword="null"/> when the application has none.</param>
    /// <returns>A function that queues a callback, or <see langword="null"/> when there is no dispatcher.</returns>
    private static Func<Action, bool>? CreateTryEnqueue(DispatcherQueue? dispatcher) =>
        dispatcher is null ? null : callback => dispatcher.TryEnqueue(new(callback));
}
