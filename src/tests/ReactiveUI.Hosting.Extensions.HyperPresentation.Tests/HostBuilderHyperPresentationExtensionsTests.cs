// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Threading;
using HyperPresentation.Controls.Hosting;
using HyperPresentation.Windowing.Windows;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using ReactiveUI.Hosting.Extensions.HyperPresentation.Internals;

namespace ReactiveUI.Hosting.Extensions.HyperPresentation.Tests;

/// <summary>Tests running a HyperPresentation window in a generic host.</summary>
public sealed partial class HostBuilderHyperPresentationExtensionsTests
{
    /// <summary>The window title the tests ask for.</summary>
    private const string WindowTitle = "Hosted window";

    /// <summary>The failure a window opener gives in tests that must not open a window.</summary>
    private const string NoWindowMessage = "The window must not open.";

    /// <summary>The longest a host start or stop may take before the test fails.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);

    /// <summary>The window options the tests use.</summary>
    private static readonly UiWindowOptions Options = new(WindowTitle, 320, 240);

    /// <summary>Verifies the window opens on the starting thread, shows the shell, and stops a linked host when it closes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ApplicationBuilder_LinkedLifetime_ClosingWindowStopsHost()
    {
        var platform = new TestPlatformWindow();
        IHyperPresentationContext? context = null;
        UiWindow? windowDuringRun = null;
        var service = new RecordingWindowService(window =>
        {
            windowDuringRun = context!.Window;
            window.Close();
        });
        var builder = Host.CreateApplicationBuilder();
        AddWindowServices(builder.Services, service);
        _ = builder.ConfigureHyperPresentation(_ => new AccessibleWindow(platform, platform), static _ => Options).UseHyperPresentationLifetime();
        using var host = builder.Build();
        context = host.Services.GetRequiredService<IHyperPresentationContext>();
        var lifetime = host.Services.GetRequiredService<IHostApplicationLifetime>();
        using var timeout = new CancellationTokenSource(Timeout);
        var startingThread = Environment.CurrentManagedThreadId;

        await host.StartAsync(timeout.Token);

        await Assert.That(service.Window).IsNotNull();
        await Assert.That(windowDuringRun).IsSameReferenceAs(service.Window);
        await Assert.That(service.ThreadId).IsEqualTo(startingThread);
        await Assert.That(platform.Title).IsEqualTo(WindowTitle);
        await Assert.That(platform.IsShown).IsTrue();
        await Assert.That(platform.IsDisposed).IsTrue();
        await Assert.That(context.Window).IsNull();
        await Assert.That(context.IsRunning).IsFalse();
        await Assert.That(lifetime.ApplicationStopping.IsCancellationRequested).IsTrue();
        await host.StopAsync(timeout.Token);
    }

    /// <summary>Verifies that without the linked lifetime the host keeps running after the window closes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ApplicationBuilder_UnlinkedLifetime_HostKeepsRunning()
    {
        var platform = new TestPlatformWindow();
        var builder = Host.CreateApplicationBuilder();
        AddWindowServices(builder.Services, new(static window => window.Close()));
        _ = builder.ConfigureHyperPresentation(_ => new AccessibleWindow(platform, platform), static _ => Options);
        using var host = builder.Build();
        using var timeout = new CancellationTokenSource(Timeout);

        await host.StartAsync(timeout.Token);

        await Assert.That(host.Services.GetRequiredService<IHostApplicationLifetime>().ApplicationStopping.IsCancellationRequested).IsFalse();
        await Assert.That(platform.IsDisposed).IsTrue();
        await host.StopAsync(timeout.Token);
    }

    /// <summary>Verifies that stopping the host while the window runs closes the window on its own thread.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ApplicationBuilder_HostStops_ClosesRunningWindow()
    {
        var platform = new TestPlatformWindow();
        IHostApplicationLifetime? lifetime = null;
        var builder = Host.CreateApplicationBuilder();
        AddWindowServices(builder.Services, new(_ => lifetime!.StopApplication()));
        _ = builder.ConfigureHyperPresentation(_ => new AccessibleWindow(platform, platform), static _ => Options).UseHyperPresentationLifetime();
        using var host = builder.Build();
        lifetime = host.Services.GetRequiredService<IHostApplicationLifetime>();
        using var timeout = new CancellationTokenSource(Timeout);

        await host.StartAsync(timeout.Token);

        await Assert.That(platform.IsDisposed).IsTrue();
        await Assert.That(host.Services.GetRequiredService<IHyperPresentationContext>().IsRunning).IsFalse();
        await host.StopAsync(timeout.Token);
    }

    /// <summary>Verifies the generic host builder runs the window and stops a linked host when it closes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task HostBuilder_LinkedLifetime_ClosingWindowStopsHost()
    {
        var platform = new TestPlatformWindow();
        var service = new RecordingWindowService(static window => window.Close());
        using var host = new HostBuilder()
            .ConfigureServices(services => AddWindowServices(services, service))
            .ConfigureHyperPresentation(_ => new AccessibleWindow(platform, platform), static _ => Options)
            .UseHyperPresentationLifetime()
            .Build();
        using var timeout = new CancellationTokenSource(Timeout);

        await host.StartAsync(timeout.Token);

        await Assert.That(service.Window).IsNotNull();
        await Assert.That(host.Services.GetRequiredService<IHostApplicationLifetime>().ApplicationStopping.IsCancellationRequested).IsTrue();
        await host.StopAsync(timeout.Token);
    }

    /// <summary>Verifies a host with no shell fails to start, and its context is left not running.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Start_WithoutShell_FailsAndLeavesContextStopped()
    {
        var builder = Host.CreateApplicationBuilder();
        _ = builder.ConfigureHyperPresentation(static _ => throw new InvalidOperationException(NoWindowMessage), static _ => Options);
        using var host = builder.Build();
        using var timeout = new CancellationTokenSource(Timeout);

        await Assert.That(async () => await host.StartAsync(timeout.Token)).Throws<InvalidOperationException>();
        await Assert.That(host.Services.GetRequiredService<IHyperPresentationContext>().IsRunning).IsFalse();
    }

    /// <summary>Verifies the hosted service opens nothing when its start is already cancelled, and its stop does nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task HostedService_CancelledStart_OpensNoWindow()
    {
        var opened = 0;
        var builder = Host.CreateApplicationBuilder();
        _ = builder.ConfigureHyperPresentation(
            _ =>
            {
                opened++;
                throw new InvalidOperationException(NoWindowMessage);
            },
            static _ => Options);
        using var host = builder.Build();
        var service = new HyperPresentationHostedService(host.Services.GetRequiredService<HyperPresentationThread>());

        await service.StartAsync(new(canceled: true));
        await service.StopAsync(CancellationToken.None);

        await Assert.That(opened).IsEqualTo(0);
    }

    /// <summary>Verifies HyperPresentation can only be configured once for a host.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Configure_Twice_Throws()
    {
        var builder = Host.CreateApplicationBuilder();
        _ = builder.ConfigureHyperPresentation(OpenNothing, static _ => Options);
        var hostBuilder = new HostBuilder()
            .ConfigureHyperPresentation(OpenNothing, static _ => Options)
            .ConfigureHyperPresentation(OpenNothing, static _ => Options);

        await Assert.That(() => builder.ConfigureHyperPresentation(OpenNothing, static _ => Options)).Throws<InvalidOperationException>();
        await Assert.That(hostBuilder.Build).Throws<InvalidOperationException>();
    }

    /// <summary>Verifies the lifetime can only be linked once HyperPresentation is configured.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task UseLifetime_BeforeConfigure_Throws()
    {
        var hostBuilder = new HostBuilder().UseHyperPresentationLifetime();

        await Assert.That(static () => Host.CreateApplicationBuilder().UseHyperPresentationLifetime()).Throws<NotSupportedException>();
        await Assert.That(hostBuilder.Build).Throws<NotSupportedException>();
    }

    /// <summary>Verifies every extension rejects a missing builder or delegate.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Extensions_RejectNullArguments()
    {
        var applicationBuilder = Host.CreateApplicationBuilder();
        var hostBuilder = new HostBuilder();

        await Assert.That(static () => HostBuilderHyperPresentationExtensions.ConfigureHyperPresentation((IHostApplicationBuilder)null!, OpenNothing, static _ => Options))
            .Throws<ArgumentNullException>();
        await Assert.That(() => applicationBuilder.ConfigureHyperPresentation(null!, static _ => Options)).Throws<ArgumentNullException>();
        await Assert.That(() => applicationBuilder.ConfigureHyperPresentation(OpenNothing, null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => HostBuilderHyperPresentationExtensions.UseHyperPresentationLifetime((IHostApplicationBuilder)null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => HostBuilderHyperPresentationExtensions.ConfigureHyperPresentation((IHostBuilder)null!, OpenNothing, static _ => Options)).Throws<ArgumentNullException>();
        await Assert.That(() => hostBuilder.ConfigureHyperPresentation(null!, static _ => Options)).Throws<ArgumentNullException>();
        await Assert.That(() => hostBuilder.ConfigureHyperPresentation(OpenNothing, null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => HostBuilderHyperPresentationExtensions.UseHyperPresentationLifetime((IHostBuilder)null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Registers the test shell and a window service.</summary>
    /// <param name="services">The host's services.</param>
    /// <param name="service">The window service.</param>
    private static void AddWindowServices(IServiceCollection services, RecordingWindowService service)
    {
        _ = services.AddSingleton<IHyperPresentationShell, TestShell>();
        _ = services.AddSingleton<IHyperPresentationService>(service);
    }

    /// <summary>A window opener for tests that never start the host.</summary>
    /// <param name="services">The host's services.</param>
    /// <returns>Never returns.</returns>
    /// <exception cref="InvalidOperationException">Always, because these tests never open a window.</exception>
    private static AccessibleWindow OpenNothing(IServiceProvider services) =>
        throw new InvalidOperationException(NoWindowMessage);
}
