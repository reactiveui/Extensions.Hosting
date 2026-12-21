# MAUI

Package: `ReactiveUI.Hosting.Extensions.Maui`

Namespace: `ReactiveUI.Hosting.Extensions.Maui`

## API

| API | Description |
| --- | --- |
| `ConfigureMaui()` / `ConfigureMaui(Action<IMauiBuilder>? configureDelegate)` | Creates/configures `MauiAppBuilder` and registers MAUI context, startup, and hosted services. It does not eagerly build a `MauiApp`. Available on both builder styles. |
| `UseMauiLifetime()` | Links host shutdown to the MAUI lifetime. |
| `ConfigureMauiShell(typeof(TShell))` | Registers a singleton shell page where `TShell : Page, IMauiShell`. |
| `IMauiBuilder.AddSingletonPage(typeof(TPage))` | Registers a MAUI `Page` as a singleton. If it implements `IMauiShell`, it is also registered as the shell. |
| `IMauiBuilder.UseMauiApp(Func<IServiceProvider, TApplication> applicationFactory)` / `(Func<IServiceProvider, TApplication> applicationFactory, Action<MauiAppBuilder>? configureMauiApp)` | Registers a MAUI application factory and optionally configures the underlying builder. |
| `IMauiBuilder.UseMauiApp(TApplication currentApplication)` / `(TApplication currentApplication, Action<MauiAppBuilder>? configureMauiApp)` | Registers an existing MAUI application and optionally configures the underlying builder. |
| `IMauiBuilder.ConfigureContext(Action<IMauiContext> configureAction)` | Customizes the MAUI context. |
| `IMauiBuilder.ApplicationType` / `Application` | Configured application type and optional existing application instance. |
| `IMauiBuilder.PageTypes` | Ordered list of singleton pages to register. |
| `IMauiBuilder.ConfigureContextAction` | Context callback recorded by the fluent builder. |
| `IMauiBuilder.MauiAppBuilder` | Underlying MAUI builder for fonts, handlers, services, and app configuration. |
| `IMauiContext.MauiApplication` | Current MAUI application. |
| `IMauiContext.Dispatcher` | MAUI dispatcher. |
| `IMauiService.Initialize(Application)` | Initializes a registered service on the MAUI UI thread after application creation. |
| `IMauiShell : IView` | Shell contract; normal implementations derive from `Page` or `Shell`. |
| `MauiThread(IServiceProvider)` | Public platform adapter constructed automatically by `ConfigureMaui`. |
| `MauiHostedService(ILogger<MauiHostedService>, MauiThread, IMauiContext)` | Hosted lifetime service constructed automatically by DI. |
| `MauiHostedService.StartAsync` / `StopAsync` | Starts MAUI through the configured dispatcher and dispatches `Application.Quit()` during host shutdown. |

## Example

```csharp
using Microsoft.Extensions.Hosting;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Hosting;
using ReactiveUI.Hosting.Extensions.Maui;

public static class MauiProgram
{
    public static IHost CreateHost()
    {
        return Host.CreateDefaultBuilder()
            .ConfigureMaui(maui =>
            {
                maui.UseMauiApp(static _ => new App(), builder =>
                {
                    builder.ConfigureFonts(fonts =>
                    {
                        fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    });
                });

                maui.AddSingletonPage(typeof(AppShell));
            })
            .UseMauiLifetime()
            .Build();
    }
}

public sealed class AppShell : Shell, IMauiShell
{
}
```

MAUI application construction is deferred to UI startup. Configure `IMauiBuilder`
before `Build` and do not expect an eagerly built `MauiApp` immediately after
`ConfigureMaui`. A pre-cancelled start is skipped. For a running app, shutdown throws
`InvalidOperationException` when the dispatcher is absent or rejects the quit
callback, and honors cancellation before and while awaiting that callback.
