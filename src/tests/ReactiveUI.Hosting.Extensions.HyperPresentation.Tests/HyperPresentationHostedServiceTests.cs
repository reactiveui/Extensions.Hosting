// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using ReactiveUI.Hosting.Extensions.HyperPresentation.Internals;
using ReactiveUI.Hosting.Extensions.PropertyChecks;

namespace ReactiveUI.Hosting.Extensions.HyperPresentation.Tests;

/// <summary>Property checks for <see cref="HyperPresentationHostedService"/>.</summary>
public sealed class HyperPresentationHostedServiceTests
{
    /// <summary>The most start and stop calls in one sample.</summary>
    private const int MaxCalls = 5;

    /// <summary>The number of samples to draw.</summary>
    private const int Iterations = 100;

    /// <summary>Verifies a cancelled start opens no window however often it is called, and a stop never does anything.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task StartAndStop_CancelledStart_OpensNoWindow()
    {
        var samples = await PropertyRun.HoldsAsync(Gen.Int[0, MaxCalls], CancelledStartOpensNothingAsync, threads: 2, iterations: Iterations);

        await Assert.That(samples).IsGreaterThan(0);
    }

    /// <summary>Calls a cancelled start and a stop repeatedly and counts the windows opened.</summary>
    /// <param name="calls">How many times to call each.</param>
    /// <returns><see langword="true"/> when no window was opened and the context stayed stopped.</returns>
    private static async Task<bool> CancelledStartOpensNothingAsync(int calls)
    {
        var opened = 0;
        var builder = Host.CreateEmptyApplicationBuilder(new());
        _ = builder.ConfigureHyperPresentation(
            _ =>
            {
                opened++;
                throw new InvalidOperationException("The window must not open.");
            },
            static _ => new UiWindowOptions("title", 1, 1));
        using var host = builder.Build();
        var service = new HyperPresentationHostedService(host.Services.GetRequiredService<HyperPresentationThread>());
        var cancelled = new CancellationToken(canceled: true);

        for (var i = 0; i < calls; i++)
        {
            await service.StartAsync(cancelled);
            await service.StopAsync(cancelled);
            await service.StopAsync(CancellationToken.None);
        }

        return opened == 0 && !host.Services.GetRequiredService<IHyperPresentationContext>().IsRunning;
    }
}
