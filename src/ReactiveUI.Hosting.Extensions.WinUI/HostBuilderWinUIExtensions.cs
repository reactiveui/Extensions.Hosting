// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using ReactiveUI.Hosting.Extensions.WinUI.Internals;

namespace ReactiveUI.Hosting.Extensions.WinUI;

/// <summary>Provides extension methods for configuring WinUI applications with generic host builders.</summary>
/// <remarks>These extensions enable integration of WinUI application and window types into the .NET Generic Host
/// infrastructure, allowing for dependency injection, service registration, and host-managed application lifetimes. Use
/// these methods to set up WinUI applications in a host-based environment, such as when building modern desktop
/// applications with dependency injection and background services.</remarks>
public static class HostBuilderWinUIExtensions
{
    /// <summary>Stores the win uicontext key value.</summary>
    private const string WinUIContextKey = nameof(WinUIContext);

    /// <summary>Attempts to retrieve an existing WinUI context from the specified property dictionary.</summary>
    /// <param name="properties">The property dictionary used to store the context.</param>
    /// <param name="winUIContext">When this method returns, contains the WinUI context retrieved from the dictionary if found; otherwise, a new
    /// WinUI context instance.</param>
    /// <returns>true if an existing WinUI context was found in the dictionary; otherwise, false.</returns>
    /// <remarks>If the WinUI context does not exist in the dictionary, this method creates a new instance,
    /// assigns it to the out parameter, and adds it to the dictionary for future retrieval.</remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool TryRetrieveWinUIContext(IDictionary<object, object> properties, out IWinUIContext winUIContext) =>
        HostPropertyStore.TryGetOrAdd(properties, WinUIContextKey, static () => new WinUIContext(), out winUIContext);

    /// <summary>Registers the core WinUI hosting services.</summary>
    /// <param name="services">The service collection to register services into.</param>
    /// <param name="winUIContext">The WinUI context instance to register.</param>
    private static void RegisterWinUIHostingServices(IServiceCollection services, IWinUIContext winUIContext) =>
        _ = services
            .AddSingleton(winUIContext)
            .AddSingleton(static serviceProvider => new WinUIThread(serviceProvider))
            .AddHostedService(static serviceProvider => new WinUIHostedService(
                serviceProvider.GetRequiredService<ILogger<WinUIHostedService>>(),
                serviceProvider.GetRequiredService<WinUIThread>(),
                serviceProvider.GetRequiredService<IWinUIContext>()));

    /// <summary>Registers the WinUI application type.</summary>
    /// <param name="services">The service collection to register services into.</param>
    /// <param name="appType">The WinUI application type to register.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void RegisterWinUIApplication(
        IServiceCollection services,
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] Type appType) =>
        UiServiceRegistration.AddApplication(
            services,
            appType,
            null,
            null,
            typeof(Application),
            "The registered WinUI application type must inherit Microsoft.UI.Xaml.Application.",
            nameof(appType));

    /// <summary>Provides extension members for this receiver.</summary>
    /// <param name="hostBuilder">The receiver instance.</param>
    extension(IHostApplicationBuilder hostBuilder)
    {
        /// <summary>Configures WinUI integration for the application by registering the specified application and window types with the host builder.</summary>
        /// <param name="applicationType">The type of the WinUI application to register. Must inherit from <see cref="Application"/>.</param>
        /// <param name="windowType">The type of the main window to use for the application. Must inherit from <see cref="Window"/>.</param>
        /// <returns>The same <see cref="IHostApplicationBuilder"/> instance for chaining further configuration.</returns>
        /// <exception cref="ArgumentNullException">Thrown if <paramref name="hostBuilder"/> is <see langword="null"/>.</exception>
        /// <exception cref="ArgumentException">
        /// Thrown if <paramref name="applicationType"/> does not inherit from <see cref="Application"/> or if
        /// <paramref name="windowType"/> does not inherit from <see cref="Window"/>.
        /// </exception>
        /// <remarks>This method registers the WinUI application and window types as singletons in the dependency
        /// injection container and sets up the necessary WinUI hosting services. Call this method before building the host
        /// to ensure proper WinUI initialization.</remarks>
        public IHostApplicationBuilder ConfigureWinUI(
            [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] Type applicationType,
            [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] Type windowType)
        {
            ArgumentExceptionHelper.ThrowIfNull(hostBuilder);

            ValidateApplicationType(applicationType);
            ValidateWindowType(windowType);

            if (!TryRetrieveWinUIContext(hostBuilder.Properties, out var winUIContext))
            {
                RegisterWinUIHostingServices(hostBuilder.Services, winUIContext);
            }

            winUIContext.AppWindowType = windowType;
            winUIContext.IsLifetimeLinked = true;

            RegisterWinUIApplication(hostBuilder.Services, applicationType);

            return hostBuilder;
        }
    }

    /// <summary>Provides extension members for this receiver.</summary>
    /// <param name="hostBuilder">The receiver instance.</param>
    extension(IHostBuilder hostBuilder)
    {
        /// <summary>Configures WinUI support for the specified application and main window types within the host builder.</summary>
        /// <param name="applicationType">The type of the WinUI application to configure. Must inherit from <see cref="Application"/>.</param>
        /// <param name="windowType">The type of the main window for the application. Must inherit from <see cref="Window"/>.</param>
        /// <returns>The same <see cref="IHostBuilder"/> instance for chaining, or <see langword="null"/> if <paramref
        /// name="hostBuilder"/> is null.</returns>
        /// <exception cref="ArgumentException">
        /// Thrown if <paramref name="applicationType"/> does not inherit from <see cref="Application"/> or if
        /// <paramref name="windowType"/> does not inherit from <see cref="Window"/>.
        /// </exception>
        /// <remarks>This method registers the WinUI application and main window types with the dependency
        /// injection container and links the application lifetime to the host. Call this method before building the host to
        /// ensure proper WinUI integration.</remarks>
        public IHostBuilder? ConfigureWinUI(
            [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] Type applicationType,
            [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] Type windowType)
        {
            if (hostBuilder is null)
            {
                return null;
            }

            ValidateApplicationType(applicationType);
            ValidateWindowType(windowType);

            _ = hostBuilder.ConfigureServices((context, serviceCollection) =>
            {
                if (!TryRetrieveWinUIContext(hostBuilder.Properties, out var winUIContext))
                {
                    RegisterWinUIHostingServices(serviceCollection, winUIContext);
                }

                winUIContext.AppWindowType = windowType;
                winUIContext.IsLifetimeLinked = true;
            });

            _ = hostBuilder.ConfigureServices((context, serviceCollection) => RegisterWinUIApplication(serviceCollection, applicationType));

            return hostBuilder;
        }
    }

    /// <summary>Validates that the supplied type can be used as a WinUI application.</summary>
    /// <param name="applicationType">The application type to validate.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="applicationType"/> is null.</exception>
    /// <exception cref="ArgumentException">Thrown when <paramref name="applicationType"/> does not derive from <see cref="Application"/>.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void ValidateApplicationType(Type applicationType) =>
        UiTypeRequirement.Require(applicationType, typeof(Application), "The registered WinUI application type must inherit Microsoft.UI.Xaml.Application.", nameof(applicationType));

    /// <summary>Validates that the supplied type can be used as a WinUI window.</summary>
    /// <param name="windowType">The window type to validate.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="windowType"/> is null.</exception>
    /// <exception cref="ArgumentException">Thrown when <paramref name="windowType"/> does not derive from <see cref="Window"/>.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void ValidateWindowType(Type windowType) =>
        UiTypeRequirement.Require(windowType, typeof(Window), "The registered WinUI window type must inherit Microsoft.UI.Xaml.Window.", nameof(windowType));
}
