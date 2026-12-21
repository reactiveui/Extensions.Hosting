// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace ReactiveUI.Hosting.Extensions.Identity.EntityFrameworkCore;

/// <summary>Provides the web host service extensions that every Entity Framework Core provider package offers.</summary>
public static partial class HostBuilderEntityFrameworkCoreExtensions
{
    /// <summary>Provides extension members for this receiver.</summary>
    /// <param name="hostBuilder">The receiver instance.</param>
    extension(IHostBuilder hostBuilder)
    {
        /// <summary>Configures the host builder to use web host services with custom service configuration and optional scope validation.</summary>
        /// <param name="configureServices">A delegate that configures the application's service collection. Invoked with the web host builder context and
        /// the service collection.</param>
        /// <returns>The same instance of the host builder for chaining further configuration.</returns>
        /// <remarks>This method sets up minimal web host defaults and allows custom service registration for
        /// scenarios where a full web application pipeline is not required. It is useful for integrating web host services
        /// into generic host scenarios or for testing purposes.</remarks>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IHostBuilder UseWebHostServices(
            Action<WebHostBuilderContext, IServiceCollection> configureServices) =>
            hostBuilder.UseWebHostServices(configureServices, false);

        /// <summary>Configures web host services and explicitly controls scope validation.</summary>
        /// <param name="configureServices">The web host service configuration delegate.</param>
        /// <param name="validateScopes">true to validate service scopes; otherwise, false.</param>
        /// <returns>The same instance of the host builder for chaining further configuration.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="hostBuilder"/> or a delegate argument is null.</exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IHostBuilder UseWebHostServices(
            Action<WebHostBuilderContext, IServiceCollection> configureServices,
            bool validateScopes) =>
            WebHostServices.Use(hostBuilder, configureServices, WebHostServices.SameWebHost, WebHostServices.SameApp, validateScopes);

        /// <summary>Configures the host builder to use ASP.NET Core web host services with custom service and web host configuration.</summary>
        /// <param name="configureServices">A delegate that configures services for the web host. Receives the web host builder context and the service
        /// collection.</param>
        /// <param name="configureWebHost">A delegate that further configures the web host builder. Receives and returns an instance of <see
        /// cref="IWebHostBuilder"/>.</param>
        /// <returns>The same <see cref="IHostBuilder"/> instance for chaining further configuration.</returns>
        /// <remarks>This method is intended for advanced scenarios where you need to customize both the web host
        /// and its services during host building. It sets up a minimal web application to ensure the web host services are
        /// available, even if no application logic is provided.</remarks>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IHostBuilder UseWebHostServices(
            Action<WebHostBuilderContext, IServiceCollection> configureServices,
            Func<IWebHostBuilder, IWebHostBuilder> configureWebHost) =>
            hostBuilder.UseWebHostServices(configureServices, configureWebHost, false);

        /// <summary>Configures web host services and the web host with explicit scope validation.</summary>
        /// <param name="configureServices">The web host service configuration delegate.</param>
        /// <param name="configureWebHost">The web host configuration delegate.</param>
        /// <param name="validateScopes">true to validate service scopes; otherwise, false.</param>
        /// <returns>The same <see cref="IHostBuilder"/> instance for chaining further configuration.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="hostBuilder"/> or a delegate argument is null.</exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IHostBuilder UseWebHostServices(
            Action<WebHostBuilderContext, IServiceCollection> configureServices,
            Func<IWebHostBuilder, IWebHostBuilder> configureWebHost,
            bool validateScopes) =>
            WebHostServices.Use(hostBuilder, configureServices, configureWebHost, WebHostServices.SameApp, validateScopes);

        /// <summary>Configures the specified host builder to use web host services with custom service, web host, and application configuration.</summary>
        /// <param name="configureServices">A delegate that configures services for the web host. Receives the web host builder context and the service
        /// collection to configure.</param>
        /// <param name="configureWebHost">A delegate that configures the web host builder. Receives the current web host builder and returns the
        /// configured builder.</param>
        /// <param name="configureApp">A delegate that configures the application's request pipeline. Receives the application builder and returns the
        /// configured builder.</param>
        /// <returns>The same instance of the host builder for chaining further configuration.</returns>
        /// <remarks>This method enables advanced scenarios where you need to customize the web host's services,
        /// configuration, and application pipeline within a generic host. It is intended for use when integrating ASP.NET
        /// Core web hosting into a generic host setup. The method applies the provided delegates in the order: web host
        /// configuration, service configuration, and application pipeline configuration.</remarks>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IHostBuilder UseWebHostServices(
            Action<WebHostBuilderContext, IServiceCollection> configureServices,
            Func<IWebHostBuilder, IWebHostBuilder> configureWebHost,
            Func<IApplicationBuilder, IApplicationBuilder> configureApp) =>
            hostBuilder.UseWebHostServices(configureServices, configureWebHost, configureApp, false);

        /// <summary>Configures web services, web host, and application with explicit scope validation.</summary>
        /// <param name="configureServices">The web host service configuration delegate.</param>
        /// <param name="configureWebHost">The web host configuration delegate.</param>
        /// <param name="configureApp">The application pipeline configuration delegate.</param>
        /// <param name="validateScopes">true to validate service scopes; otherwise, false.</param>
        /// <returns>The same instance of the host builder for chaining further configuration.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="hostBuilder"/> or a delegate argument is null.</exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IHostBuilder UseWebHostServices(
            Action<WebHostBuilderContext, IServiceCollection> configureServices,
            Func<IWebHostBuilder, IWebHostBuilder> configureWebHost,
            Func<IApplicationBuilder, IApplicationBuilder> configureApp,
            bool validateScopes) =>
            WebHostServices.Use(hostBuilder, configureServices, configureWebHost, configureApp, validateScopes);
    }
}
