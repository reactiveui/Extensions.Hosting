// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using Microsoft.Extensions.Hosting;
using ReactiveUI.Hosting.Extensions.PropertyChecks;
using ReactiveUI.Hosting.Extensions.Reactive.Avalonia;

namespace ReactiveUI.Hosting.Extensions.Avalonia.Reactive.Tests;

/// <summary>Property checks for the ReactiveUI Avalonia host extensions built on the System.Reactive shim.</summary>
public sealed partial class ReactiveUiAvaloniaReactiveExtensionsTests
{
    /// <summary>The most repeated configure calls in one sample.</summary>
    private const int MaxRepeats = 3;

    /// <summary>Verifies <c>MapSplatLocator</c> returns the host it was given, hands its services to the callback, and tolerates a missing host or callback.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [NotInParallel]
    public async Task MapSplatLocator_AnyHostAndCallback_ReturnsHostAndPassesServices()
    {
        var samples = await PropertyRun.HoldsAsync(Gen.Select(Gen.Bool, Gen.Bool), static values => MapFollowsRules(values.Item1, values.Item2), threads: 1);

        await Assert.That(samples).IsGreaterThan(0);
    }

    /// <summary>Verifies configuring an application builder any number of times returns the same builder and still builds a host, and a missing builder throws.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [NotInParallel]
    public async Task ConfigureSplat_ApplicationBuilderRepeated_ReturnsSameBuilder()
    {
        var samples = await PropertyRun.HoldsAsync(Gen.Int[0, MaxRepeats], ApplicationBuilderFollowsRules, threads: 1);

        await Assert.That(samples).IsGreaterThan(0);
    }

    /// <summary>Verifies configuring a host builder any number of times returns the same builder and still builds a host, and a missing builder throws.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [NotInParallel]
    public async Task ConfigureSplat_HostBuilderRepeated_ReturnsSameBuilder()
    {
        var samples = await PropertyRun.HoldsAsync(Gen.Int[0, MaxRepeats], HostBuilderFollowsRules, threads: 1);

        await Assert.That(samples).IsGreaterThan(0);
    }

    /// <summary>Checks <c>MapSplatLocator</c> for a host and callback that are each present or missing.</summary>
    /// <param name="hasHost">Whether a host is supplied.</param>
    /// <param name="hasCallback">Whether a callback is supplied.</param>
    /// <returns><see langword="true"/> when the result and the callback's argument follow the rules.</returns>
    private static bool MapFollowsRules(bool hasHost, bool hasCallback)
    {
        using var host = hasHost ? Host.CreateEmptyApplicationBuilder(new()).Build() : null;
        var calls = 0;
        IServiceProvider? received = null;
        Action<IServiceProvider?>? callback = hasCallback
            ? provider =>
            {
                calls++;
                received = provider;
            }
            : null;

        var result = host!.MapSplatLocator(callback!);
        var expectedProvider = host?.Services;
        return ReferenceEquals(result, host)
            && calls == (hasCallback ? 1 : 0)
            && (!hasCallback || ReferenceEquals(received, expectedProvider));
    }

    /// <summary>Checks the application-builder overload.</summary>
    /// <param name="repeats">How many times to configure.</param>
    /// <returns><see langword="true"/> when the rules hold.</returns>
    private static bool ApplicationBuilderFollowsRules(int repeats)
    {
        IHostApplicationBuilder? missing = null;
        var builder = Host.CreateEmptyApplicationBuilder(new());
        for (var i = 0; i < repeats; i++)
        {
            if (!ReferenceEquals(builder.ConfigureSplatForMicrosoftDependencyResolver(), builder))
            {
                return false;
            }
        }

        using var host = builder.Build();
        return ThrownException.IsExactly<ArgumentNullException>(() => missing!.ConfigureSplatForMicrosoftDependencyResolver());
    }

    /// <summary>Checks the host-builder overload.</summary>
    /// <param name="repeats">How many times to configure.</param>
    /// <returns><see langword="true"/> when the rules hold.</returns>
    private static bool HostBuilderFollowsRules(int repeats)
    {
        IHostBuilder? missing = null;
        var builder = new HostBuilder();
        for (var i = 0; i < repeats; i++)
        {
            if (!ReferenceEquals(builder.ConfigureSplatForMicrosoftDependencyResolver(), builder))
            {
                return false;
            }
        }

        using var host = builder.Build();
        return ThrownException.IsExactly<ArgumentNullException>(() => missing!.ConfigureSplatForMicrosoftDependencyResolver());
    }
}
