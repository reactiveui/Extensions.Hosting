// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using ReactiveUI.Hosting.Extensions.Shared;

#if REACTIVE_SHIM
using ReactiveUI.Reactive.Builder;
#else
using ReactiveUI.Builder;
#endif

#if REACTIVE_SHIM
namespace ReactiveUI.Hosting.Extensions.Reactive.WinUI;
#else
namespace ReactiveUI.Hosting.Extensions.WinUI;
#endif

/// <summary>Provides extension methods for configuring ReactiveUI integration with Microsoft dependency injection in .NET host builders.</summary>
/// <remarks>These extensions enable seamless setup of ReactiveUI and Splat with Microsoft.Extensions.Hosting and
/// dependency injection. They are intended to be used during application startup to ensure that ReactiveUI services are
/// properly registered and available throughout the application's lifetime.</remarks>
public static class HostBuilderReactiveUiExtensions
{
    /// <summary>Points Splat at the host's container and registers ReactiveUI's platform services.</summary>
    /// <param name="services">The service collection to configure.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void ConfigureReactiveUi(IServiceCollection services) =>
        _ = SplatRegistration.CreateReactiveUiBuilder(services).WithWinUI().BuildApp();

    /// <summary>Provides extension members for this receiver.</summary>
    /// <param name="host">The receiver instance.</param>
    extension(IHost host)
    {
        /// <summary>Configures the dependency resolver for the specified host and invokes a custom container factory action.</summary>
        /// <param name="containerFactory">An action to perform additional configuration on the service provider. Can be null.</param>
        /// <returns>The original host instance. Returns null if <paramref name="host"/> is null.</returns>
        /// <remarks>This method enables integration with the Microsoft dependency resolver and allows for further
        /// customization of the service provider through the specified action. The method does not modify the host instance
        /// itself.</remarks>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IHost? MapSplatLocator(Action<IServiceProvider?> containerFactory) =>
            SplatRegistration.MapSplatLocator(host, containerFactory);
    }

    /// <summary>Provides extension members for this receiver.</summary>
    /// <param name="hostBuilder">The receiver instance.</param>
    extension(IHostApplicationBuilder hostBuilder)
    {
        /// <summary>Configures Splat and ReactiveUI to use the Microsoft dependency injection system within the specified host builder.</summary>
        /// <returns>The same <see cref="IHostApplicationBuilder"/> instance, enabling method chaining.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="hostBuilder"/> is null.</exception>
        /// <remarks>This method sets up Splat and ReactiveUI to resolve dependencies using the
        /// Microsoft.Extensions.DependencyInjection container. It should be called during application startup before
        /// building the host. This configuration is required for proper integration of ReactiveUI and Splat services in
        /// applications using Microsoft dependency injection.</remarks>
        public IHostApplicationBuilder ConfigureSplatForMicrosoftDependencyResolver()
        {
            ArgumentExceptionHelper.ThrowIfNull(hostBuilder);

            ConfigureReactiveUi(hostBuilder.Services);
            return hostBuilder;
        }
    }

    /// <summary>Provides extension members for this receiver.</summary>
    /// <param name="hostBuilder">The receiver instance.</param>
    extension(IHostBuilder hostBuilder)
    {
        /// <summary>Configures the Splat and ReactiveUI dependency resolvers to use Microsoft.Extensions.DependencyInjection within the specified host builder.</summary>
        /// <returns>The same <see cref="IHostBuilder"/> instance, configured to use Microsoft.Extensions.DependencyInjection for
        /// Splat and ReactiveUI dependency resolution.</returns>
        /// <remarks>Call this method before building the host to ensure that Splat and ReactiveUI services are
        /// registered with the Microsoft dependency injection container. This enables seamless integration of ReactiveUI
        /// and Splat services with the application's dependency injection system.</remarks>
        public IHostBuilder ConfigureSplatForMicrosoftDependencyResolver()
        {
            ArgumentExceptionHelper.ThrowIfNull(hostBuilder);

            return hostBuilder.ConfigureServices(ConfigureReactiveUi);
        }
    }
}
