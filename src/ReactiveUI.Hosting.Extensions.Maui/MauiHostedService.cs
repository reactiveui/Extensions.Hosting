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
using ReactiveUI.Hosting.Extensions.Maui.Internals;
using ReactiveUI.Hosting.Extensions.Shared;

namespace ReactiveUI.Hosting.Extensions.Maui;

/// <summary>Provides an implementation of the IHostedService interface to manage the lifecycle of a .NET MAUI application within a generic host environment.</summary>
/// <remarks>This service enables integration of a MAUI application's startup and shutdown with the ASP.NET Core
/// hosting model. It is typically used to coordinate application lifetime events between the MAUI UI thread and the
/// host.</remarks>
[DebuggerDisplay("Running = {_mauiContext.IsRunning}, Lifetime linked = {_mauiContext.IsLifetimeLinked}")]
public class MauiHostedService : IHostedService
{
    /// <summary>Logs when the MAUI application is stopping.</summary>
    private static readonly Action<ILogger, Exception?> LogStoppingMaui =
        LoggerMessage.Define(LogLevel.Debug, new(1, nameof(LogStoppingMaui)), "Stopping MAUI due to application exit.");

    /// <summary>Stores the logger used to record lifecycle events.</summary>
    private readonly ILogger<MauiHostedService> _logger;

    /// <summary>Stores the MAUI UI-thread starter.</summary>
    private readonly IUiThreadStarter _mauiThreadStarter;

    /// <summary>Stores the context for the MAUI application.</summary>
    private readonly IMauiContext _mauiContext;

    /// <summary>Initializes a new instance of the <see cref="MauiHostedService"/> class.</summary>
    /// <param name="logger">The logger used to record diagnostic messages and operational events for the hosted service.</param>
    /// <param name="mauiThread">The thread responsible for running the MAUI application's UI loop.</param>
    /// <param name="mauiContext">The context that provides access to the MAUI application's services and dispatcher.</param>
    public MauiHostedService(ILogger<MauiHostedService> logger, MauiThread mauiThread, IMauiContext mauiContext)
        : this(logger, (IUiThreadStarter)mauiThread, mauiContext)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="MauiHostedService"/> class with a composed UI-thread starter.</summary>
    /// <param name="logger">The logger used to record diagnostic messages and operational events for the hosted service.</param>
    /// <param name="mauiThreadStarter">The component that starts the MAUI UI thread.</param>
    /// <param name="mauiContext">The context that provides access to the MAUI application's services and dispatcher.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="logger"/> or <paramref name="mauiThreadStarter"/> or <paramref name="mauiContext"/> is null.</exception>
    internal MauiHostedService(ILogger<MauiHostedService> logger, IUiThreadStarter mauiThreadStarter, IMauiContext mauiContext)
    {
        ArgumentExceptionHelper.ThrowIfNull(logger);
        _logger = logger;
        ArgumentExceptionHelper.ThrowIfNull(mauiThreadStarter);
        _mauiThreadStarter = mauiThreadStarter;
        ArgumentExceptionHelper.ThrowIfNull(mauiContext);
        _mauiContext = mauiContext;
    }

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Task StartAsync(CancellationToken cancellationToken) =>
        UiThreadStart.StartUnlessCancelled(_mauiThreadStarter, cancellationToken);

    /// <inheritdoc />
    public Task StopAsync(CancellationToken cancellationToken)
    {
        if (!_mauiContext.IsRunning)
        {
            return Task.CompletedTask;
        }

        if (cancellationToken.IsCancellationRequested)
        {
            return Task.FromCanceled(cancellationToken);
        }

        LogStoppingMaui(_logger, null);

        // MAUI's own DispatchAsync ignores a rejected Dispatch and never completes, so the shutdown is queued with Dispatch directly.
        return _mauiContext.Dispatcher is { } dispatcher
            ? UiShutdownRequest<IMauiContext>.QueueAsync(
                dispatcher.Dispatch,
                _mauiContext,
                static context => context.MauiApplication?.Quit(),
                "The MAUI dispatcher rejected the shutdown callback.",
                cancellationToken)
            : Task.FromException(new InvalidOperationException("The MAUI dispatcher is unavailable."));
    }
}
