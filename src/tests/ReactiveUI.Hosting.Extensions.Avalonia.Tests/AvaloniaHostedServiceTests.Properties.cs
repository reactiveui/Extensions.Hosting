// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Controls;
using CsCheck;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using ReactiveUI.Hosting.Extensions.Avalonia.Internals;
using ReactiveUI.Hosting.Extensions.PropertyChecks;

namespace ReactiveUI.Hosting.Extensions.Avalonia.Tests;

/// <summary>Property checks for the parts of <see cref="AvaloniaHostedService"/> and <see cref="AvaloniaThread"/> that need no desktop session.</summary>
public sealed class AvaloniaHostedServiceTests
{
    /// <summary>The number of samples for the asynchronous property.</summary>
    private const int AsyncIterations = 100;

    /// <summary>Verifies a cancelled start never starts Avalonia, and a stop while nothing runs does nothing, whatever the context holds.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task StartAndStop_WhenCancelledOrNotRunning_TouchNothing()
    {
        var samples = await PropertyRun.HoldsAsync(
            Gen.Select(Gen.Enum<ShutdownMode>(), Gen.Bool),
            InactiveServiceDoesNothingAsync,
            threads: 1,
            iterations: AsyncIterations);

        await Assert.That(samples).IsGreaterThan(0);
    }

    /// <summary>Verifies the Avalonia thread rejects a missing provider or one with no context, and the pre-start step leaves the context alone.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AvaloniaThread_AnyContextState_ConstructionAndPreStartChangeNothing()
    {
        var samples = await PropertyRun.HoldsAsync(
            Gen.Select(Gen.Enum<ShutdownMode>(), Gen.Bool, Gen.Bool),
            static values => ThreadLeavesContextAlone(values.Item1, values.Item2, values.Item3),
            threads: 1);

        await Assert.That(samples).IsGreaterThan(0);
    }

    /// <summary>Runs a cancelled start and a not-running stop against a context in any state.</summary>
    /// <param name="values">The context's shutdown mode and whether its lifetime is linked.</param>
    /// <returns><see langword="true"/> when neither call changed the context or started the thread.</returns>
    private static async Task<bool> InactiveServiceDoesNothingAsync((ShutdownMode Mode, bool Linked) values)
    {
        var context = new AvaloniaContext { ShutdownMode = values.Mode, IsLifetimeLinked = values.Linked };
        await using var provider = BuildProvider(context);
        using var thread = new AvaloniaThread(provider, AppBuilder.Configure<TestApplication>());
        var service = new AvaloniaHostedService(NullLogger<AvaloniaHostedService>.Instance, thread, context);

        var cancelled = new CancellationToken(canceled: true);
        await service.StartAsync(cancelled);
        await service.StopAsync(CancellationToken.None);
        await service.StopAsync(cancelled);

        return !context.IsRunning
            && context.ShutdownMode == values.Mode
            && context.IsLifetimeLinked == values.Linked
            && context.ApplicationLifetime is null;
    }

    /// <summary>Checks the thread's constructor guards and that its pre-start step leaves the context untouched.</summary>
    /// <param name="mode">The context's shutdown mode.</param>
    /// <param name="linked">Whether the context's lifetime is linked.</param>
    /// <param name="running">Whether the context is marked running.</param>
    /// <returns><see langword="true"/> when the guards and the pre-start step behave.</returns>
    private static bool ThreadLeavesContextAlone(ShutdownMode mode, bool linked, bool running)
    {
        var context = new AvaloniaContext { ShutdownMode = mode, IsLifetimeLinked = linked, IsRunning = running };
        using var provider = BuildProvider(context);
        using var emptyProvider = BuildProvider(null);
        using var thread = new PreStartAvaloniaThread(provider);
        thread.RunPreStart();
        var guarded = ThrownException.IsExactly<ArgumentNullException>(static () => _ = new AvaloniaThread(null!, AppBuilder.Configure<TestApplication>()))
            && ThrownException.IsExactly<InvalidOperationException>(() => _ = new AvaloniaThread(emptyProvider, AppBuilder.Configure<TestApplication>()));

        return guarded
            && context.ShutdownMode == mode
            && context.IsLifetimeLinked == linked
            && context.IsRunning == running;
    }

    /// <summary>Builds a provider holding the context, or nothing.</summary>
    /// <param name="context">The context to register, or <see langword="null"/> for an empty provider.</param>
    /// <returns>The provider.</returns>
    private static ServiceProvider BuildProvider(AvaloniaContext? context)
    {
        var services = new ServiceCollection();
        if (context is not null)
        {
            _ = services.AddSingleton<IAvaloniaContext>(context);
        }

        return services.BuildServiceProvider();
    }

    /// <summary>An Avalonia thread that exposes its protected pre-start step.</summary>
    /// <param name="serviceProvider">The provider holding the context.</param>
    private sealed class PreStartAvaloniaThread(IServiceProvider serviceProvider) : AvaloniaThread(serviceProvider, AppBuilder.Configure<TestApplication>())
    {
        /// <summary>Runs the protected pre-start step.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void RunPreStart() => PreUiThreadStart();
    }
}
