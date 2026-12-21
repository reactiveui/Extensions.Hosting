// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using System.Threading;
using CsCheck;
using Microsoft.Extensions.Hosting;
using ReactiveUI.Hosting.Extensions.PropertyChecks;
#if REACTIVE_SHIM
using ReactiveUI.Hosting.Extensions.Reactive.PluginService;
#else
using ReactiveUI.Hosting.Extensions.PluginService;
#endif

namespace ReactiveUI.Hosting.Extensions.PluginService.Platform.Tests;

/// <summary>Property checks for <see cref="ServiceBaseLifetime"/> over a recorded runtime that never starts a Windows service.</summary>
[NotInParallel]
public sealed class ServiceBaseLifetimeTests
{
    /// <summary>The most stop calls in one sample.</summary>
    private const int MaxStopCalls = 3;

    /// <summary>The number of samples for the asynchronous property.</summary>
    private const int AsyncIterations = 60;

    /// <summary>The longest time to wait for a startup task or a service run.</summary>
    private static readonly TimeSpan WaitLimit = TimeSpan.FromSeconds(10);

    /// <summary>How the service run and its startup go.</summary>
    private enum StartupScenario
    {
        /// <summary>The service control manager starts the service.</summary>
        ServiceStarts = 0,

        /// <summary>The service run throws.</summary>
        ServiceFaults = 1,

        /// <summary>The service run returns without having started.</summary>
        ServiceStopsEarly = 2,

        /// <summary>The startup token is cancelled before the service starts.</summary>
        TokenCancelled = 3,
    }

    /// <summary>Verifies the startup task, the stop requests and the application stop follow the rules for every scenario.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Lifetime_AnyStartupAndStopSequence_FollowsRules()
    {
        var samples = await PropertyRun.HoldsAsync(
            Gen.Select(Gen.Enum<StartupScenario>(), Gen.Int[0, MaxStopCalls], Gen.Bool, Gen.Bool),
            static values => SequenceFollowsRulesAsync(new(values.Item1, values.Item2, values.Item3, values.Item4)),
            threads: 1,
            iterations: AsyncIterations);

        await Assert.That(samples).IsGreaterThan(0);
    }

    /// <summary>Verifies a cancelled startup reports the caller's own token.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WaitForStartAsync_TokenCancelled_ReportsCallersToken()
    {
        using var applicationLifetime = new RecordingHostApplicationLifetime();
        using var runtime = new RecordingServiceHostRuntime { Behavior = ServiceRunBehavior.Block };
        using var lifetime = new ExposedServiceBaseLifetime(applicationLifetime, runtime);
        using var cancellation = new CancellationTokenSource();

        var start = lifetime.WaitForStartAsync(cancellation.Token);
        await cancellation.CancelAsync();
        var exception = await Assert.That(async () => await start.WaitAsync(WaitLimit)).Throws<TaskCanceledException>();
        await runtime.WaitForServiceRunAsync(WaitLimit);
        runtime.ReleaseServiceRun();

        await Assert.That(exception!.CancellationToken).IsEqualTo(cancellation.Token);
    }

    /// <summary>Verifies both constructors reject a missing application lifetime and a missing runtime.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Constructors_AnyMissingArgument_ThrowArgumentNullException()
    {
        var samples = await PropertyRun.HoldsAsync(Gen.Select(Gen.Bool, Gen.Bool), static values => MissingArgumentsThrow(values.Item1, values.Item2));

        await Assert.That(samples).IsGreaterThan(0);
    }

    /// <summary>Runs one scenario against the lifetime and compares with the rules.</summary>
    /// <param name="plan">The scenario and the stop requests to make.</param>
    /// <returns><see langword="true"/> when the outcome follows the rules.</returns>
    private static async Task<bool> SequenceFollowsRulesAsync(LifetimePlan plan)
    {
        using var applicationLifetime = new RecordingHostApplicationLifetime();
        using var runtime = new RecordingServiceHostRuntime
        {
            Behavior = BehaviorOf(plan.Scenario),
            RunServiceException = plan.Scenario == StartupScenario.ServiceFaults ? new NotSupportedException() : null,
        };
        using var lifetime = new ExposedServiceBaseLifetime(applicationLifetime, runtime);
        using var cancellation = new CancellationTokenSource();
        if (plan.Scenario == StartupScenario.TokenCancelled)
        {
            await cancellation.CancelAsync();
        }

        var start = lifetime.WaitForStartAsync(cancellation.Token);
        if (plan.Scenario == StartupScenario.ServiceStarts)
        {
            lifetime.Start([]);
        }

        var startupFailure = await StartupFailureAsync(start);
        await runtime.WaitForServiceRunAsync(WaitLimit);
        await RequestStopsAsync(plan, lifetime, applicationLifetime);
        runtime.ReleaseServiceRun();
        return startupFailure == ExpectedStartupFailure(plan.Scenario)
            && runtime.RunServiceCalls == 1
            && runtime.StopServiceCalls == plan.StopCalls + (plan.TriggerStopping || plan.ControlManagerStop ? 1 : 0)
            && applicationLifetime.StopApplicationCalls == (plan.ControlManagerStop ? 1 : 0);
    }

    /// <summary>Requests the stops the plan describes.</summary>
    /// <param name="plan">The plan.</param>
    /// <param name="lifetime">The lifetime under test.</param>
    /// <param name="applicationLifetime">The application lifetime whose stopping token the plan may cancel.</param>
    /// <returns>A task that completes when every stop request returned.</returns>
    private static async Task RequestStopsAsync(LifetimePlan plan, ExposedServiceBaseLifetime lifetime, RecordingHostApplicationLifetime applicationLifetime)
    {
        for (var i = 0; i < plan.StopCalls; i++)
        {
            await lifetime.StopAsync(CancellationToken.None);
        }

        if (plan.TriggerStopping)
        {
            applicationLifetime.TriggerStopping();
        }

        if (plan.ControlManagerStop)
        {
            lifetime.StopFromServiceControlManager();
        }
    }

    /// <summary>Picks how the recorded service run behaves for a scenario.</summary>
    /// <param name="scenario">The scenario.</param>
    /// <returns>The run behavior.</returns>
    private static ServiceRunBehavior BehaviorOf(StartupScenario scenario) => scenario switch
    {
        StartupScenario.ServiceFaults => ServiceRunBehavior.Throw,
        StartupScenario.ServiceStopsEarly => ServiceRunBehavior.ReturnImmediately,
        _ => ServiceRunBehavior.Block,
    };

    /// <summary>States the exception the startup task must fail with.</summary>
    /// <param name="scenario">The scenario.</param>
    /// <returns>The exception type, or <see langword="null"/> when startup must succeed.</returns>
    private static Type? ExpectedStartupFailure(StartupScenario scenario) => scenario switch
    {
        StartupScenario.ServiceFaults => typeof(NotSupportedException),
        StartupScenario.ServiceStopsEarly => typeof(InvalidOperationException),
        StartupScenario.TokenCancelled => typeof(TaskCanceledException),
        _ => null,
    };

    /// <summary>Waits for the startup task and returns the exception type it failed with.</summary>
    /// <param name="start">The startup task.</param>
    /// <returns>The exception type, or <see langword="null"/> when the task succeeded.</returns>
    private static async Task<Type?> StartupFailureAsync(Task start)
    {
        try
        {
            await start.WaitAsync(WaitLimit);
            return null;
        }
        catch (Exception exception)
        {
            return exception.GetType();
        }
    }

    /// <summary>Checks the constructors for the given missing arguments.</summary>
    /// <param name="missingLifetime">Whether the application lifetime is missing.</param>
    /// <param name="missingRuntime">Whether the runtime is missing.</param>
    /// <returns><see langword="true"/> when the constructors throw for a missing argument and accept a complete set.</returns>
    private static bool MissingArgumentsThrow(bool missingLifetime, bool missingRuntime)
    {
        using var applicationLifetime = new RecordingHostApplicationLifetime();
        using var runtime = new RecordingServiceHostRuntime();
        var lifetimeArgument = missingLifetime ? null : applicationLifetime;
        var runtimeArgument = missingRuntime ? null : runtime;
        var publicFails = ThrownException.TypeOf(() => new ServiceBaseLifetime(lifetimeArgument!).Dispose());
        var internalFails = ThrownException.TypeOf(() => new ServiceBaseLifetime(lifetimeArgument!, runtimeArgument!).Dispose());
        var publicExpected = missingLifetime ? typeof(ArgumentNullException) : null;
        var internalExpected = missingLifetime || missingRuntime ? typeof(ArgumentNullException) : null;
        return publicFails == publicExpected && internalFails == internalExpected;
    }

    /// <summary>One generated startup and stop sequence.</summary>
    /// <param name="Scenario">How the service run and its startup go.</param>
    /// <param name="StopCalls">How many times to call stop directly.</param>
    /// <param name="TriggerStopping">Whether the host's stopping token is cancelled.</param>
    /// <param name="ControlManagerStop">Whether the service control manager stops the service.</param>
    private readonly record struct LifetimePlan(StartupScenario Scenario, int StopCalls, bool TriggerStopping, bool ControlManagerStop);

    /// <summary>Exposes the protected service callbacks and the internal constructor.</summary>
    private sealed class ExposedServiceBaseLifetime : ServiceBaseLifetime
    {
        /// <summary>Initializes a new instance of the <see cref="ExposedServiceBaseLifetime"/> class.</summary>
        /// <param name="applicationLifetime">The application lifetime.</param>
        /// <param name="runtime">The recorded service runtime.</param>
        public ExposedServiceBaseLifetime(IHostApplicationLifetime applicationLifetime, IServiceHostRuntime runtime)
            : base(applicationLifetime, runtime)
        {
        }

        /// <summary>Signals that the service control manager started this service.</summary>
        /// <param name="args">The start arguments.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Start(string[] args) => OnStart(args);

        /// <summary>Signals that the service control manager stopped this service.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void StopFromServiceControlManager() => OnStop();
    }
}
