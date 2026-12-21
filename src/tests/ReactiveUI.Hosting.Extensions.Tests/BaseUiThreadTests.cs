// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using ReactiveUI.Hosting.Extensions.UiThread;

namespace ReactiveUI.Hosting.Extensions.Tests;

/// <summary>Property tests for <see cref="BaseUiThread{T}"/>.</summary>
public class BaseUiThreadTests
{
    /// <summary>The model counter for pre-start callbacks.</summary>
    private const int PreCounter = 0;

    /// <summary>The model counter for UI start callbacks.</summary>
    private const int UiCounter = 1;

    /// <summary>The model counter for StopApplication calls.</summary>
    private const int StopCounter = 2;

    /// <summary>The model counter for Start calls that threw an object disposed exception.</summary>
    private const int DisposedStartCounter = 3;

    /// <summary>The model flag that says the context is linked to the host lifetime.</summary>
    private const int LinkedFlag = 2;

    /// <summary>The model flag that says the context is running.</summary>
    private const int RunningFlag = 3;

    /// <summary>The iteration count for sequences, which start real threads.</summary>
    private const int SequenceIterations = 60;

    /// <summary>Generates a probe and its model for a thread mode and a lifetime that may be absent.</summary>
    private static readonly Gen<(UiProbe Probe, UiModel Model)> _initial = Gen.Select(
        Gen.Bool,
        Gen.Bool,
        static (dedicated, hasLifetime) => (UiProbe.Create(dedicated, hasLifetime), new UiModel(hasLifetime)));

    /// <summary>Verifies that Start, Dispose and application exit follow a model for both thread modes and with or without a host lifetime.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task BaseUiThread_AnyOperationSequence_FollowsLifecycleModel() =>
        await Assert.That(static () => _initial.SampleModelBased(
            [
                Gen.Operation<UiProbe, UiModel>(nameof(UiProbe.StartAndWait), static probe => probe.StartAndWait(), static model => model.Start()),
                Gen.Operation<UiProbe, UiModel>(nameof(UiProbe.Dispose), static probe => probe.Dispose(), static model => model.DisposeThread()),
                Gen.Operation<UiProbe, UiModel>(nameof(UiProbe.ExitApplication), static probe => probe.ExitApplication(), static model => model.Exit()),
                Gen.Operation<UiProbe, UiModel>(nameof(UiModel.ToggleLinked), static probe => probe.ToggleLinked(), static model => model.ToggleLinked()),
                Gen.Operation<UiProbe, UiModel>(nameof(UiModel.MarkRunning), static probe => probe.MarkRunning(), static model => model.MarkRunning()),
                Gen.Operation<UiProbe, UiModel>(nameof(UiModel.AnnounceStopping), static probe => probe.AnnounceStopping(), static model => model.AnnounceStopping()),
                Gen.Operation<UiProbe, UiModel>(nameof(UiModel.AnnounceStopped), static probe => probe.AnnounceStopped(), static model => model.AnnounceStopped()),
            ],
            equal: ProbeMatchesModel,
            iter: SequenceIterations)).ThrowsNothing();

    /// <summary>Verifies that a dedicated thread runs the startup callbacks off the caller's thread and a caller-thread start runs them on it.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task Start_AnyThreadMode_RunsCallbacksOnTheChosenThread() =>
        await Assert.That(static () => Gen.Bool.Sample(StartRunsOnChosenThread, iter: SequenceIterations)).ThrowsNothing();

    /// <summary>Verifies that a null service provider and a provider without a UI context are rejected by both constructors.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task Constructor_InvalidProvider_Throws() =>
        await Assert.That(static () => Gen.Select(Gen.Bool, Gen.Bool).Sample(static input => ConstructorRejects(input.Item1, input.Item2))).ThrowsNothing();

    /// <summary>Verifies that the service provider and UI context the constructor resolved are exposed to derived classes.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task Constructor_ValidProvider_ExposesProviderAndContext() =>
        await Assert.That(static () => Gen.Bool.Sample(static dedicated =>
        {
            using var probe = UiProbe.Create(dedicated, hasLifetime: true);
            return ReferenceEquals(probe.ExposedProvider, probe.Provider) && ReferenceEquals(probe.ExposedContext, probe.Context);
        })).ThrowsNothing();

    /// <summary>Starts a probe and checks which thread ran each callback.</summary>
    /// <param name="dedicated">True to use a dedicated UI thread.</param>
    /// <returns>True when the callbacks ran on the expected thread.</returns>
    private static bool StartRunsOnChosenThread(bool dedicated)
    {
        using var probe = UiProbe.Create(dedicated, hasLifetime: false);
        probe.StartAndWait();
        var callerThread = Environment.CurrentManagedThreadId;
        var onCaller = probe.PreThreadId == callerThread && probe.UiThreadId == callerThread;
        var onOther = probe.PreThreadId != callerThread && probe.UiThreadId == probe.PreThreadId;
        return dedicated ? onOther && probe.UiThreadIsBackground : onCaller;
    }

    /// <summary>Builds a probe over a bad provider.</summary>
    /// <param name="useNull">True to pass a null provider; otherwise a provider with no UI context.</param>
    /// <param name="dedicated">True to use the dedicated thread constructor.</param>
    /// <returns>True when the expected exception type is thrown.</returns>
    private static bool ConstructorRejects(bool useNull, bool dedicated)
    {
        using var emptyProvider = new ServiceCollection().BuildServiceProvider();
        IServiceProvider provider = useNull ? null! : emptyProvider;
        try
        {
            _ = new UiProbe(provider, dedicated, null);
        }
        catch (ArgumentNullException)
        {
            return useNull;
        }
        catch (InvalidOperationException)
        {
            return !useNull;
        }

        return false;
    }

    /// <summary>Compares the observable state of a probe with the model.</summary>
    /// <param name="probe">The probe.</param>
    /// <param name="model">The model.</param>
    /// <returns>True when callbacks, stop requests and the running flag agree.</returns>
    private static bool ProbeMatchesModel(UiProbe probe, UiModel model) =>
        probe.PreCalls == model.Counters[PreCounter]
        && probe.UiCalls == model.Counters[UiCounter]
        && probe.StopCalls == model.Counters[StopCounter]
        && probe.DisposedStarts == model.Counters[DisposedStartCounter]
        && probe.Context.IsRunning == model.Flags[RunningFlag]
        && probe.Context.IsLifetimeLinked == model.Flags[LinkedFlag];

    /// <summary>A UI thread that records its callbacks.</summary>
    private sealed class UiProbe : BaseUiThread<BaseUiContext>
    {
        /// <summary>The longest wait for the dedicated thread to run its callbacks.</summary>
        private static readonly TimeSpan _startTimeout = TimeSpan.FromSeconds(10);

        /// <summary>Stores whether the thread runs on a dedicated thread.</summary>
        private readonly bool _dedicated;

        /// <summary>Stores the lifetime, or null when the provider has none.</summary>
        private readonly LifetimeStub? _lifetime;

        /// <summary>Stores whether Start has been requested successfully.</summary>
        private bool _startRequested;

        /// <summary>Stores the number of pre-start callbacks.</summary>
        private int _preCalls;

        /// <summary>Stores the number of UI start callbacks.</summary>
        private int _uiCalls;

        /// <summary>Initializes a new instance of the <see cref="UiProbe"/> class over a provider.</summary>
        /// <param name="provider">The service provider.</param>
        /// <param name="dedicated">True to use a dedicated UI thread.</param>
        /// <param name="lifetime">The lifetime registered in the provider, or null.</param>
        public UiProbe(IServiceProvider provider, bool dedicated, LifetimeStub? lifetime)
            : base(provider, dedicated)
        {
            _dedicated = dedicated;
            _lifetime = lifetime;
            Provider = provider;
            Context = provider.GetRequiredService<BaseUiContext>();
        }

        /// <summary>Gets the provider the thread was created with.</summary>
        public IServiceProvider Provider { get; }

        /// <summary>Gets the context the provider resolves.</summary>
        public BaseUiContext Context { get; }

        /// <summary>Gets the provider the base class exposes.</summary>
        public IServiceProvider ExposedProvider => ServiceProvider;

        /// <summary>Gets the context the base class exposes.</summary>
        public BaseUiContext ExposedContext => UiContext;

        /// <summary>Gets the number of pre-start callbacks.</summary>
        public int PreCalls => Volatile.Read(ref _preCalls);

        /// <summary>Gets the number of UI start callbacks.</summary>
        public int UiCalls => Volatile.Read(ref _uiCalls);

        /// <summary>Gets the number of StopApplication calls.</summary>
        public int StopCalls => _lifetime?.StopApplicationCalls ?? 0;

        /// <summary>Gets the number of Start calls that threw an object disposed exception.</summary>
        public int DisposedStarts { get; private set; }

        /// <summary>Gets the managed thread id the pre-start callback ran on.</summary>
        public int PreThreadId { get; private set; }

        /// <summary>Gets the managed thread id the UI start callback ran on.</summary>
        public int UiThreadId { get; private set; }

        /// <summary>Gets a value indicating whether the UI start callback ran on a background thread.</summary>
        public bool UiThreadIsBackground { get; private set; }

        /// <summary>Builds a probe over a provider that has a context and optionally a lifetime.</summary>
        /// <param name="dedicated">True to use a dedicated UI thread.</param>
        /// <param name="hasLifetime">True to register a host lifetime.</param>
        /// <returns>The probe.</returns>
        public static UiProbe Create(bool dedicated, bool hasLifetime)
        {
            LifetimeStub? lifetime = hasLifetime ? new() : null;
            ServiceCollection services = new();
            _ = services.AddSingleton<BaseUiContext>();
            if (lifetime is not null)
            {
                _ = services.AddSingleton<IHostApplicationLifetime>(lifetime);
            }

            return new(services.BuildServiceProvider(), dedicated, lifetime);
        }

        /// <summary>Calls Start and, for the first request on a dedicated thread, waits for the callbacks to finish.</summary>
        /// <exception cref="InvalidOperationException">Thrown when the dedicated thread does not run in time.</exception>
        public void StartAndWait()
        {
            try
            {
                var first = !_startRequested;
                Start();
                _startRequested = true;
                if (first && _dedicated && !SpinWait.SpinUntil(HasRunUiStart, _startTimeout))
                {
                    throw new InvalidOperationException("The dedicated UI thread did not start.");
                }
            }
            catch (ObjectDisposedException)
            {
                DisposedStarts++;
            }
        }

        /// <summary>Calls the protected application-exit handler.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void ExitApplication() => HandleApplicationExit();

        /// <summary>Flips whether the context is linked to the host lifetime.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void ToggleLinked() => Context.IsLifetimeLinked = !Context.IsLifetimeLinked;

        /// <summary>Marks the context as running.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void MarkRunning() => Context.IsRunning = true;

        /// <summary>Announces that the host is stopping, when there is a lifetime.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void AnnounceStopping() => _lifetime?.AnnounceStopping();

        /// <summary>Announces that the host has stopped, when there is a lifetime.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void AnnounceStopped() => _lifetime?.AnnounceStopped();

        /// <inheritdoc />
        protected override void PreUiThreadStart()
        {
            PreThreadId = Environment.CurrentManagedThreadId;
            _ = Interlocked.Increment(ref _preCalls);
        }

        /// <inheritdoc />
        protected override void UiThreadStart()
        {
            UiThreadId = Environment.CurrentManagedThreadId;
            UiThreadIsBackground = Thread.CurrentThread.IsBackground;
            _ = Interlocked.Increment(ref _uiCalls);
        }

        /// <summary>Checks whether the UI start callback has run.</summary>
        /// <returns>True once the callback has run.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private bool HasRunUiStart() => UiCalls > 0;
    }

    /// <summary>A host lifetime that counts stop requests.</summary>
    private sealed class LifetimeStub : IHostApplicationLifetime
    {
        /// <summary>Stores whether stopping has been announced.</summary>
        private bool _stopping;

        /// <summary>Stores whether stopped has been announced.</summary>
        private bool _stopped;

        /// <inheritdoc />
        public CancellationToken ApplicationStarted => CancellationToken.None;

        /// <inheritdoc />
        public CancellationToken ApplicationStopping => new(_stopping);

        /// <inheritdoc />
        public CancellationToken ApplicationStopped => new(_stopped);

        /// <summary>Gets the number of StopApplication calls.</summary>
        public int StopApplicationCalls { get; private set; }

        /// <summary>Announces that the host is stopping.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void AnnounceStopping() => _stopping = true;

        /// <summary>Announces that the host has stopped.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void AnnounceStopped() => _stopped = true;

        /// <inheritdoc />
        public void StopApplication()
        {
            StopApplicationCalls++;
            _stopping = true;
        }
    }

    /// <summary>Models the lifecycle of a UI thread.</summary>
    private sealed record UiModel
    {
        /// <summary>The number of model counters.</summary>
        private const int CounterCount = 4;

        /// <summary>The model flag that says a start was requested.</summary>
        private const int StartedFlag = 0;

        /// <summary>The model flag that says the thread was disposed.</summary>
        private const int DisposedFlag = 1;

        /// <summary>The model flag that says the host is stopping.</summary>
        private const int StoppingFlag = 4;

        /// <summary>The model flag that says the host has stopped.</summary>
        private const int StoppedFlag = 5;

        /// <summary>The number of model flags.</summary>
        private const int FlagCount = 6;

        /// <summary>Initializes a new instance of the <see cref="UiModel"/> class.</summary>
        /// <param name="hasLifetime">True when the provider has a host lifetime.</param>
        public UiModel(bool hasLifetime) => HasLifetime = hasLifetime;

        /// <summary>Gets a value indicating whether the provider has a host lifetime.</summary>
        public bool HasLifetime { get; }

        /// <summary>Gets the model counters.</summary>
        public int[] Counters { get; } = new int[CounterCount];

        /// <summary>Gets the model flags.</summary>
        public bool[] Flags { get; } = new bool[FlagCount];

        /// <summary>Models Start.</summary>
        public void Start()
        {
            if (Flags[DisposedFlag])
            {
                Counters[DisposedStartCounter]++;
                return;
            }

            if (Flags[StartedFlag])
            {
                return;
            }

            Flags[StartedFlag] = true;
            Counters[PreCounter]++;
            Flags[RunningFlag] = true;
            Counters[UiCounter]++;
        }

        /// <summary>Models Dispose.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void DisposeThread() => Flags[DisposedFlag] = true;

        /// <summary>Models the application exit handler.</summary>
        public void Exit()
        {
            Flags[RunningFlag] = false;
            if (!Flags[LinkedFlag] || !HasLifetime || Flags[StoppingFlag] || Flags[StoppedFlag])
            {
                return;
            }

            Counters[StopCounter]++;
            Flags[StoppingFlag] = true;
        }

        /// <summary>Flips the lifetime link.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void ToggleLinked() => Flags[LinkedFlag] = !Flags[LinkedFlag];

        /// <summary>Marks the context as running.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void MarkRunning() => Flags[RunningFlag] = true;

        /// <summary>Models the host announcing it is stopping.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void AnnounceStopping() => Flags[StoppingFlag] |= HasLifetime;

        /// <summary>Models the host announcing it has stopped.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void AnnounceStopped() => Flags[StoppedFlag] |= HasLifetime;
    }
}
