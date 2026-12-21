// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Microsoft.Extensions.DependencyInjection;
using ReactiveUI.Hosting.Extensions.UiThread;

namespace ReactiveUI.Hosting.Extensions.Avalonia.Internals;

/// <summary>Manages the Avalonia UI thread and application lifetime for desktop applications, ensuring proper initialization and integration of Avalonia services and shell windows.</summary>
/// <param name="serviceProvider">The service provider used to resolve application services and dependencies required by the UI thread.</param>
/// <param name="appBuilder">The application builder used to configure and set up the Avalonia application before the UI thread starts.</param>
/// <remarks>This class is responsible for starting the Avalonia UI thread, initializing the application lifetime,
/// and registering Avalonia-specific services. It ensures that the application is properly set up and that any shell
/// windows are displayed according to the application's startup configuration.</remarks>
public class AvaloniaThread(IServiceProvider serviceProvider, AppBuilder appBuilder) : BaseUiThread<IAvaloniaContext>(serviceProvider, useDedicatedUiThread: false), IUiThreadStarter
{
    /// <inheritdoc />
    protected override void PreUiThreadStart()
    {
    }

    /// <inheritdoc />
    protected override void UiThreadStart()
    {
        _ = appBuilder.StartWithClassicDesktopLifetime([], lifetime =>
        {
            lifetime.ShutdownMode = UiContext.ShutdownMode;
            UiContext.ApplicationLifetime = lifetime;

            lifetime.Exit += (s, e) => HandleApplicationExit();
            lifetime.Startup += (s, e) =>
            {
                UiContext.AvaloniaApplication = AvaloniaApplicationResolver.Resolve(Application.Current, ServiceProvider);

                foreach (var avaloniaService in ServiceProvider.GetServices<IAvaloniaService>())
                {
                    avaloniaService.Initialize(UiContext.AvaloniaApplication);
                }

                var shellWindows = new List<Window>();
                foreach (var shell in ServiceProvider.GetServices<IAvaloniaShell>())
                {
                    if (shell is Window window)
                    {
                        shellWindows.Add(window);
                    }
                }

                for (var i = 0; i < shellWindows.Count; i++)
                {
                    if (i == 0)
                    {
                        lifetime.MainWindow = shellWindows[i];
                    }

                    shellWindows[i].Show();
                }

                UiContext.IsRunning = true;
            };
        });

        HandleApplicationExit();
    }
}
