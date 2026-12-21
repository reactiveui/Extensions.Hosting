# HyperPresentation

Package: `ReactiveUI.Hosting.Extensions.HyperPresentation`

Namespace: `ReactiveUI.Hosting.Extensions.HyperPresentation`

[HyperPresentation](https://github.com/glennawatson/HyperPresentation) is a UI framework for Linux, Windows and macOS.
It draws its own controls and needs no XAML, GTK or Qt.
This package runs a HyperPresentation window inside the Generic Host.
The window's shell and services then come from the host's dependency injection, and the window can use the host's configuration and logging.

The package targets `net10.0` and `net11.0`, the same as HyperPresentation.

## How the window runs

The window runs on the thread that starts the host.
The host's start returns once the window closes.

This matters on macOS.
AppKit, the macOS UI library, only answers on the process's main thread.
So call `host.Run()` from a synchronous `Main`, before any `await`.
Register HyperPresentation last, so the other hosted services start before the window takes over the thread.

When the host is told to stop while the window is open, the window closes on its own thread.

## API

| API | Description |
| --- | --- |
| `ConfigureHyperPresentation(openWindow, windowOptions)` | Opens a window showing the registered `IHyperPresentationShell` when the host starts. `openWindow` opens the platform window, usually with the app head's `PlatformHost.OpenWindow`. `windowOptions` gives the window's title, size and look. Available on both builder styles. Calling it twice for one host throws `InvalidOperationException`. |
| `UseHyperPresentationLifetime()` | Stops the host when the window closes. Call it after `ConfigureHyperPresentation`; otherwise it throws `NotSupportedException`. |
| `IHyperPresentationShell.Content` | The root element of the window. Register one shell in the service collection. |
| `IHyperPresentationService.Initialize(UiWindow)` | Runs on the window thread once the window is open and before it reads events. Register any number. |
| `IHyperPresentationContext.Window` | The running `UiWindow`, or `null` before it opens and after it closes. |
| `IHyperPresentationContext.IsRunning` / `IsLifetimeLinked` | Whether the window runs, and whether closing it stops the host. |

## Example

The app head references its system's platform package, such as `HyperPresentation.Platform.Linux`.
That package declares `PlatformHost`.

```csharp
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Hosting;
using HyperPresentation.Platform;
using HyperPresentation.Windowing.Rendering;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using ReactiveUI.Hosting.Extensions.HyperPresentation;

public static class Program
{
    public static void Main(string[] args)
    {
        var builder = Host.CreateApplicationBuilder(args);
        builder.Services.AddSingleton<SettingsViewModel>();
        builder.Services.AddSingleton<IHyperPresentationShell, SettingsShell>();

        builder.ConfigureHyperPresentation(
                static _ => PlatformHost.OpenWindow("my-app", RenderBackendPreference.Gpu, null),
                static _ => new UiWindowOptions("Settings", 560, 520) { Media = PlatformHost.CreateMedia() })
            .UseHyperPresentationLifetime();

        builder.Build().Run();
    }
}

public sealed class SettingsShell : IHyperPresentationShell, IDisposable
{
    private readonly SettingsView _view = new(); // generated from SettingsView.ui.json
    private readonly IDisposable _bindings;

    public SettingsShell(SettingsViewModel model) => _bindings = _view.Bind(model);

    public IElement Content => _view.Content;

    public void Dispose()
    {
        _bindings.Dispose();
        _view.Dispose();
    }
}
```

## Window services

Use `IHyperPresentationService` for work that needs the open window, such as following its events or showing a first-run message.

```csharp
public sealed class TitleService(IHostEnvironment environment) : IHyperPresentationService
{
    // Runs on the window thread. Use window.Context.Sequencer to bring other threads' work back to it.
    public void Initialize(UiWindow window) => window.Title = $"Settings ({environment.EnvironmentName})";
}

builder.Services.AddSingleton<IHyperPresentationService, TitleService>();
```
