// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
#if REACTIVE_SHIM
using ReactiveUI.Reactive.Builder;
#else
using ReactiveUI.Builder;
#endif
using Splat;
using Splat.Microsoft.Extensions.DependencyInjection;

namespace ReactiveUI.Hosting.Extensions.Shared;

/// <summary>Points Splat and ReactiveUI at the host's Microsoft dependency injection container.</summary>
internal static class SplatRegistration
{
    /// <summary>Makes the built host's service provider the Splat locator, then hands the provider to the caller.</summary>
    /// <param name="host">The built host, or <see langword="null"/>.</param>
    /// <param name="containerFactory">Receives the host's service provider, or <see langword="null"/> when there is no host.</param>
    /// <returns>The same host.</returns>
    internal static IHost? MapSplatLocator(IHost? host, Action<IServiceProvider?>? containerFactory)
    {
        var services = host?.Services;
        services?.UseMicrosoftDependencyResolver();
        containerFactory?.Invoke(services);
        return host;
    }

    /// <summary>Makes the service collection the Splat container and starts a ReactiveUI builder with Splat's registrations.</summary>
    /// <param name="services">The host's service collection.</param>
    /// <returns>A ReactiveUI builder that the platform bridge adds its module to.</returns>
    internal static IReactiveUIBuilder CreateReactiveUiBuilder(IServiceCollection services)
    {
        services.UseMicrosoftDependencyResolver();
        return AppLocator.CurrentMutable.CreateReactiveUIBuilder()
            .WithRegistration(static resolver => resolver.InitializeSplat());
    }
}
