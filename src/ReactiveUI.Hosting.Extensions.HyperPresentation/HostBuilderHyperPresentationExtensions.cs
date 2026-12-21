// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using HyperPresentation.Controls.Hosting;
using HyperPresentation.Windowing.Windows;
using Microsoft.Extensions.Hosting;
using ReactiveUI.Hosting.Extensions.HyperPresentation.Internals;

namespace ReactiveUI.Hosting.Extensions.HyperPresentation;

/// <summary>Runs a HyperPresentation window in a generic host.</summary>
/// <remarks>
/// The window runs on the thread that starts the host and the start returns once the window closes. Call <c>host.Run()</c> from a
/// synchronous <c>Main</c>, before any <c>await</c>, because macOS only answers on the process's main thread.
/// </remarks>
public static class HostBuilderHyperPresentationExtensions
{
    /// <summary>Provides extension members for this receiver.</summary>
    /// <param name="hostApplicationBuilder">The receiver instance.</param>
    extension(IHostApplicationBuilder hostApplicationBuilder)
    {
        /// <summary>Opens a HyperPresentation window showing the registered <see cref="IHyperPresentationShell"/> when the host starts.</summary>
        /// <param name="openWindow">Opens the platform window, usually with the app head's <c>PlatformHost.OpenWindow</c>.</param>
        /// <param name="windowOptions">Gives how the window opens and looks.</param>
        /// <returns>The same builder, for chaining.</returns>
        /// <exception cref="ArgumentNullException">An argument is <see langword="null"/>.</exception>
        /// <exception cref="InvalidOperationException">HyperPresentation is already configured for this host.</exception>
        public IHostApplicationBuilder ConfigureHyperPresentation(
            Func<IServiceProvider, AccessibleWindow> openWindow,
            Func<IServiceProvider, UiWindowOptions> windowOptions)
        {
            ArgumentExceptionHelper.ThrowIfNull(hostApplicationBuilder);
            ArgumentExceptionHelper.ThrowIfNull(openWindow);
            ArgumentExceptionHelper.ThrowIfNull(windowOptions);

            HyperPresentationRegistration.Configure(hostApplicationBuilder.Properties, hostApplicationBuilder.Services, new(openWindow, windowOptions));
            return hostApplicationBuilder;
        }

        /// <summary>Stops the host when the HyperPresentation window closes.</summary>
        /// <returns>The same builder, for chaining.</returns>
        /// <exception cref="ArgumentNullException">The builder is <see langword="null"/>.</exception>
        /// <exception cref="NotSupportedException"><c>ConfigureHyperPresentation</c> was not called first.</exception>
        public IHostApplicationBuilder UseHyperPresentationLifetime()
        {
            ArgumentExceptionHelper.ThrowIfNull(hostApplicationBuilder);

            HyperPresentationRegistration.LinkLifetime(hostApplicationBuilder.Properties);
            return hostApplicationBuilder;
        }
    }

    /// <summary>Provides extension members for this receiver.</summary>
    /// <param name="hostBuilder">The receiver instance.</param>
    extension(IHostBuilder hostBuilder)
    {
        /// <summary>Opens a HyperPresentation window showing the registered <see cref="IHyperPresentationShell"/> when the host starts.</summary>
        /// <param name="openWindow">Opens the platform window, usually with the app head's <c>PlatformHost.OpenWindow</c>.</param>
        /// <param name="windowOptions">Gives how the window opens and looks.</param>
        /// <returns>The same builder, for chaining.</returns>
        /// <exception cref="ArgumentNullException">An argument is <see langword="null"/>.</exception>
        public IHostBuilder ConfigureHyperPresentation(
            Func<IServiceProvider, AccessibleWindow> openWindow,
            Func<IServiceProvider, UiWindowOptions> windowOptions)
        {
            ArgumentExceptionHelper.ThrowIfNull(hostBuilder);
            ArgumentExceptionHelper.ThrowIfNull(openWindow);
            ArgumentExceptionHelper.ThrowIfNull(windowOptions);

            var setup = new HyperPresentationWindowSetup(openWindow, windowOptions);
            return hostBuilder.ConfigureServices((_, services) => HyperPresentationRegistration.Configure(hostBuilder.Properties, services, setup));
        }

        /// <summary>Stops the host when the HyperPresentation window closes. Call it after <c>ConfigureHyperPresentation</c>.</summary>
        /// <returns>The same builder, for chaining.</returns>
        /// <exception cref="ArgumentNullException">The builder is <see langword="null"/>.</exception>
        public IHostBuilder UseHyperPresentationLifetime()
        {
            ArgumentExceptionHelper.ThrowIfNull(hostBuilder);

            return hostBuilder.ConfigureServices((_, _) => HyperPresentationRegistration.LinkLifetime(hostBuilder.Properties));
        }
    }
}
