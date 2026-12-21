// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using HyperPresentation.App;
using HyperPresentation.Controls.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using ReactiveUI.Hosting.Extensions.UiThread;

namespace ReactiveUI.Hosting.Extensions.HyperPresentation.Internals;

/// <summary>
/// Opens the HyperPresentation window and reads its events on the thread that starts the host. macOS only answers on the
/// process's main thread, so the window never moves to a thread of its own.
/// </summary>
/// <param name="serviceProvider">The host's services.</param>
/// <param name="context">The context that holds the running window.</param>
/// <param name="setup">How the window opens.</param>
internal sealed class HyperPresentationThread(IServiceProvider serviceProvider, HyperPresentationContext context, HyperPresentationWindowSetup setup)
    : BaseUiThread<IHyperPresentationContext>(serviceProvider, useDedicatedUiThread: false), IUiThreadStarter
{
    /// <inheritdoc />
    protected override void PreUiThreadStart()
    {
    }

    /// <inheritdoc />
    protected override void UiThreadStart()
    {
        try
        {
            RunWindow();
        }
        finally
        {
            HandleApplicationExit();
        }
    }

    /// <summary>Asks a window to close from any thread. The close runs on the window's own thread, which the post wakes.</summary>
    /// <param name="state">The <see cref="UiWindow"/> to close.</param>
    private static void PostClose(object? state)
    {
        var window = (UiWindow)state!;
        window.Context.Post(static closing => ((UiWindow)closing!).Close(), window);
    }

    /// <summary>Opens the window, sets up the window services, and reads events until the window closes.</summary>
    private void RunWindow()
    {
        var shell = ServiceProvider.GetRequiredService<IHyperPresentationShell>();
        var options = setup.WindowOptions(ServiceProvider);
        using var window = UiApp.Attach(setup.OpenWindow(ServiceProvider), shell.Content, options);
        context.Window = window;
        try
        {
            // The host's stop arrives on another thread while this one reads the window's events.
            using var stopping = ServiceProvider.GetRequiredService<IHostApplicationLifetime>().ApplicationStopping.UnsafeRegister(PostClose, window);
            foreach (var service in ServiceProvider.GetServices<IHyperPresentationService>())
            {
                service.Initialize(window);
            }

            window.Run();
        }
        finally
        {
            context.Window = null;
        }
    }
}
