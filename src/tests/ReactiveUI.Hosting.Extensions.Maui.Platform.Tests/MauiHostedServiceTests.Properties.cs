// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using CsCheck;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Dispatching;
using ReactiveUI.Hosting.Extensions.PropertyChecks;
using ReactiveUI.Hosting.Extensions.Shared;
using ReactiveUI.Hosting.Extensions.UiThreadStarters;

namespace ReactiveUI.Hosting.Extensions.Maui.Platform.Tests;

/// <summary>Property checks for <see cref="MauiHostedService"/>.</summary>
public partial class MauiHostedServiceTests
{
    /// <summary>The most start calls in one sample.</summary>
    private const int MaxStarts = 3;

    /// <summary>The argument index for a missing context.</summary>
    private const int MissingContext = 2;

    /// <summary>The number of samples for the asynchronous property.</summary>
    private const int AsyncIterations = 100;

    /// <summary>How the dispatcher accepts queued work.</summary>
    private enum DispatchMode
    {
        /// <summary>The context has no dispatcher.</summary>
        Missing = 0,

        /// <summary>The dispatcher runs the work.</summary>
        Accepts = 1,

        /// <summary>The dispatcher refuses the work.</summary>
        Rejects = 2,
    }

    /// <summary>Verifies start calls the thread starter once per uncancelled call, and stop follows the running, cancellation and dispatcher rules.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task StartAndStop_AnyState_FollowLifecycleRules()
    {
        var samples = await PropertyRun.HoldsAsync(
            Gen.Select(Gen.Int[0, MaxStarts], Gen.Bool, Gen.Bool, Gen.Bool, Gen.Enum<DispatchMode>()),
            LifecycleFollowsRulesAsync,
            threads: 1,
            iterations: AsyncIterations);

        await Assert.That(samples).IsGreaterThan(0);
    }

    /// <summary>Verifies the constructors reject a missing logger, starter or context.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Constructors_AnyMissingArgument_ThrowArgumentNullException()
    {
        var samples = await PropertyRun.HoldsAsync(Gen.Int[0, MissingContext], MissingConstructorArgumentThrows);

        await Assert.That(samples).IsGreaterThan(0);
    }

    /// <summary>Runs one plan against the hosted service and compares with the rules.</summary>
    /// <param name="values">How many starts, which tokens are cancelled, whether the context is running, and how the dispatcher accepts work.</param>
    /// <returns><see langword="true"/> when the outcome follows the rules.</returns>
    private static async Task<bool> LifecycleFollowsRulesAsync((int Starts, bool StartCancelled, bool StopCancelled, bool Running, DispatchMode Dispatch) values)
    {
        var starts = 0;
        var dispatched = 0;
        var context = new PropertyMauiContext { IsRunning = values.Running };
        if (values.Dispatch != DispatchMode.Missing)
        {
            context.Dispatcher = new PropertyDispatcher(callback =>
            {
                dispatched++;
                if (values.Dispatch == DispatchMode.Accepts)
                {
                    callback();
                }

                return values.Dispatch == DispatchMode.Accepts;
            });
        }

        var service = new MauiHostedService(NullLogger<MauiHostedService>.Instance, new ActionUiThreadStarter(() => starts++), context);
        for (var i = 0; i < values.Starts; i++)
        {
            await service.StartAsync(Token(values.StartCancelled));
        }

        var thrown = await StopThrownAsync(service, Token(values.StopCancelled));
        return starts == (values.StartCancelled ? 0 : values.Starts)
            && MatchesExpectedFailure(thrown, ExpectedStopFailure(values))
            && dispatched == (values.Running && !values.StopCancelled && values.Dispatch != DispatchMode.Missing ? 1 : 0);
    }

    /// <summary>Makes a token that is cancelled or not.</summary>
    /// <param name="cancelled">Whether the token is already cancelled.</param>
    /// <returns>The token.</returns>
    private static CancellationToken Token(bool cancelled) => new(cancelled);

    /// <summary>Stops the service and returns the exact exception type it threw.</summary>
    /// <param name="service">The service to stop.</param>
    /// <param name="token">The stop token.</param>
    /// <returns>The thrown exception type, or <see langword="null"/> when stop completed.</returns>
    private static async Task<Type?> StopThrownAsync(MauiHostedService service, CancellationToken token)
    {
        try
        {
            await service.StopAsync(token);
            return null;
        }
        catch (Exception exception)
        {
            return exception.GetType();
        }
    }

    /// <summary>States the exception stop must throw.</summary>
    /// <param name="values">The plan values.</param>
    /// <returns>The exception type, or <see langword="null"/> when stop must complete.</returns>
    private static Type? ExpectedStopFailure((int Starts, bool StartCancelled, bool StopCancelled, bool Running, DispatchMode Dispatch) values)
    {
        if (!values.Running)
        {
            return null;
        }

        if (values.StopCancelled)
        {
            return typeof(OperationCanceledException);
        }

        return values.Dispatch == DispatchMode.Accepts ? null : typeof(InvalidOperationException);
    }

    /// <summary>Compares a thrown exception type with the expected one.</summary>
    /// <param name="thrown">The exception type stop threw, or <see langword="null"/>.</param>
    /// <param name="expected">The exception type the rules require, or <see langword="null"/>.</param>
    /// <returns><see langword="true"/> when they match.</returns>
    /// <remarks>A cancelled stop returns a cancelled task, which throws <see cref="TaskCanceledException"/>; any <see cref="OperationCanceledException"/> meets the cancellation rule.</remarks>
    private static bool MatchesExpectedFailure(Type? thrown, Type? expected) =>
        expected == typeof(OperationCanceledException)
            ? thrown is not null && expected.IsAssignableFrom(thrown)
            : thrown == expected;

    /// <summary>Checks the constructors reject the one missing argument.</summary>
    /// <param name="missing">Zero for a missing logger, one for a missing starter, two for a missing context.</param>
    /// <returns><see langword="true"/> when the constructor throws.</returns>
    private static bool MissingConstructorArgumentThrows(int missing)
    {
        var logger = missing == 0 ? null : NullLogger<MauiHostedService>.Instance;
        IUiThreadStarter? starter = missing == 1 ? null : new ActionUiThreadStarter(static () => { });
        IMauiContext? context = missing == MissingContext ? null : new PropertyMauiContext();
        return ThrownException.IsExactly<ArgumentNullException>(() => _ = new MauiHostedService(logger!, starter!, context!));
    }

    /// <summary>A context with settable flags and dispatcher.</summary>
    private sealed class PropertyMauiContext : IMauiContext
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

    /// <summary>A dispatcher whose acceptance is decided by a callback.</summary>
    /// <param name="dispatch">The callback that decides whether work is accepted.</param>
    private sealed class PropertyDispatcher(Func<Action, bool> dispatch) : IDispatcher
    {
        /// <inheritdoc />
        public bool IsDispatchRequired => true;

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Dispatch(Action action) => dispatch(action);

        /// <inheritdoc />
        public bool DispatchDelayed(TimeSpan delay, Action action) => throw new NotSupportedException();

        /// <inheritdoc />
        public IDispatcherTimer CreateTimer() => throw new NotSupportedException();
    }
}
