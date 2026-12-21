// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using System.Threading;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Dispatching;
using ReactiveUI.Hosting.Extensions.Maui;
using ReactiveUI.Hosting.Extensions.Maui.Internals;
using ReactiveUI.Hosting.Extensions.Shared;
using ReactiveUI.Hosting.Extensions.UiThreadStarters;

namespace ReactiveUI.Hosting.Extensions.Maui.Platform.Tests;

/// <summary>Tests MAUI hosted-service orchestration without a device UI loop.</summary>
public partial class MauiHostedServiceTests
{
    /// <summary>Verifies that starting a non-cancelled host starts its composed UI-thread starter.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task StartAsync_WhenNotCancelled_StartsComposedThreadStarter()
    {
        var starts = 0;
        var service = new MauiHostedService(
            NullLogger<MauiHostedService>.Instance,
            new ActionUiThreadStarter(() => starts++),
            new TestMauiContext());

        await service.StartAsync(CancellationToken.None);

        await Assert.That(starts).IsEqualTo(1);
    }

    /// <summary>Verifies that starting a cancelled host does not start its composed UI-thread starter.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task StartAsync_WhenCancelled_DoesNotStartComposedThreadStarter()
    {
        var starts = 0;
        var service = new MauiHostedService(
            NullLogger<MauiHostedService>.Instance,
            new ActionUiThreadStarter(() => starts++),
            new TestMauiContext());
        using var cancellationTokenSource = new CancellationTokenSource();
        await cancellationTokenSource.CancelAsync();

        await service.StartAsync(cancellationTokenSource.Token);

        await Assert.That(starts).IsEqualTo(0);
    }

    /// <summary>Verifies that stopping an inactive host completes without requesting UI shutdown.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task StopAsync_WhenNotRunning_Completes()
    {
        var service = new MauiHostedService(
            NullLogger<MauiHostedService>.Instance,
            new ActionUiThreadStarter(static () => { }),
            new TestMauiContext());

        var completed = false;
        await service.StopAsync(CancellationToken.None);
        completed = true;

        await Assert.That(completed).IsTrue();
    }

    /// <summary>Verifies that stopping a running host without a dispatcher fails immediately.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task StopAsync_WhenRunningWithoutDispatcher_ThrowsInvalidOperationException()
    {
        var service = CreateRunningService(new());

        await Assert.That(() => service.StopAsync(CancellationToken.None)).Throws<InvalidOperationException>();
    }

    /// <summary>Verifies that an already-cancelled stop request does not dispatch a UI shutdown callback.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task StopAsync_WhenCancelledBeforeDispatch_DoesNotDispatch()
    {
        var dispatchCount = 0;
        using var cancellationTokenSource = new CancellationTokenSource();
        await cancellationTokenSource.CancelAsync();
        var service = CreateRunningService(new(), callback =>
        {
            dispatchCount++;
            callback();
            return true;
        });

        await Assert.That(() => service.StopAsync(cancellationTokenSource.Token)).Throws<OperationCanceledException>();
        await Assert.That(dispatchCount).IsEqualTo(0);
    }

    /// <summary>Verifies that a dispatcher which rejects the shutdown callback fails immediately.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task StopAsync_WhenDispatcherRejectsCallback_ThrowsInvalidOperationException()
    {
        var service = CreateRunningService(new(), static _ => false);

        await Assert.That(() => service.StopAsync(CancellationToken.None)).Throws<InvalidOperationException>();
    }

    /// <summary>Verifies that stopping a running host honours cancellation while its accepted callback remains pending.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task StopAsync_WhenCancelledWhileCallbackIsPending_ThrowsOperationCanceledException()
    {
        Action? callback = null;
        using var cancellationTokenSource = new CancellationTokenSource();
        var service = CreateRunningService(new(), dispatchedCallback =>
        {
            callback = dispatchedCallback;
            return true;
        });

        var stopTask = service.StopAsync(cancellationTokenSource.Token);
        await cancellationTokenSource.CancelAsync();

        await Assert.That(() => stopTask).Throws<OperationCanceledException>();
        await Assert.That(callback is not null).IsTrue();
    }

    /// <summary>Verifies that an accepted dispatcher callback completes application shutdown.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task StopAsync_WhenDispatcherAcceptsCallback_Completes()
    {
        var dispatchCount = 0;
        var service = CreateRunningService(new(), callback =>
        {
            dispatchCount++;
            callback();
            return true;
        });

        await service.StopAsync(CancellationToken.None);

        await Assert.That(dispatchCount).IsEqualTo(1);
    }

    /// <summary>Verifies that an error thrown while quitting on the dispatcher is returned to the caller of <see cref="MauiHostedService.StopAsync"/>.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task StopAsync_WhenQuittingThrows_ReturnsTheError()
    {
        var context = new QuitFailingMauiContext { IsRunning = true, Dispatcher = new TestDispatcher(RunImmediately) };
        var service = new MauiHostedService(NullLogger<MauiHostedService>.Instance, new ActionUiThreadStarter(static () => { }), context);

        await Assert.That(() => service.StopAsync(CancellationToken.None)).Throws<InvalidOperationException>().WithMessage(QuitFailingMauiContext.FailureMessage);
    }

    /// <summary>Verifies that the composed hosted-service constructor validates required dependencies.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task Constructor_WithNullDependencies_ThrowsArgumentNullException()
    {
        var context = new TestMauiContext();
        var starter = new ActionUiThreadStarter(static () => { });

        await Assert.That(() => new MauiHostedService(null!, starter, context)).Throws<ArgumentNullException>();
        await Assert.That(() => new MauiHostedService(NullLogger<MauiHostedService>.Instance, (IUiThreadStarter)null!, context)).Throws<ArgumentNullException>();
        await Assert.That(() => new MauiHostedService(NullLogger<MauiHostedService>.Instance, starter, null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies that the public constructor continues to compose the MAUI thread implementation.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task Constructor_WithMauiThread_ComposesPublicThreadStarter()
    {
        var context = new TestMauiContext();
        var services = new ServiceCollection().AddSingleton<IMauiContext>(context);
        await using var serviceProvider = services.BuildServiceProvider();
        using var mauiThread = new MauiThread(serviceProvider);

        var service = new MauiHostedService(NullLogger<MauiHostedService>.Instance, mauiThread, context);

        await Assert.That(service).IsNotNull();
    }

    /// <summary>Runs a dispatched callback straight away and reports that it was accepted.</summary>
    /// <param name="callback">The dispatched callback.</param>
    /// <returns>Always true.</returns>
    private static bool RunImmediately(Action callback)
    {
        callback();
        return true;
    }

    /// <summary>Creates a hosted service whose context reports an active MAUI application.</summary>
    /// <param name="context">The context to provide to the hosted service.</param>
    /// <param name="dispatch">The callback used to schedule shutdown work.</param>
    /// <returns>A hosted service configured for shutdown testing.</returns>
    private static MauiHostedService CreateRunningService(TestMauiContext context, Func<Action, bool>? dispatch = null)
    {
        context.IsRunning = true;
        context.Dispatcher = dispatch is null ? null : new TestDispatcher(dispatch);
        return new(NullLogger<MauiHostedService>.Instance, new ActionUiThreadStarter(static () => { }), context);
    }

    /// <summary>Provides a dispatcher-free context for lifecycle orchestration tests.</summary>
    private sealed class TestMauiContext : IMauiContext
    {
        /// <inheritdoc />
        public bool IsLifetimeLinked { get; set; }

        /// <inheritdoc />
        public bool IsRunning { get; set; }

        /// <inheritdoc />
        public Application? MauiApplication { get; set; }

        /// <inheritdoc />
        public IDispatcher? Dispatcher { get; set; }
    }

    /// <summary>Provides a running context whose application cannot be read, so quitting it fails.</summary>
    private sealed class QuitFailingMauiContext : IMauiContext
    {
        /// <summary>The message of the error reading the application throws.</summary>
        public const string FailureMessage = "The application is unavailable.";

        /// <inheritdoc />
        public bool IsLifetimeLinked { get; set; }

        /// <inheritdoc />
        public bool IsRunning { get; set; }

        /// <inheritdoc />
        public Application? MauiApplication
        {
            get => throw new InvalidOperationException(FailureMessage);
            set => throw new NotSupportedException();
        }

        /// <inheritdoc />
        public IDispatcher? Dispatcher { get; set; }
    }

    /// <summary>Provides controllable dispatch behavior for hosted-service tests.</summary>
    private sealed class TestDispatcher : IDispatcher
    {
        /// <summary>Stores the configured dispatch behavior.</summary>
        private readonly Func<Action, bool> _dispatch;

        /// <summary>Initializes a new instance of the <see cref="TestDispatcher"/> class.</summary>
        /// <param name="dispatch">The callback used to implement dispatch behavior.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="dispatch"/> is null.</exception>
        public TestDispatcher(Func<Action, bool> dispatch) =>
            _dispatch = dispatch ?? throw new ArgumentNullException(nameof(dispatch));

        /// <inheritdoc />
        public bool IsDispatchRequired => true;

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Dispatch(Action action) =>
            _dispatch(action);

        /// <inheritdoc />
        public bool DispatchDelayed(TimeSpan delay, Action action) =>
            throw new NotSupportedException();

        /// <inheritdoc />
        public IDispatcherTimer CreateTimer() =>
            throw new NotSupportedException();
    }
}
