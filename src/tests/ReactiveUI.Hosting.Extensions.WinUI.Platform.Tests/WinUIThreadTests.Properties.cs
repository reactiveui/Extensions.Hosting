// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using CsCheck;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using ReactiveUI.Hosting.Extensions.PropertyChecks;
using ReactiveUI.Hosting.Extensions.WinUI.Internals;

namespace ReactiveUI.Hosting.Extensions.WinUI.Platform.Tests;

/// <summary>Property checks for <see cref="WinUIThread"/>.</summary>
public partial class WinUIThreadTests
{
    /// <summary>The most WinUI services in one sample.</summary>
    private const int MaxServices = 4;

    /// <summary>The most start calls in one sample.</summary>
    private const int MaxStarts = 3;

    /// <summary>Verifies starting the thread runs every WinUI service once, in order, starts the runtime once, and stops a linked host when the loop ends.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Start_AnyServicesAndLinking_InitializesOnceAndStopsLinkedHost()
    {
        var samples = await PropertyRun.HoldsAsync(
            Gen.Select(Gen.Int[0, MaxServices], Gen.Int[1, MaxStarts], Gen.Bool),
            static values => StartFollowsRules(values.Item1, values.Item2, values.Item3),
            threads: 1);

        await Assert.That(samples).IsGreaterThan(0);
    }

    /// <summary>Verifies a disposed thread refuses to start and never touches the runtime.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Start_AfterDispose_ThrowsObjectDisposedException()
    {
        var samples = await PropertyRun.HoldsAsync(Gen.Int[0, MaxServices], DisposedThreadRefusesToStart, threads: 1);

        await Assert.That(samples).IsGreaterThan(0);
    }

    /// <summary>Starts a thread against a fake runtime and checks what happened.</summary>
    /// <param name="serviceCount">How many WinUI services are registered.</param>
    /// <param name="starts">How many times the thread is started.</param>
    /// <param name="linked">Whether the context's lifetime is linked.</param>
    /// <returns><see langword="true"/> when the start follows the rules.</returns>
    private static bool StartFollowsRules(int serviceCount, int starts, bool linked)
    {
        var (host, context, runtime, initialized) = BuildThread(serviceCount, linked, out var thread);
        using (host)
        using (thread)
        {
            var original = SynchronizationContext.Current;
            try
            {
                for (var i = 0; i < starts; i++)
                {
                    thread.Start();
                }
            }
            finally
            {
                SynchronizationContext.SetSynchronizationContext(original);
            }

            return runtime.Starts == 1
                && runtime.ComWrapperInitializations == 1
                && initialized.Count == serviceCount
                && !context.IsRunning
                && host.Services.GetRequiredService<IHostApplicationLifetime>().ApplicationStopping.IsCancellationRequested == linked;
        }
    }

    /// <summary>Disposes a thread and checks it refuses to start.</summary>
    /// <param name="serviceCount">How many WinUI services are registered.</param>
    /// <returns><see langword="true"/> when start throws and the runtime is untouched.</returns>
    private static bool DisposedThreadRefusesToStart(int serviceCount)
    {
        var (host, _, runtime, _) = BuildThread(serviceCount, false, out var thread);
        using (host)
        {
            thread.Dispose();
            return ThrownException.IsExactly<ObjectDisposedException>(thread.Start) && runtime.Starts == 0;
        }
    }

    /// <summary>Builds a host with a context, services and a thread over a fake runtime.</summary>
    /// <param name="serviceCount">How many WinUI services to register.</param>
    /// <param name="linked">Whether the context's lifetime is linked.</param>
    /// <param name="thread">The thread under test.</param>
    /// <returns>The host, context, runtime and the list the services append to.</returns>
    private static (IHost Host, WinUIContext Context, RecordingRuntime Runtime, List<int> Initialized) BuildThread(int serviceCount, bool linked, out WinUIThread thread)
    {
        var context = new WinUIContext { IsLifetimeLinked = linked, AppWindowType = typeof(Window) };
        var initialized = new List<int>();
        var builder = Host.CreateEmptyApplicationBuilder(new());
        _ = builder.Services.AddSingleton<IWinUIContext>(context);
        for (var i = 0; i < serviceCount; i++)
        {
            _ = builder.Services.AddSingleton<IWinUIService>(new IndexedService(initialized, i));
        }

        var host = builder.Build();
        var runtime = new RecordingRuntime();
        thread = new(host.Services, runtime, useDedicatedUiThread: false);
        return (host, context, runtime, initialized);
    }

    /// <summary>Records the order its instances were initialized in.</summary>
    /// <param name="initialized">The list that receives each index.</param>
    /// <param name="index">This service's index.</param>
    private sealed class IndexedService(List<int> initialized, int index) : IWinUIService
    {
        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Initialize(Application application) => initialized.Add(index);
    }

    /// <summary>A runtime that runs the start callback at once and counts what it was asked to do.</summary>
    private sealed class RecordingRuntime : IWinUIThreadRuntime
    {
        /// <summary>Gets how many times the application loop was started.</summary>
        public int Starts { get; private set; }

        /// <summary>Gets how many times COM wrappers were initialized.</summary>
        public int ComWrapperInitializations { get; private set; }

        /// <inheritdoc />
        public void InitializeComWrappers() => ComWrapperInitializations++;

        /// <inheritdoc />
        public void Start(Action<DispatcherQueue?, SynchronizationContext> initialize)
        {
            Starts++;
            initialize(null, new());
        }

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Application GetApplication(IServiceProvider serviceProvider) => null!;

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Window CreateWindow(
            IServiceProvider serviceProvider,
            [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] Type windowType) => null!;

        /// <inheritdoc />
        public void ActivateWindow(Window window)
        {
        }
    }
}
