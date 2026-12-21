// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows;
using CsCheck;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using ReactiveUI.Hosting.Extensions.PropertyChecks;
using ReactiveUI.Hosting.Extensions.Wpf.Internals;

namespace ReactiveUI.Hosting.Extensions.Wpf.BuilderCoverage.Tests;

/// <summary>Property checks for the parts of <see cref="WpfHostedService"/>, <see cref="WpfThread"/> and the WPF context that need no running application.</summary>
public sealed class WpfHostedServiceTests
{
    /// <summary>The number of samples for the asynchronous property.</summary>
    private const int AsyncIterations = 100;

    /// <summary>Verifies a cancelled start never starts WPF, and a stop while nothing runs does nothing, however often they are called.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task StartAndStop_WhenCancelledOrNotRunning_TouchNothing()
    {
        var samples = await PropertyRun.HoldsAsync(
            Gen.Select(Gen.Enum<ShutdownMode>(), Gen.Int[0, 3]),
            InactiveServiceDoesNothingAsync,
            threads: 1,
            iterations: AsyncIterations);

        await Assert.That(samples).IsGreaterThan(0);
    }

    /// <summary>Verifies the context a host registers starts with its defaults and keeps every value assigned to it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Context_AnyAssignments_StartDefaultAndRoundTrip()
    {
        var samples = await PropertyRun.HoldsAsync(
            Gen.Select(Gen.Enum<ShutdownMode>(), Gen.Bool, Gen.Bool),
            static values => ContextRoundTrips(values.Item1, values.Item2, values.Item3));

        await Assert.That(samples).IsGreaterThan(0);
    }

    /// <summary>Verifies the thread rejects a missing provider and a provider with no context.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WpfThread_AnyProvider_RejectsMissingProviderOrContext()
    {
        var samples = await PropertyRun.HoldsAsync(Gen.Bool, ThreadFollowsConstructorRules);

        await Assert.That(samples).IsGreaterThan(0);
    }

    /// <summary>Builds a host with WPF configured and returns its context.</summary>
    /// <returns>The host and its context.</returns>
    private static (IHost Host, IWpfContext Context) BuildConfiguredHost()
    {
        var builder = Host.CreateEmptyApplicationBuilder(new());
        _ = builder.ConfigureWpf();
        var host = builder.Build();
        return (host, host.Services.GetRequiredService<IWpfContext>());
    }

    /// <summary>Calls a cancelled start and stops against a context that is not running.</summary>
    /// <param name="values">The shutdown mode to set on the context and how many times to call each method.</param>
    /// <returns><see langword="true"/> when nothing started and the context did not change.</returns>
    private static async Task<bool> InactiveServiceDoesNothingAsync((ShutdownMode Mode, int Calls) values)
    {
        var (host, context) = BuildConfiguredHost();
        using (host)
        {
            context.ShutdownMode = values.Mode;
            var service = new WpfHostedService(NullLogger<WpfHostedService>.Instance, host.Services.GetRequiredService<WpfThread>(), context);
            var cancelled = new CancellationToken(canceled: true);
            for (var i = 0; i < values.Calls; i++)
            {
                await service.StartAsync(cancelled);
                await service.StopAsync(CancellationToken.None);
                await service.StopAsync(cancelled);
            }

            return !context.IsRunning && context.WpfApplication is null && context.ShutdownMode == values.Mode;
        }
    }

    /// <summary>Checks the context's defaults and that its properties read back what was written.</summary>
    /// <param name="mode">The shutdown mode to assign.</param>
    /// <param name="linked">The lifetime-linked value to assign.</param>
    /// <param name="running">The running value to assign.</param>
    /// <returns><see langword="true"/> when everything reads back.</returns>
    private static bool ContextRoundTrips(ShutdownMode mode, bool linked, bool running)
    {
        var (host, context) = BuildConfiguredHost();
        using (host)
        {
            var defaults = context.ShutdownMode == ShutdownMode.OnLastWindowClose
                && !context.IsLifetimeLinked
                && !context.IsRunning
                && context.WpfApplication is null
                && context.Dispatcher is null;
            context.ShutdownMode = mode;
            context.IsLifetimeLinked = linked;
            context.IsRunning = running;
            return defaults && context.ShutdownMode == mode && context.IsLifetimeLinked == linked && context.IsRunning == running;
        }
    }

    /// <summary>Checks the thread's constructor guards.</summary>
    /// <param name="configured">Whether to also construct the thread from a provider that holds a context.</param>
    /// <returns><see langword="true"/> when the guards behave.</returns>
    private static bool ThreadFollowsConstructorRules(bool configured)
    {
        using var empty = new ServiceCollection().BuildServiceProvider();
        var guarded = ThrownException.IsExactly<ArgumentNullException>(static () => _ = new WpfThread(null!))
            && ThrownException.IsExactly<InvalidOperationException>(() => _ = new WpfThread(empty));
        if (!configured)
        {
            return guarded;
        }

        var (host, _) = BuildConfiguredHost();
        using (host)
        {
            return guarded && host.Services.GetRequiredService<WpfThread>() is not null;
        }
    }
}
