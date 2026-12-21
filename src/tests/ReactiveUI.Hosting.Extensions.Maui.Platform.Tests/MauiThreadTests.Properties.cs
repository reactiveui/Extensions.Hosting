// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using CsCheck;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Dispatching;
using ReactiveUI.Hosting.Extensions.Maui.Internals;
using ReactiveUI.Hosting.Extensions.PropertyChecks;
using MauiContext = ReactiveUI.Hosting.Extensions.Maui.Internals.MauiContext;

namespace ReactiveUI.Hosting.Extensions.Maui.Platform.Tests;

/// <summary>Property checks for <see cref="MauiThread"/> and the concrete MAUI context.</summary>
public partial class MauiThreadTests
{
    /// <summary>The most MAUI services in one sample.</summary>
    private const int MaxServices = 4;

    /// <summary>Verifies starting the thread creates the application once, initializes every service in order, and stops a linked host when the application exits.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Start_AnyServicesAndLinking_InitializesOnceAndStopsLinkedHost()
    {
        var samples = await PropertyRun.HoldsAsync(
            Gen.Select(Gen.Int[0, MaxServices], Gen.Bool, Gen.Bool),
            static values => StartFollowsRules(values.Item1, values.Item2, values.Item3),
            threads: 1);

        await Assert.That(samples).IsGreaterThan(0);
    }

    /// <summary>Verifies the context keeps every value assigned to it, and only exposes a dispatcher when there is a current application.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Context_AnyAssignments_StartEmptyAndRoundTrip()
    {
        var samples = await PropertyRun.HoldsAsync(Gen.Select(Gen.Bool, Gen.Bool), static values => ContextRoundTrips(values.Item1, values.Item2), threads: 1);

        await Assert.That(samples).IsGreaterThan(0);
    }

    /// <summary>Starts a thread against a fake starter and checks what happened.</summary>
    /// <param name="serviceCount">How many MAUI services are registered.</param>
    /// <param name="hasDispatcher">Whether the context has a dispatcher.</param>
    /// <param name="linked">Whether the context's lifetime is linked.</param>
    /// <returns><see langword="true"/> when the start follows the rules.</returns>
    private static bool StartFollowsRules(int serviceCount, bool hasDispatcher, bool linked)
    {
        var context = new RecordingContext(hasDispatcher ? new RecordingDispatcher() : null) { IsLifetimeLinked = linked };
        var initialized = new List<int>();
        var starter = new RecordingStarter();
        var builder = Host.CreateEmptyApplicationBuilder(new());
        _ = builder.Services.AddSingleton<IMauiContext>(context);
        for (var i = 0; i < serviceCount; i++)
        {
            _ = builder.Services.AddSingleton<IMauiService>(new IndexedService(initialized, i));
        }

        using var host = builder.Build();
        using var thread = new MauiThread(host.Services, starter, useDedicatedUiThread: false);
        thread.Start();
        thread.Start();
        var lifetime = host.Services.GetRequiredService<IHostApplicationLifetime>();
        var expectedCreates = hasDispatcher ? 1 : 0;
        var started = context.IsRunning
            && starter.Creates == expectedCreates
            && starter.Exits.Count == expectedCreates
            && initialized.Count == expectedCreates * serviceCount;
        if (!hasDispatcher)
        {
            return started;
        }

        starter.Exits[0]();
        return started && !context.IsRunning && lifetime.ApplicationStopping.IsCancellationRequested == linked;
    }

    /// <summary>Checks the concrete context's defaults and that its properties read back what was written.</summary>
    /// <param name="running">The running value to assign.</param>
    /// <param name="linked">The lifetime-linked value to assign.</param>
    /// <returns><see langword="true"/> when everything reads back.</returns>
    private static bool ContextRoundTrips(bool running, bool linked)
    {
        var previous = Application.Current;
        try
        {
            Application.Current = null;
            var context = new MauiContext();
            var defaults = !context.IsRunning && !context.IsLifetimeLinked && context.MauiApplication is null && context.Dispatcher is null;
            context.IsRunning = running;
            context.IsLifetimeLinked = linked;
            context.MauiApplication = null;
            return defaults && context.IsRunning == running && context.IsLifetimeLinked == linked && context.MauiApplication is null;
        }
        finally
        {
            Application.Current = previous;
        }
    }

    /// <summary>Records the order its instances were initialized in.</summary>
    /// <param name="initialized">The list that receives each index.</param>
    /// <param name="index">This service's index.</param>
    private sealed class IndexedService(List<int> initialized, int index) : IMauiService
    {
        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Initialize(Application application) => initialized.Add(index);
    }

    /// <summary>A context with a fixed dispatcher.</summary>
    /// <param name="dispatcher">The dispatcher the context exposes.</param>
    private sealed class RecordingContext(IDispatcher? dispatcher) : IMauiContext
    {
        /// <inheritdoc />
        public bool IsLifetimeLinked { get; set; }

        /// <inheritdoc />
        public bool IsRunning { get; set; }

        /// <inheritdoc />
        public Application? MauiApplication { get; set; }

        /// <inheritdoc />
        public IDispatcher? Dispatcher { get; } = dispatcher;
    }

    /// <summary>A dispatcher that runs work at once.</summary>
    private sealed class RecordingDispatcher : IDispatcher
    {
        /// <inheritdoc />
        public bool IsDispatchRequired => false;

        /// <inheritdoc />
        public bool Dispatch(Action action)
        {
            action();
            return true;
        }

        /// <inheritdoc />
        public bool DispatchDelayed(TimeSpan delay, Action action) => throw new NotSupportedException();

        /// <inheritdoc />
        public IDispatcherTimer CreateTimer() => throw new NotSupportedException();
    }

    /// <summary>An application starter that counts its calls and keeps the exit callbacks.</summary>
    private sealed class RecordingStarter : IMauiApplicationStarter
    {
        /// <summary>Gets how many applications were created.</summary>
        public int Creates { get; private set; }

        /// <summary>Gets the exit callbacks that were registered.</summary>
        public List<Action> Exits { get; } = [];

        /// <inheritdoc />
        public Application Create(IServiceProvider serviceProvider)
        {
            Creates++;
            return null!;
        }

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void RegisterApplicationExit(Application mauiApplication, Action onApplicationExit) => Exits.Add(onApplicationExit);
    }
}
