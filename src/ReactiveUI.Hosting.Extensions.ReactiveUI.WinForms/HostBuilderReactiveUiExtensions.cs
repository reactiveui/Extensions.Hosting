// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using ReactiveUI.Hosting.Extensions.Shared;
using ReactiveUI.Hosting.Extensions.WinForms;
#if REACTIVE_SHIM
using ReactiveUI.Reactive.Builder;
#else
using ReactiveUI.Builder;
#endif

#if REACTIVE_SHIM
namespace ReactiveUI.Hosting.Extensions.Reactive.WinForms;
#else
namespace ReactiveUI.Hosting.Extensions.WinForms;
#endif

/// <summary>Provides extension methods for configuring ReactiveUI with Microsoft dependency injection in .NET host builders.</summary>
/// <remarks>These extensions enable integration of ReactiveUI's dependency resolution with the
/// Microsoft.Extensions.Hosting infrastructure, allowing applications to use ReactiveUI with standard .NET dependency
/// injection. Methods in this class support both IHostBuilder and IHostApplicationBuilder, as well as mapping the Splat
/// locator to the application's IServiceProvider.</remarks>
public static class HostBuilderReactiveUiExtensions
{
    /// <summary>Points Splat at the host's container and registers ReactiveUI's WinForms services and scheduler.</summary>
    /// <param name="services">The service collection to configure.</param>
    private static void ConfigureReactiveUi(IServiceCollection services)
    {
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IWinFormsService>(new ReactiveUiWinFormsService()));
        _ = SplatRegistration.CreateReactiveUiBuilder(services)
#if REACTIVE_SHIM
            .WithPlatformModule<global::ReactiveUI.Reactive.Winforms.Registrations>()
#else
            .WithPlatformModule<global::ReactiveUI.Winforms.Registrations>()
#endif
            .BuildApp();
    }

    /// <summary>Provides extension members for this receiver.</summary>
    /// <param name="host">The receiver instance.</param>
    extension(IHost host)
    {
        /// <summary>Configures the dependency resolver for the specified host and invokes a custom container factory action.</summary>
        /// <param name="containerFactory">An action that receives the host's service provider for additional container configuration. Can be null if no
        /// additional configuration is required.</param>
        /// <returns>The original host instance after applying the dependency resolver and invoking the container factory action, or
        /// null if the input host is null.</returns>
        /// <remarks>This method enables integration with the Microsoft dependency resolver and allows for further
        /// customization of the service provider through the specified action. The method does not modify the host instance
        /// itself, but may affect global dependency resolution behavior.</remarks>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IHost? MapSplatLocator(Action<IServiceProvider?> containerFactory) =>
            SplatRegistration.MapSplatLocator(host, containerFactory);
    }

    /// <summary>Provides extension members for this receiver.</summary>
    /// <param name="hostBuilder">The receiver instance.</param>
    extension(IHostApplicationBuilder hostBuilder)
    {
        /// <summary>Configures Splat to use the Microsoft dependency resolver within the specified host application builder.</summary>
        /// <returns>The same <see cref="IHostApplicationBuilder"/> instance, configured to use the Microsoft dependency resolver for
        /// Splat.</returns>
        /// <exception cref="ArgumentNullException">Thrown if <paramref name="hostBuilder"/> is null.</exception>
        /// <remarks>This method enables Splat and ReactiveUI to resolve dependencies using the
        /// Microsoft.Extensions.DependencyInjection container. Call this method during application startup to ensure that
        /// Splat services are registered with the application's dependency injection system.</remarks>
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
        /// <summary>Configures the specified host builder to use the Microsoft dependency resolver with Splat and initializes ReactiveUI integration for WinForms applications.</summary>
        /// <returns>The same <see cref="IHostBuilder"/> instance so that additional configuration calls can be chained.</returns>
        /// <remarks>This method enables Splat to use the Microsoft dependency injection container and sets up
        /// ReactiveUI for WinForms. Call this method before building the host to ensure that Splat and ReactiveUI services
        /// are available throughout the application.</remarks>
        public IHostBuilder ConfigureSplatForMicrosoftDependencyResolver()
        {
            ArgumentExceptionHelper.ThrowIfNull(hostBuilder);

            return hostBuilder.ConfigureServices(ConfigureReactiveUi);
        }
    }
}
