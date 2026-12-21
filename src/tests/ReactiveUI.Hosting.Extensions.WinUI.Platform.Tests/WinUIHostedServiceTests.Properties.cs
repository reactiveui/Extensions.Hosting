// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using Microsoft.Extensions.Logging.Abstractions;
using ReactiveUI.Hosting.Extensions.PropertyChecks;
using ReactiveUI.Hosting.Extensions.Shared;
using ReactiveUI.Hosting.Extensions.WinUI.Internals;

namespace ReactiveUI.Hosting.Extensions.WinUI.Platform.Tests;

/// <summary>Property checks for <see cref="WinUIHostedService"/>.</summary>
public partial class WinUIHostedServiceTests
{
    /// <summary>The most start calls in one sample.</summary>
    private const int MaxStarts = 3;

    /// <summary>The argument index for a missing context.</summary>
    private const int MissingContext = 2;

    /// <summary>The number of samples for the asynchronous property.</summary>
    private const int AsyncIterations = 100;

    /// <summary>How the dispatcher accepts queued work.</summary>
    private enum EnqueueMode
    {
        /// <summary>No dispatcher and no enqueue delegate exist.</summary>
        Missing = 0,

        /// <summary>The enqueue delegate runs the work.</summary>
        Accepts = 1,

        /// <summary>The enqueue delegate refuses the work.</summary>
        Rejects = 2,
    }

    /// <summary>Verifies start calls the thread starter once per uncancelled call, and stop follows the running, cancellation and dispatcher rules.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task StartAndStop_AnyState_FollowLifecycleRules()
    {
        var samples = await PropertyRun.HoldsAsync(
            Gen.Select(Gen.Int[0, MaxStarts], Gen.Bool, Gen.Bool, Gen.Bool, Gen.Enum<EnqueueMode>()),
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
    /// <param name="values">What to run: how many starts, which tokens are cancelled, whether the context is running, and how the dispatcher accepts work.</param>
    /// <returns><see langword="true"/> when the outcome follows the rules.</returns>
    private static async Task<bool> LifecycleFollowsRulesAsync((int Starts, bool StartCancelled, bool StopCancelled, bool Running, EnqueueMode Enqueue) values)
    {
        var plan = new LifecyclePlan(values.Starts, values.StartCancelled, values.StopCancelled, values.Running, values.Enqueue);
        var starter = new CountingStarter();
        var enqueued = 0;
        var context = new WinUIContext { IsRunning = plan.Running };
        Func<Action, bool>? enqueue = plan.Enqueue == EnqueueMode.Missing
            ? null
            : callback =>
            {
                enqueued++;
                if (plan.Enqueue == EnqueueMode.Accepts)
                {
                    callback();
                }

                return plan.Enqueue == EnqueueMode.Accepts;
            };
        var service = new WinUIHostedService(NullLogger<WinUIHostedService>.Instance, starter, context, enqueue);
        var startToken = Token(plan.StartCancelled);
        for (var i = 0; i < plan.Starts; i++)
        {
            await service.StartAsync(startToken);
        }

        var thrown = await StopThrownAsync(service, Token(plan.StopCancelled));
        return starter.Starts == (plan.StartCancelled ? 0 : plan.Starts)
            && thrown == ExpectedStopFailure(plan)
            && enqueued == ExpectedEnqueues(plan);
    }

    /// <summary>Makes a token that is cancelled or not.</summary>
    /// <param name="cancelled">Whether the token is already cancelled.</param>
    /// <returns>The token.</returns>
    private static CancellationToken Token(bool cancelled) => new(cancelled);

    /// <summary>Stops the service and returns the exact exception type it threw.</summary>
    /// <param name="service">The service to stop.</param>
    /// <param name="token">The stop token.</param>
    /// <returns>The thrown exception type, or <see langword="null"/> when stop completed.</returns>
    private static async Task<Type?> StopThrownAsync(WinUIHostedService service, CancellationToken token)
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

    /// <summary>States the exception stop must throw for a plan.</summary>
    /// <param name="plan">The plan.</param>
    /// <returns>The exception type, or <see langword="null"/> when stop must complete.</returns>
    private static Type? ExpectedStopFailure(LifecyclePlan plan)
    {
        if (!plan.Running)
        {
            return null;
        }

        if (plan.StopCancelled)
        {
            return typeof(OperationCanceledException);
        }

        return plan.Enqueue == EnqueueMode.Accepts ? null : typeof(InvalidOperationException);
    }

    /// <summary>States how many times stop must queue work for a plan.</summary>
    /// <param name="plan">The plan.</param>
    /// <returns>The expected number of enqueue calls.</returns>
    private static int ExpectedEnqueues(LifecyclePlan plan) =>
        plan.Running && !plan.StopCancelled && plan.Enqueue != EnqueueMode.Missing ? 1 : 0;

    /// <summary>Checks the constructors reject the one missing argument.</summary>
    /// <param name="missing">Zero for a missing logger, one for a missing starter, two for a missing context.</param>
    /// <returns><see langword="true"/> when both internal constructors throw.</returns>
    private static bool MissingConstructorArgumentThrows(int missing)
    {
        var logger = missing == 0 ? null : NullLogger<WinUIHostedService>.Instance;
        IUiThreadStarter? starter = missing == 1 ? null : new CountingStarter();
        IWinUIContext? context = missing == MissingContext ? null : new WinUIContext();
        return ThrownException.IsExactly<ArgumentNullException>(() => _ = new WinUIHostedService(logger!, starter!, context!))
            && ThrownException.IsExactly<ArgumentNullException>(() => _ = new WinUIHostedService(logger!, starter!, context!, null));
    }

    /// <summary>Plans one run of the hosted service.</summary>
    /// <param name="Starts">How many times to call start.</param>
    /// <param name="StartCancelled">Whether the start token is cancelled.</param>
    /// <param name="StopCancelled">Whether the stop token is cancelled.</param>
    /// <param name="Running">Whether the context is running.</param>
    /// <param name="Enqueue">How the dispatcher accepts queued work.</param>
    private readonly record struct LifecyclePlan(int Starts, bool StartCancelled, bool StopCancelled, bool Running, EnqueueMode Enqueue);

    /// <summary>A thread starter that counts its starts.</summary>
    private sealed class CountingStarter : IUiThreadStarter
    {
        /// <summary>Gets how many times the starter was started.</summary>
        public int Starts { get; private set; }

        /// <inheritdoc />
        public void Start() => Starts++;
    }
}
