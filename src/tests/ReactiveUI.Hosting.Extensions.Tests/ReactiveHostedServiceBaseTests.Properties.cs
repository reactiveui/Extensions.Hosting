// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ReactiveUI.Hosting.Extensions.Reactive.Plugins;

namespace ReactiveUI.Hosting.Extensions.Tests;

/// <summary>Property tests for <see cref="HostedServiceBase{T}"/>.</summary>
public partial class ReactiveHostedServiceBaseTests
{
    /// <summary>The event id of the started log message.</summary>
    private const int StartedLogId = 1;

    /// <summary>The event id of the stopping log message.</summary>
    private const int StoppingLogId = 2;

    /// <summary>The event id of the stopped log message.</summary>
    private const int StoppedLogId = 3;

    /// <summary>The event id of the start failure log message.</summary>
    private const int StartFailedLogId = 4;

    /// <summary>The number of event ids, including the unused zero.</summary>
    private const int LogIdCount = 5;

    /// <summary>The number of model counters.</summary>
    private const int CounterCount = 6;

    /// <summary>The counter of OnStarted calls.</summary>
    private const int StartedCallsCounter = 0;

    /// <summary>The counter of OnStopping calls.</summary>
    private const int StoppingCallsCounter = 1;

    /// <summary>The counter of OnStopped calls.</summary>
    private const int StoppedCallsCounter = 2;

    /// <summary>The counter of cleanup items added.</summary>
    private const int AddedCounter = 3;

    /// <summary>The counter of cleanup items disposed.</summary>
    private const int DisposedCounter = 4;

    /// <summary>The counter of cleanup items still held.</summary>
    private const int HeldCounter = 5;

    /// <summary>The number of model flags.</summary>
    private const int FlagCount = 3;

    /// <summary>The flag that says the cleanup collection is disposed.</summary>
    private const int CleanupDisposedFlag = 0;

    /// <summary>The flag that says the dispose flag was set.</summary>
    private const int DisposeFlagFlag = 1;

    /// <summary>The flag that says OnStarted throws.</summary>
    private const int ThrowOnStartedFlag = 2;

    /// <summary>The number of lifetime events.</summary>
    private const int LifetimeEventCount = 3;

    /// <summary>The index of the started lifetime event.</summary>
    private const int StartedEvent = 0;

    /// <summary>The index of the stopping lifetime event.</summary>
    private const int StoppingEvent = 1;

    /// <summary>The index of the stopped lifetime event.</summary>
    private const int StoppedEvent = 2;

    /// <summary>Compares the observable state of the service with the model.</summary>
    private static readonly Func<HostedProbe, HostedModel, bool> _statesMatch = static (probe, model) =>
    {
        if (probe.StartedCalls != model.StartedCalls
            || probe.StoppingCalls != model.StoppingCalls
            || probe.StoppedCalls != model.StoppedCalls
            || probe.IsDisposed != model.CleanupDisposed
            || probe.Disposables.Count != model.Added
            || probe.TotalDisposals != model.Disposed)
        {
            return false;
        }

        for (var id = 0; id < LogIdCount; id++)
        {
            if (probe.CountingLogger.Counts[id] != model.LogCounts[id])
            {
                return false;
            }
        }

        foreach (var disposable in probe.Disposables)
        {
            if (disposable.Disposals > 1)
            {
                return false;
            }
        }

        return true;
    };

    /// <summary>Verifies that lifetime callbacks, disposal and cleanup items follow a model for any operation order.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task HostedServiceBase_AnyOperationSequence_FollowsLifecycleModel() =>
        await Assert.That(static () => Gen.Const(static () => (new HostedProbe(), new HostedModel())).SampleModelBased(
            [
                Gen.Operation<HostedProbe, HostedModel>("StartAsync", static probe => probe.RunStartAsync(), static model => model.Register()),
                Gen.Operation<HostedProbe, HostedModel>("StopAsync", static probe => probe.RunStopAsync(), static _ => { }),
                Gen.Operation<HostedProbe, HostedModel>("Started", static probe => probe.Lifetime.Trigger(StartedEvent), static model => model.Trigger(StartedEvent)),
                Gen.Operation<HostedProbe, HostedModel>("Stopping", static probe => probe.Lifetime.Trigger(StoppingEvent), static model => model.Trigger(StoppingEvent)),
                Gen.Operation<HostedProbe, HostedModel>("Stopped", static probe => probe.Lifetime.Trigger(StoppedEvent), static model => model.Trigger(StoppedEvent)),
                Gen.Operation<HostedProbe, HostedModel>("Dispose", static probe => probe.Dispose(), static model => model.DisposeService()),
                Gen.Operation<HostedProbe, HostedModel>("DisposeUnmanaged", static probe => probe.DisposeUnmanaged(), static model => model.DisposeUnmanaged()),
                Gen.Operation<HostedProbe, HostedModel>("AddCleanup", static probe => probe.AddCleanup(), static model => model.AddCleanup()),
                Gen.Operation<HostedProbe, HostedModel>("ToggleThrowOnStarted", static probe => probe.ToggleThrowOnStarted(), static model => model.ToggleThrowOnStarted()),
            ],
            equal: _statesMatch)).ThrowsNothing();

    /// <summary>Verifies that a disposable added to the cleanup collection before the application starts is disposed when it stops.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task CleanUp_ItemAddedBeforeStart_IsDisposedOnceWhenStopping()
    {
        using HostedProbe probe = new();

        probe.AddCleanup();
        probe.RunStartAsync();
        probe.Lifetime.Trigger(StartedEvent);
        probe.Lifetime.Trigger(StoppingEvent);

        await Assert.That(probe.TotalDisposals).IsEqualTo(1);
        await Assert.That(probe.IsDisposed).IsTrue();
    }

    /// <summary>Verifies that the logger passed to the constructor is the one exposed.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task Logger_AnyLogger_IsTheConstructorLogger() =>
        await Assert.That(static () => Gen.Const(static () => new HostedProbe()).Sample(static probe =>
            ReferenceEquals(((HostedServiceBase<HostedProbe>)probe).Logger, probe.CountingLogger) && !probe.IsDisposed && probe.CleanUp is not null)).ThrowsNothing();

    /// <summary>A hosted service that counts callbacks and tracks cleanup disposables.</summary>
    private sealed class HostedProbe : HostedServiceBase<HostedProbe>
    {
        /// <summary>Initializes a new instance of the <see cref="HostedProbe"/> class.</summary>
        public HostedProbe()
            : this(new CountingLogger(), new ControllableLifetime())
        {
        }

        /// <summary>Initializes a new instance of the <see cref="HostedProbe"/> class.</summary>
        /// <param name="logger">The counting logger.</param>
        /// <param name="lifetime">The controllable lifetime.</param>
        private HostedProbe(CountingLogger logger, ControllableLifetime lifetime)
            : base(logger, lifetime)
        {
            CountingLogger = logger;
            Lifetime = lifetime;
        }

        /// <summary>Gets the counting logger.</summary>
        public CountingLogger CountingLogger { get; }

        /// <summary>Gets the controllable lifetime.</summary>
        public ControllableLifetime Lifetime { get; }

        /// <summary>Gets the disposables added to the cleanup collection.</summary>
        public List<CountingDisposable> Disposables { get; } = [];

        /// <summary>Gets the number of OnStarted calls.</summary>
        public int StartedCalls { get; private set; }

        /// <summary>Gets the number of OnStopping calls.</summary>
        public int StoppingCalls { get; private set; }

        /// <summary>Gets the number of OnStopped calls.</summary>
        public int StoppedCalls { get; private set; }

        /// <summary>Gets a value indicating whether OnStarted throws.</summary>
        public bool ThrowOnStarted { get; private set; }

        /// <summary>Gets the total number of times added disposables were disposed.</summary>
        public int TotalDisposals
        {
            get
            {
                var total = 0;
                foreach (var disposable in Disposables)
                {
                    total += disposable.Disposals;
                }

                return total;
            }
        }

        /// <summary>Flips whether OnStarted throws.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void ToggleThrowOnStarted() => ThrowOnStarted = !ThrowOnStarted;

        /// <summary>Starts the service and checks it completes synchronously.</summary>
        /// <exception cref="InvalidOperationException">Thrown when StartAsync does not complete synchronously.</exception>
        public void RunStartAsync()
        {
            if (!StartAsync(CancellationToken.None).IsCompletedSuccessfully)
            {
                throw new InvalidOperationException("StartAsync did not complete synchronously.");
            }
        }

        /// <summary>Stops the service and checks it completes synchronously.</summary>
        /// <exception cref="InvalidOperationException">Thrown when StopAsync does not complete synchronously.</exception>
        public void RunStopAsync()
        {
            if (!StopAsync(CancellationToken.None).IsCompletedSuccessfully)
            {
                throw new InvalidOperationException("StopAsync did not complete synchronously.");
            }
        }

        /// <summary>Adds a counting disposable to the cleanup collection.</summary>
        public void AddCleanup()
        {
            CountingDisposable disposable = new();
            Disposables.Add(disposable);
            CleanUp.Add(disposable);
        }

        /// <summary>Calls the protected dispose method without disposing managed resources.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void DisposeUnmanaged() => Dispose(disposing: false);

        /// <inheritdoc />
        /// <exception cref="InvalidOperationException">Thrown when the probe is set to fail.</exception>
        public override Task OnStarted()
        {
            StartedCalls++;
            return ThrowOnStarted ? throw new InvalidOperationException("OnStarted failed.") : Task.CompletedTask;
        }

        /// <inheritdoc />
        public override void OnStopping()
        {
            StoppingCalls++;
            base.OnStopping();
        }

        /// <inheritdoc />
        public override void OnStopped()
        {
            StoppedCalls++;
            base.OnStopped();
        }
    }

    /// <summary>A disposable that counts how often it is disposed.</summary>
    private sealed class CountingDisposable : IDisposable
    {
        /// <summary>Gets the number of times the disposable was disposed.</summary>
        public int Disposals { get; private set; }

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Dispose() => Disposals++;
    }

    /// <summary>A logger that counts messages by event id.</summary>
    private sealed class CountingLogger : ILogger<HostedProbe>
    {
        /// <summary>Gets the message counts by event id.</summary>
        public int[] Counts { get; } = new int[LogIdCount];

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsEnabled(LogLevel logLevel) => true;

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
            Counts[eventId.Id]++;
    }

    /// <summary>A host lifetime whose events are fired by the test.</summary>
    private sealed class ControllableLifetime : IHostApplicationLifetime, IDisposable
    {
        /// <summary>Stores the token sources in lifetime event order.</summary>
        private readonly CancellationTokenSource[] _sources = [new(), new(), new()];

        /// <inheritdoc />
        public CancellationToken ApplicationStarted => _sources[StartedEvent].Token;

        /// <inheritdoc />
        public CancellationToken ApplicationStopping => _sources[StoppingEvent].Token;

        /// <inheritdoc />
        public CancellationToken ApplicationStopped => _sources[StoppedEvent].Token;

        /// <summary>Fires a lifetime event, which does nothing when it has already fired.</summary>
        /// <param name="lifetimeEvent">The lifetime event.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Trigger(int lifetimeEvent) => _sources[lifetimeEvent].Cancel();

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void StopApplication() => Trigger(StoppingEvent);

        /// <inheritdoc />
        public void Dispose()
        {
            foreach (var source in _sources)
            {
                source.Dispose();
            }
        }
    }

    /// <summary>Models the lifecycle of a hosted service.</summary>
    private sealed record HostedModel
    {
        /// <summary>Gets the number of callbacks registered for each lifetime event.</summary>
        public int[] Registrations { get; } = new int[LifetimeEventCount];

        /// <summary>Gets a value for each lifetime event that says whether it has fired.</summary>
        public bool[] Fired { get; } = new bool[LifetimeEventCount];

        /// <summary>Gets the expected log counts by event id.</summary>
        public int[] LogCounts { get; } = new int[LogIdCount];

        /// <summary>Gets the model counters, indexed by the counter constants.</summary>
        public int[] Counters { get; } = new int[CounterCount];

        /// <summary>Gets the model flags, indexed by the flag constants.</summary>
        public bool[] Flags { get; } = new bool[FlagCount];

        /// <summary>Gets the expected number of OnStarted calls.</summary>
        public int StartedCalls => Counters[StartedCallsCounter];

        /// <summary>Gets the expected number of OnStopping calls.</summary>
        public int StoppingCalls => Counters[StoppingCallsCounter];

        /// <summary>Gets the expected number of OnStopped calls.</summary>
        public int StoppedCalls => Counters[StoppedCallsCounter];

        /// <summary>Gets a value indicating whether the current cleanup collection is disposed.</summary>
        public bool CleanupDisposed => Flags[CleanupDisposedFlag];

        /// <summary>Gets the number of cleanup items added.</summary>
        public int Added => Counters[AddedCounter];

        /// <summary>Gets the number of cleanup items disposed.</summary>
        public int Disposed => Counters[DisposedCounter];

        /// <summary>Registers the three lifetime callbacks, running any that have already fired.</summary>
        public void Register()
        {
            for (var lifetimeEvent = 0; lifetimeEvent < LifetimeEventCount; lifetimeEvent++)
            {
                Registrations[lifetimeEvent]++;
                if (Fired[lifetimeEvent])
                {
                    Apply(lifetimeEvent);
                }
            }
        }

        /// <summary>Fires a lifetime event once and runs every callback registered for it.</summary>
        /// <param name="lifetimeEvent">The lifetime event.</param>
        public void Trigger(int lifetimeEvent)
        {
            if (Fired[lifetimeEvent])
            {
                return;
            }

            Fired[lifetimeEvent] = true;
            for (var registration = 0; registration < Registrations[lifetimeEvent]; registration++)
            {
                Apply(lifetimeEvent);
            }
        }

        /// <summary>Models Dispose.</summary>
        public void DisposeService()
        {
            if (Flags[DisposeFlagFlag])
            {
                return;
            }

            Flags[DisposeFlagFlag] = true;
            DisposeCleanup();
        }

        /// <summary>Models Dispose without managed disposal.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void DisposeUnmanaged() => Flags[DisposeFlagFlag] = true;

        /// <summary>Flips whether OnStarted throws.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void ToggleThrowOnStarted() => Flags[ThrowOnStartedFlag] = !Flags[ThrowOnStartedFlag];

        /// <summary>Models adding a disposable to the cleanup collection.</summary>
        public void AddCleanup()
        {
            Counters[AddedCounter]++;
            if (Flags[CleanupDisposedFlag])
            {
                Counters[DisposedCounter]++;
                return;
            }

            Counters[HeldCounter]++;
        }

        /// <summary>Applies the effect of one lifetime callback.</summary>
        /// <param name="lifetimeEvent">The lifetime event.</param>
        private void Apply(int lifetimeEvent)
        {
            if (lifetimeEvent == StartedEvent)
            {
                Counters[StartedCallsCounter]++;
                LogCounts[StartedLogId]++;
                Flags[CleanupDisposedFlag] = false;
                if (Flags[ThrowOnStartedFlag])
                {
                    LogCounts[StartFailedLogId]++;
                }

                return;
            }

            if (lifetimeEvent == StoppingEvent)
            {
                Counters[StoppingCallsCounter]++;
                LogCounts[StoppingLogId]++;
                DisposeCleanup();
                return;
            }

            Counters[StoppedCallsCounter]++;
            LogCounts[StoppedLogId]++;
        }

        /// <summary>Disposes every item the cleanup collection holds.</summary>
        private void DisposeCleanup()
        {
            Counters[DisposedCounter] += Counters[HeldCounter];
            Counters[HeldCounter] = 0;
            Flags[CleanupDisposedFlag] = true;
        }
    }
}
