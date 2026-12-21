// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using ReactiveUI.Hosting.Extensions.PropertyChecks;
using ReactiveUI.Hosting.Extensions.WinForms.Internals;

namespace ReactiveUI.Hosting.Extensions.WinForms.Tests;

/// <summary>Property checks for the parts of <see cref="WinFormsHostedService"/> and <see cref="WinFormsThread"/> that need no running application.</summary>
public sealed class WinFormsHostedServiceTests
{
    /// <summary>The most start and stop calls in one sample.</summary>
    private const int MaxCalls = 3;

    /// <summary>The number of samples for the asynchronous property.</summary>
    private const int AsyncIterations = 100;

    /// <summary>Verifies a cancelled start never starts WinForms, and a stop while nothing runs does nothing, however often they are called.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task StartAndStop_WhenCancelledOrNotRunning_TouchNothing()
    {
        var samples = await PropertyRun.HoldsAsync(
            Gen.Select(Gen.Bool, Gen.Int[0, MaxCalls]),
            InactiveServiceDoesNothingAsync,
            threads: 1,
            iterations: AsyncIterations);

        await Assert.That(samples).IsGreaterThan(0);
    }

    /// <summary>Verifies the thread rejects a missing provider and a provider with no context.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WinFormsThread_AnyProvider_RejectsMissingProviderOrContext()
    {
        var samples = await PropertyRun.HoldsAsync(Gen.Bool, ThreadFollowsConstructorRules);

        await Assert.That(samples).IsGreaterThan(0);
    }

    /// <summary>Builds a host with WinForms configured and returns its context.</summary>
    /// <returns>The host and its context.</returns>
    private static (IHost Host, IWinFormsContext Context) BuildConfiguredHost()
    {
        var builder = Host.CreateEmptyApplicationBuilder(new());
        _ = builder.ConfigureWinForms();
        var host = builder.Build();
        return (host, host.Services.GetRequiredService<IWinFormsContext>());
    }

    /// <summary>Calls a cancelled start and stops against a context that is not running.</summary>
    /// <param name="values">The visual styles value to set on the context and how many times to call each method.</param>
    /// <returns><see langword="true"/> when nothing started and the context did not change.</returns>
    private static async Task<bool> InactiveServiceDoesNothingAsync((bool VisualStyles, int Calls) values)
    {
        var (host, context) = BuildConfiguredHost();
        using (host)
        {
            context.EnableVisualStyles = values.VisualStyles;
            var service = new WinFormsHostedService(NullLogger<WinFormsHostedService>.Instance, host.Services.GetRequiredService<WinFormsThread>(), context);
            var cancelled = new CancellationToken(canceled: true);
            for (var i = 0; i < values.Calls; i++)
            {
                await service.StartAsync(cancelled);
                await service.StopAsync(CancellationToken.None);
                await service.StopAsync(cancelled);
            }

            return !context.IsRunning && context.Dispatcher is null && context.EnableVisualStyles == values.VisualStyles;
        }
    }

    /// <summary>Checks the thread's constructor guards.</summary>
    /// <param name="configured">Whether to also resolve the thread from a configured host.</param>
    /// <returns><see langword="true"/> when the guards behave.</returns>
    private static bool ThreadFollowsConstructorRules(bool configured)
    {
        using var empty = new ServiceCollection().BuildServiceProvider();
        var guarded = ThrownException.IsExactly<ArgumentNullException>(static () => _ = new WinFormsThread(null!))
            && ThrownException.IsExactly<InvalidOperationException>(() => _ = new WinFormsThread(empty));
        if (!configured)
        {
            return guarded;
        }

        var (host, _) = BuildConfiguredHost();
        using (host)
        {
            return guarded && host.Services.GetRequiredService<WinFormsThread>() is not null;
        }
    }
}
