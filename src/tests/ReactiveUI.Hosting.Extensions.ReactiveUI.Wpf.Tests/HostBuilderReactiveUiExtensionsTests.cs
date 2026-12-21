// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using ReactiveUI.Hosting.Extensions.PropertyChecks;
using ReactiveUI.Hosting.Extensions.Wpf;
#if REACTIVE_SHIM
using ReactiveUI.Hosting.Extensions.Reactive.Wpf;
#endif

namespace ReactiveUI.Hosting.Extensions.Wpf.Bridge.Tests;

/// <summary>Property checks for the ReactiveUI WPF host builder extensions.</summary>
[NotInParallel]
public sealed class HostBuilderReactiveUiExtensionsTests
{
    /// <summary>The most repeated configure calls in one sample.</summary>
    private const int MaxRepeats = 3;

    /// <summary>Verifies <c>MapSplatLocator</c> returns the host it was given, hands its services to the callback, and tolerates a missing host or callback.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MapSplatLocator_AnyHostAndCallback_ReturnsHostAndPassesServices()
    {
        var samples = await PropertyRun.HoldsAsync(Gen.Select(Gen.Bool, Gen.Bool), static values => MapFollowsRules(values.Item1, values.Item2), threads: 1);

        await Assert.That(samples).IsGreaterThan(0);
    }

    /// <summary>Verifies configuring an application builder any number of times returns the same builder, registers the scheduler service once, and a missing builder throws.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ConfigureSplat_ApplicationBuilderRepeated_RegistersSchedulerServiceOnce()
    {
        var samples = await PropertyRun.HoldsAsync(Gen.Int[0, MaxRepeats], ApplicationBuilderFollowsRules, threads: 1);

        await Assert.That(samples).IsGreaterThan(0);
    }

    /// <summary>Verifies configuring a host builder any number of times returns the same builder, registers the scheduler service once, and a missing builder throws.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ConfigureSplat_HostBuilderRepeated_RegistersSchedulerServiceOnce()
    {
        var samples = await PropertyRun.HoldsAsync(Gen.Int[0, MaxRepeats], HostBuilderFollowsRules, threads: 1);

        await Assert.That(samples).IsGreaterThan(0);
    }

    /// <summary>Verifies the registered scheduler service rejects a missing application however often the builder was configured.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SchedulerService_AnyRepeats_RejectsMissingApplication()
    {
        var samples = await PropertyRun.HoldsAsync(Gen.Int[1, MaxRepeats], SchedulerServicesRejectMissingApplication, threads: 1);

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
        return ReferenceEquals(result, host)
            && calls == (hasCallback ? 1 : 0)
            && (!hasCallback || ReferenceEquals(received, host?.Services));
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

        return SchedulerServiceCount(builder.Services) == (repeats == 0 ? 0 : 1)
            && ThrownException.IsExactly<ArgumentNullException>(() => missing!.ConfigureSplatForMicrosoftDependencyResolver());
    }

    /// <summary>Checks the host-builder overload.</summary>
    /// <param name="repeats">How many times to configure.</param>
    /// <returns><see langword="true"/> when the rules hold.</returns>
    private static bool HostBuilderFollowsRules(int repeats)
    {
        IHostBuilder? missing = null;
        IServiceCollection? captured = null;
        var builder = new HostBuilder();
        for (var i = 0; i < repeats; i++)
        {
            if (!ReferenceEquals(builder.ConfigureSplatForMicrosoftDependencyResolver(), builder))
            {
                return false;
            }
        }

        _ = builder.ConfigureServices((_, services) => captured = services);
        using var host = builder.Build();
        return SchedulerServiceCount(captured!) == (repeats == 0 ? 0 : 1)
            && ThrownException.IsExactly<ArgumentNullException>(() => missing!.ConfigureSplatForMicrosoftDependencyResolver());
    }

    /// <summary>Resolves the scheduler services from a configured builder and initializes each with a missing application.</summary>
    /// <param name="repeats">How many times to configure the builder.</param>
    /// <returns><see langword="true"/> when one service is registered and it throws <see cref="ArgumentNullException"/>.</returns>
    private static bool SchedulerServicesRejectMissingApplication(int repeats)
    {
        var builder = Host.CreateEmptyApplicationBuilder(new());
        for (var i = 0; i < repeats; i++)
        {
            _ = builder.ConfigureSplatForMicrosoftDependencyResolver();
        }

        using var host = builder.Build();
        var count = 0;
        var rejected = true;
        foreach (var service in host.Services.GetServices<IWpfService>())
        {
            count++;
            rejected &= ThrownException.IsExactly<ArgumentNullException>(() => service.Initialize(null!));
        }

        return count == 1 && rejected;
    }

    /// <summary>Counts the WPF services registered by the bridge.</summary>
    /// <param name="services">The registered services.</param>
    /// <returns>The number of <see cref="IWpfService"/> descriptors.</returns>
    private static int SchedulerServiceCount(IServiceCollection services)
    {
        var count = 0;
        foreach (var descriptor in services)
        {
            count += descriptor.ServiceType == typeof(IWpfService) ? 1 : 0;
        }

        return count;
    }
}
