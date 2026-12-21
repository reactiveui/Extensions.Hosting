// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Threading;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using ReactiveUI.Hosting.Extensions.Wpf;
using ReactiveUI.Hosting.Extensions.Wpf.Internals;

namespace ReactiveUI.Hosting.Extensions.Wpf.MultipleShellCoverage.Tests;

/// <summary>Verifies the hosted WPF multiple-shell lifecycle in an isolated executable process.</summary>
[NotInParallel]
public sealed class MultipleShellLifecycleCoverageTests
{
    /// <summary>Gets the maximum duration allowed for WPF application startup and shutdown.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(15);

    /// <summary>Verifies two registered shell windows are shown during application startup.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task StartAsync_MultipleShellsRunsApplicationAndShowsShellWindows()
    {
        var builder = Host.CreateApplicationBuilder();
        _ = builder.ConfigureWpf(static wpfBuilder =>
        {
            _ = wpfBuilder.UseApplication(typeof(MultipleShellApplication));
            _ = wpfBuilder.UseWindow(typeof(FirstShellWindow));
            _ = wpfBuilder.UseWindow(typeof(SecondShellWindow));
        });
        using var host = builder.Build();

        try
        {
            await host.StartAsync().WaitAsync(Timeout);
            var dispatcher = await MultipleShellApplication.Started.Task.WaitAsync(Timeout);
            var context = host.Services.GetRequiredService<IWpfContext>();
            var firstShell = host.Services.GetRequiredService<FirstShellWindow>();
            var secondShell = host.Services.GetRequiredService<SecondShellWindow>();
            var shellsAreVisible = await context.Dispatcher.InvokeAsync(
                () => firstShell.IsVisible && secondShell.IsVisible);

            await Assert.That(context.WpfApplication).IsTypeOf<MultipleShellApplication>();
            await Assert.That(context.Dispatcher).IsSameReferenceAs(dispatcher);
            await Assert.That(shellsAreVisible).IsTrue();

            using var runningThread = new ExposedWpfThread(host.Services);
            runningThread.RunUiThreadStart();

            await Assert.That(await StartShowsWindowAsync(context, firstShell, firstShell)).IsTrue();
            await context.Dispatcher.InvokeAsync(() => context.WpfApplication!.MainWindow = secondShell);
            await Assert.That(await StartShowsWindowAsync(context, secondShell)).IsTrue();
            await Assert.That(await StopWithoutApplicationKeepsWindowOpenAsync(context, runningThread, secondShell)).IsTrue();
            await Assert.That(DispatcherWithoutApplication(context)).IsNull();
        }
        finally
        {
            await host.StopAsync().WaitAsync(Timeout);
        }
    }

    /// <summary>Hides a window, then runs the WPF thread start against the running application with the given shells.</summary>
    /// <param name="context">The context of the running application.</param>
    /// <param name="window">The window the start must show.</param>
    /// <param name="shells">The registered shells; none makes the start show the main window.</param>
    /// <returns><see langword="true"/> when the start showed the hidden window.</returns>
    private static async Task<bool> StartShowsWindowAsync(IWpfContext context, Window window, params IWpfShell[] shells)
    {
        var services = new ServiceCollection();
        _ = services.AddSingleton(context);
        foreach (var shell in shells)
        {
            _ = services.AddSingleton(shell);
        }

        await using var provider = services.BuildServiceProvider();
        await context.Dispatcher.InvokeAsync(window.Hide);
        using var thread = new ExposedWpfThread(provider);
        thread.RunUiThreadStart();
        return await context.Dispatcher.InvokeAsync(() => window.IsVisible);
    }

    /// <summary>Stops a hosted service whose running context has a dispatcher but no application.</summary>
    /// <param name="context">The context of the running application.</param>
    /// <param name="thread">The WPF thread passed to the hosted service.</param>
    /// <param name="window">A visible window of the running application.</param>
    /// <returns><see langword="true"/> when the running application kept its window open.</returns>
    private static async Task<bool> StopWithoutApplicationKeepsWindowOpenAsync(IWpfContext context, WpfThread thread, Window window)
    {
        var dispatcherOnly = new DispatcherOnlyWpfContext(context.Dispatcher) { IsRunning = true };
        var service = new WpfHostedService(NullLogger<WpfHostedService>.Instance, thread, dispatcherOnly);
        await service.StopAsync(CancellationToken.None).WaitAsync(Timeout);
        return await context.Dispatcher.InvokeAsync(() => window.IsVisible);
    }

    /// <summary>Reads the dispatcher while the context has no application, then restores the application.</summary>
    /// <param name="context">The context of the running application.</param>
    /// <returns>The dispatcher the context returned without an application.</returns>
    private static Dispatcher? DispatcherWithoutApplication(IWpfContext context)
    {
        var application = context.WpfApplication;
        context.WpfApplication = null;
        var dispatcher = context.Dispatcher;
        context.WpfApplication = application;
        return dispatcher;
    }

    /// <summary>Exposes the protected WPF thread start implementation for a running-dispatcher harness.</summary>
    public sealed class ExposedWpfThread : WpfThread
    {
        /// <summary>Initializes a new instance of the <see cref="ExposedWpfThread"/> class.</summary>
        /// <param name="serviceProvider">The service provider used by the WPF thread.</param>
        public ExposedWpfThread(IServiceProvider serviceProvider)
            : base(serviceProvider)
        {
        }

        /// <summary>Runs the protected WPF UI-thread start implementation.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void RunUiThreadStart() => UiThreadStart();
    }

    /// <summary>Provides a running context that has a dispatcher but no application.</summary>
    /// <param name="dispatcher">The dispatcher to return.</param>
    private sealed class DispatcherOnlyWpfContext(Dispatcher dispatcher) : IWpfContext
    {
        /// <inheritdoc />
        public ShutdownMode ShutdownMode { get; set; } = ShutdownMode.OnLastWindowClose;

        /// <inheritdoc />
        public Application? WpfApplication { get; set; }

        /// <inheritdoc />
        public Dispatcher Dispatcher { get; } = dispatcher;

        /// <inheritdoc />
        public bool IsLifetimeLinked { get; set; }

        /// <inheritdoc />
        public bool IsRunning { get; set; }
    }
}
