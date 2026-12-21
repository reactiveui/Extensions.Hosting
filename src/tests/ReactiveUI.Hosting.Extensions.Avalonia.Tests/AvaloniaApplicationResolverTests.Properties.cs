// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Avalonia;
using CsCheck;
using Microsoft.Extensions.DependencyInjection;
using ReactiveUI.Hosting.Extensions.Avalonia.Internals;
using ReactiveUI.Hosting.Extensions.PropertyChecks;

namespace ReactiveUI.Hosting.Extensions.Avalonia.Tests;

/// <summary>Property checks for <see cref="AvaloniaApplicationResolver"/>.</summary>
public sealed partial class AvaloniaApplicationResolverTests
{
    /// <summary>Verifies <c>Resolve</c> prefers the current application, then the registered one, and otherwise throws.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Resolve_AnyCombination_PrefersCurrentThenRegistered()
    {
        var samples = await PropertyRun.HoldsAsync(Gen.Select(Gen.Bool, Gen.Bool), static values => ResolveFollowsPrecedence(values.Item1, values.Item2), threads: 1);

        await Assert.That(samples).IsGreaterThan(0);
    }

    /// <summary>Verifies <c>GetOrCreate</c> returns the registered application when there is one and a new one otherwise.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetOrCreate_AnyRegistration_ReturnsRegisteredOrNew()
    {
        var samples = await PropertyRun.HoldsAsync(Gen.Bool, GetOrCreateFollowsRegistration, threads: 1);

        await Assert.That(samples).IsGreaterThan(0);
    }

    /// <summary>Verifies both methods reject a missing provider whatever the current application.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Methods_NullProvider_ThrowArgumentNullException()
    {
        var samples = await PropertyRun.HoldsAsync(Gen.Bool, NullProviderThrows, threads: 1);

        await Assert.That(samples).IsGreaterThan(0);
    }

    /// <summary>Checks the resolution order for one combination of current and registered applications.</summary>
    /// <param name="hasCurrent">Whether a current application is supplied.</param>
    /// <param name="hasRegistered">Whether an application is registered.</param>
    /// <returns><see langword="true"/> when the outcome follows the order.</returns>
    private static bool ResolveFollowsPrecedence(bool hasCurrent, bool hasRegistered)
    {
        var current = hasCurrent ? new TestApplication() : null;
        var registered = hasRegistered ? new TestApplication() : null;
        var services = new ServiceCollection();
        if (registered is not null)
        {
            _ = services.AddSingleton<Application>(registered);
        }

        using var provider = services.BuildServiceProvider();
        if (current is null && registered is null)
        {
            return ThrownException.IsExactly<InvalidOperationException>(() => AvaloniaApplicationResolver.Resolve(null, provider));
        }

        var resolved = AvaloniaApplicationResolver.Resolve(current, provider);
        return ReferenceEquals(resolved, current ?? registered);
    }

    /// <summary>Checks <c>GetOrCreate</c> for a provider with or without a registered application.</summary>
    /// <param name="registered">Whether an application is registered.</param>
    /// <returns><see langword="true"/> when the result follows the registration.</returns>
    private static bool GetOrCreateFollowsRegistration(bool registered)
    {
        var application = new TestApplication();
        var services = new ServiceCollection();
        if (registered)
        {
            _ = services.AddSingleton<Application>(application);
        }

        using var provider = services.BuildServiceProvider();
        var result = AvaloniaApplicationResolver.GetOrCreate(provider);
        return registered ? ReferenceEquals(result, application) : result.GetType() == typeof(Application);
    }

    /// <summary>Checks both resolver methods throw for a missing provider.</summary>
    /// <param name="hasCurrent">Whether a current application is supplied to <c>Resolve</c>.</param>
    /// <returns><see langword="true"/> when both throw <see cref="ArgumentNullException"/>.</returns>
    private static bool NullProviderThrows(bool hasCurrent)
    {
        Application? current = hasCurrent ? new TestApplication() : null;
        return ThrownException.IsExactly<ArgumentNullException>(static () => AvaloniaApplicationResolver.GetOrCreate(null!))
            && ThrownException.IsExactly<ArgumentNullException>(() => AvaloniaApplicationResolver.Resolve(current, null!));
    }
}
