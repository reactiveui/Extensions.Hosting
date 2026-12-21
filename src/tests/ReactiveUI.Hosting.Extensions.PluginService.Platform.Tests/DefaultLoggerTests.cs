// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using ReactiveUI.Hosting.Extensions.PropertyChecks;
#if REACTIVE_SHIM
using ReactiveUI.Hosting.Extensions.Reactive.PluginService;
#else
using ReactiveUI.Hosting.Extensions.PluginService;
#endif

namespace ReactiveUI.Hosting.Extensions.PluginService.Platform.Tests;

/// <summary>Property checks for <see cref="DefaultLogger"/>.</summary>
public sealed class DefaultLoggerTests
{
    /// <summary>The most resolutions in one sample.</summary>
    private const int MaxResolutions = 4;

    /// <summary>Verifies the logger it was given is the one it exposes, including when none was given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Logger_AnyInjectedLogger_IsExposedUnchanged()
    {
        var samples = await PropertyRun.HoldsAsync(Gen.Bool, LoggerIsExposed);

        await Assert.That(samples).IsGreaterThan(0);
    }

    /// <summary>Verifies each resolution of the transient registration is a new instance that holds the container's logger.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Resolution_AnyNumberOfTimes_GivesDistinctInstancesWithALogger()
    {
        var samples = await PropertyRun.HoldsAsync(Gen.Int[1, MaxResolutions], ResolutionsAreDistinct);

        await Assert.That(samples).IsGreaterThan(0);
    }

    /// <summary>Creates a default logger and checks it exposes what it was given.</summary>
    /// <param name="withLogger">Whether a logger is injected; otherwise none is.</param>
    /// <returns><see langword="true"/> when the exposed logger is the injected one.</returns>
    private static bool LoggerIsExposed(bool withLogger)
    {
        var injected = withLogger ? NullLogger<DefaultLogger>.Instance : null;
        return ReferenceEquals(new DefaultLogger(injected!).Logger, injected);
    }

    /// <summary>Resolves the default logger several times from a container.</summary>
    /// <param name="resolutions">How many times to resolve.</param>
    /// <returns><see langword="true"/> when every resolution is distinct and holds a logger.</returns>
    private static bool ResolutionsAreDistinct(int resolutions)
    {
        using var provider = new ServiceCollection()
            .AddLogging()
            .AddTransient<DefaultLogger>()
            .BuildServiceProvider();
        var seen = new List<DefaultLogger>();
        for (var i = 0; i < resolutions; i++)
        {
            var resolved = provider.GetRequiredService<DefaultLogger>();
            if (resolved.Logger is null || seen.Contains(resolved))
            {
                return false;
            }

            seen.Add(resolved);
        }

        return true;
    }
}
