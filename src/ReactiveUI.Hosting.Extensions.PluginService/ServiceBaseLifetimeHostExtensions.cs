// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Hosting.Internal;

#if REACTIVE_SHIM
namespace ReactiveUI.Hosting.Extensions.Reactive.PluginService;
#else
namespace ReactiveUI.Hosting.Extensions.PluginService;
#endif

/// <summary>Provides extension methods for configuring host lifetimes to enable running .NET applications as Windows services or with console lifetime support.</summary>
/// <remarks>These extensions allow integration of service-based or console-based lifetimes into host builders,
/// enabling applications to run as Windows services or respond to console signals for graceful shutdown. Methods in
/// this class are typically used during application startup to configure the desired lifetime behavior.</remarks>
public static class ServiceBaseLifetimeHostExtensions
{
    /// <summary>Registers <typeparamref name="TLifetime"/> as the host lifetime.</summary>
    /// <typeparam name="TLifetime">The host lifetime type.</typeparam>
    /// <param name="hostBuilder">The host application builder.</param>
    /// <returns>The same host application builder.</returns>
    /// <exception cref="ArgumentNullException">Thrown if <paramref name="hostBuilder"/> is null.</exception>
    private static IHostApplicationBuilder UseLifetime<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TLifetime>(IHostApplicationBuilder hostBuilder)
        where TLifetime : class, IHostLifetime
    {
        ArgumentExceptionHelper.ThrowIfNull(hostBuilder);

        _ = hostBuilder.Services.AddSingleton<IHostLifetime, TLifetime>();
        return hostBuilder;
    }

    /// <summary>Provides extension members for this receiver.</summary>
    /// <param name="hostBuilder">The receiver instance.</param>
    extension(HostApplicationBuilder hostBuilder)
    {
        /// <summary>Runs the application as a Windows service without cancellation.</summary>
        /// <returns>A task that represents the service lifetime.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Task RunAsServiceAsync() => hostBuilder.RunAsServiceAsync(CancellationToken.None);

        /// <summary>Runs the application as a Windows service using the specified host builder.</summary>
        /// <param name="cancellationToken">A cancellation token that can be used to request cancellation of the service run operation. The default value is
        /// <see cref="CancellationToken.None"/>.</param>
        /// <returns>A task that represents the lifetime of the running service. The task completes when the service stops.</returns>
        /// <remarks>This method configures the application to use Windows service lifetime management. It should
        /// be called when running the application as a Windows service. If called in a non-Windows environment, the
        /// behavior may differ.</remarks>
        public Task RunAsServiceAsync(CancellationToken cancellationToken)
        {
            _ = UseServiceBaseLifetime((IHostApplicationBuilder)hostBuilder);
            return ServiceHost.RunAsync(hostBuilder.Build(), cancellationToken);
        }
    }

    /// <summary>Provides extension members for this receiver.</summary>
    /// <param name="hostBuilder">The receiver instance.</param>
    extension(IHostApplicationBuilder hostBuilder)
    {
        /// <summary>Enables Windows Service lifetime management for the application, allowing it to be run as a Windows Service using ServiceBase.</summary>
        /// <returns>The same instance of <see cref="IHostApplicationBuilder"/> for chaining further configuration.</returns>
        /// <exception cref="ArgumentNullException">Thrown if <paramref name="hostBuilder"/> is null.</exception>
        /// <remarks>This method configures the application to use <see cref="ServiceBaseLifetime"/>, which
        /// enables integration with Windows Service control events. Use this method when deploying the application as a
        /// Windows Service. This should not be used in environments where Windows Services are not supported.</remarks>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IHostApplicationBuilder UseServiceBaseLifetime() => UseLifetime<ServiceBaseLifetime>(hostBuilder);

        /// <summary>Configures the host to use a console lifetime, enabling the application to be controlled by console events such as Ctrl+C or SIGTERM.</summary>
        /// <returns>The same instance of <see cref="IHostApplicationBuilder"/> for chaining further configuration.</returns>
        /// <exception cref="ArgumentNullException">Thrown if <paramref name="hostBuilder"/> is null.</exception>
        /// <remarks>This method registers <see cref="ConsoleLifetime"/> as the <see cref="IHostLifetime"/>
        /// implementation, allowing the application to respond to console signals for graceful shutdown. Use this method
        /// when building console applications that require proper handling of shutdown events.</remarks>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IHostApplicationBuilder UseConsoleLifetime() => UseLifetime<ConsoleLifetime>(hostBuilder);
    }

    /// <summary>Provides extension members for this receiver.</summary>
    /// <param name="hostBuilder">The receiver instance.</param>
    extension(IHostBuilder hostBuilder)
    {
        /// <summary>Enables Windows Service lifetime management for the host, allowing the application to be run as a Windows Service.</summary>
        /// <returns>The same instance of <see cref="IHostBuilder"/> for chaining, or <see langword="null"/> if <paramref
        /// name="hostBuilder"/> is null.</returns>
        /// <remarks>This method configures the host to use <see cref="ServiceBaseLifetime"/>, which enables
        /// integration with Windows Service control events. Use this method when deploying applications as Windows Services
        /// to ensure proper start and stop behavior.</remarks>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IHostBuilder? UseServiceBaseLifetime() =>
            hostBuilder?.ConfigureServices(static services => _ = services.AddSingleton<IHostLifetime, ServiceBaseLifetime>());

        /// <summary>Runs the host as a Windows service without cancellation.</summary>
        /// <returns>A task that represents the service lifetime.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Task RunAsServiceAsync() => hostBuilder.RunAsServiceAsync(CancellationToken.None);

        /// <summary>Runs the host as a Windows service using the specified cancellation token.</summary>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>A task that represents the service lifetime.</returns>
        public Task RunAsServiceAsync(CancellationToken cancellationToken)
        {
            ArgumentExceptionHelper.ThrowIfNull(hostBuilder);
            return ServiceHost.RunAsync(hostBuilder.UseServiceBaseLifetime()!.Build(), cancellationToken);
        }
    }
}
