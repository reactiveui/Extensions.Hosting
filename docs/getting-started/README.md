# Getting started

How to pick packages, which target frameworks each one supports, and how the host builder styles and platform lifecycle fit together.

## Package Matrix

| Package | Main namespace | Purpose |
| --- | --- | --- |
| `ReactiveUI.Hosting.Extensions.MainUIThread` | `ReactiveUI.Hosting.Extensions.UiThread` | Shared UI context and UI-thread base types used by the platform host packages. |
| `ReactiveUI.Hosting.Extensions.Wpf` | `ReactiveUI.Hosting.Extensions.Wpf` | WPF host integration, application/window registration, and WPF lifetime linking. |
| `ReactiveUI.Hosting.Extensions.WinForms` | `ReactiveUI.Hosting.Extensions.WinForms` | WinForms host integration, form/shell registration, and WinForms lifetime linking. |
| `ReactiveUI.Hosting.Extensions.WinUI` | `ReactiveUI.Hosting.Extensions.WinUI` | WinUI host integration for `Application` and main `Window` types. |
| `ReactiveUI.Hosting.Extensions.Avalonia` | `ReactiveUI.Hosting.Extensions.Avalonia` | Avalonia host integration, `AppBuilder` configuration, application/window registration, and Avalonia lifetime linking. |
| `ReactiveUI.Hosting.Extensions.HyperPresentation` | `ReactiveUI.Hosting.Extensions.HyperPresentation` | HyperPresentation host integration: runs a `UiWindow` for the registered shell on the starting thread, with window services and lifetime linking. |
| `ReactiveUI.Hosting.Extensions.Maui` | `ReactiveUI.Hosting.Extensions.Maui` | .NET MAUI host integration, `MauiAppBuilder` configuration, application/page registration, and MAUI lifetime linking. |
| `ReactiveUI.Hosting.Extensions.SingleInstance` | `ReactiveUI.Hosting.Extensions.AppServices` | Mutex-backed single-instance enforcement and direct named resource mutex helpers. |
| `ReactiveUI.Hosting.Extensions.Plugins` | `ReactiveUI.Hosting.Extensions.Plugins` | Plug-in discovery, assembly loading, ordering, and hosted-service plug-in base types. |
| `ReactiveUI.Hosting.Extensions.Plugins.Reactive` | `ReactiveUI.Hosting.Extensions.Reactive.Plugins` | Reactive package variant of the plug-in API with the same source and API shape. |
| `ReactiveUI.Hosting.Extensions.PluginService` | `ReactiveUI.Hosting.Extensions.PluginService` | Service-host bootstrapper, plug-in service discovery defaults, and `ServiceBase` lifetime support. |
| `ReactiveUI.Hosting.Extensions.PluginService.Reactive` | `ReactiveUI.Hosting.Extensions.Reactive.PluginService` | Reactive package variant of the service-host API, referencing `ReactiveUI.Hosting.Extensions.Plugins.Reactive`. |
| `ReactiveUI.Hosting.Extensions.ReactiveUI.Wpf` | `ReactiveUI.Hosting.Extensions.Wpf` | ReactiveUI/Splat integration for WPF using the standard ReactiveUI package set. |
| `ReactiveUI.Hosting.Extensions.ReactiveUI.Wpf.Reactive` | `ReactiveUI.Hosting.Extensions.Reactive.Wpf` | Reactive package variant of the WPF ReactiveUI/Splat integration. |
| `ReactiveUI.Hosting.Extensions.ReactiveUI.WinForms` | `ReactiveUI.Hosting.Extensions.WinForms` | ReactiveUI/Splat integration for WinForms. |
| `ReactiveUI.Hosting.Extensions.ReactiveUI.WinForms.Reactive` | `ReactiveUI.Hosting.Extensions.Reactive.WinForms` | Reactive package variant of the WinForms ReactiveUI/Splat integration. |
| `ReactiveUI.Hosting.Extensions.ReactiveUI.WinUI` | `ReactiveUI.Hosting.Extensions.WinUI` | ReactiveUI/Splat integration for WinUI. |
| `ReactiveUI.Hosting.Extensions.ReactiveUI.WinUI.Reactive` | `ReactiveUI.Hosting.Extensions.Reactive.WinUI` | Reactive package variant of the WinUI ReactiveUI/Splat integration. |
| `ReactiveUI.Hosting.Extensions.ReactiveUI.Avalonia` | `ReactiveUI.Hosting.Extensions.Avalonia` | ReactiveUI/Splat integration for Avalonia. |
| `ReactiveUI.Hosting.Extensions.ReactiveUI.Avalonia.Reactive` | `ReactiveUI.Hosting.Extensions.Reactive.Avalonia` | Reactive package variant of the Avalonia ReactiveUI/Splat integration. |
| `ReactiveUI.Hosting.Extensions.ReactiveUI.Maui` | `ReactiveUI.Hosting.Extensions.Maui` | ReactiveUI/Splat integration for .NET MAUI. |
| `ReactiveUI.Hosting.Extensions.ReactiveUI.Maui.Reactive` | `ReactiveUI.Hosting.Extensions.Reactive.Maui` | Reactive package variant of the MAUI ReactiveUI/Splat integration. |
| `ReactiveUI.Hosting.Extensions.Identity.EntityFrameworkCore.SqlServer` | `ReactiveUI.Hosting.Extensions.Identity.EntityFrameworkCore` | SQL Server DbContext and ASP.NET Core Identity registration helpers. |
| `ReactiveUI.Hosting.Extensions.Identity.EntityFrameworkCore.Sqlite` | `ReactiveUI.Hosting.Extensions.Identity.EntityFrameworkCore.Sqlite` | SQLite DbContext and ASP.NET Core Identity registration helpers. |
| `ReactiveUI.Hosting.Extensions.Logging.Log4Net` | `ReactiveUI.Hosting.Extensions.Logging` | Microsoft.Extensions.Logging provider backed by log4net, including scopes, configuration overrides, and custom event/level adapters. |

Install only the feature packages that the application uses. The platform packages
already reference `ReactiveUI.Hosting.Extensions.MainUIThread`; reference that shared package
directly only when building a new UI adapter.

```bash
dotnet add package ReactiveUI.Hosting.Extensions.Wpf
dotnet add package ReactiveUI.Hosting.Extensions.ReactiveUI.Wpf
dotnet add package ReactiveUI.Hosting.Extensions.SingleInstance
```

Replace the platform names in this example for WinForms, WinUI, Avalonia, or MAUI.
Use matching versions for all `ReactiveUI.Hosting.Extensions.*` packages in an application.

## Normal And Reactive Packages

The normal packages use the standard `ReactiveUI.Hosting.Extensions.*` namespaces. The `.Reactive` packages are source-linked sibling projects compiled with `REACTIVE_SHIM` and use `ReactiveUI.Hosting.Extensions.Reactive.*` namespaces where a namespace split is needed.

Use the normal packages when the application uses the standard ReactiveUI/ReactiveUI.Primitives package set. Use the `.Reactive` packages when the application uses `ReactiveUI.Primitives.*.Reactive` or `ReactiveUI.*.Reactive` packages. The hosting APIs are intentionally the same; migration usually means changing the package reference and namespace.

Do not add direct Rx.NET package references to application projects for this repository's hosting APIs. Use the ReactiveUI.Primitives package family, and use the `.Reactive` package variants only when a reactive bridge package is required. The Reactive Avalonia and WPF example applications use the normal packages and do not require System.Reactive.

```xml
<ItemGroup>
  <PackageReference Include="ReactiveUI.Hosting.Extensions.Plugins" />
  <PackageReference Include="ReactiveUI.Hosting.Extensions.ReactiveUI.Wpf" />
</ItemGroup>
```

```xml
<ItemGroup>
  <PackageReference Include="ReactiveUI.Hosting.Extensions.Plugins.Reactive" />
  <PackageReference Include="ReactiveUI.Hosting.Extensions.ReactiveUI.Wpf.Reactive" />
</ItemGroup>
```

```csharp
// Normal packages
using ReactiveUI.Hosting.Extensions.Plugins;
using ReactiveUI.Hosting.Extensions.Wpf;

// Reactive packages: the bridge moves to the Reactive namespace; the WPF host stays the same
using ReactiveUI.Hosting.Extensions.Reactive.Plugins;
using ReactiveUI.Hosting.Extensions.Reactive.Wpf;
using ReactiveUI.Hosting.Extensions.Wpf;
```

For ReactiveUI.Primitives application code, project-file using aliases keep view models small and avoid repeated namespace noise:

```xml
<ItemGroup>
  <Using Include="ReactiveUI.Primitives" />
  <Using Include="ReactiveUI.Primitives.RxVoid" Alias="Unit" />
  <Using Include="ReactiveUI.Primitives.Signals" />
</ItemGroup>
```

## Target Frameworks

The libraries target .NET Framework 4.7 and later where the platform supports it, .NET 10 and .NET 11, and Windows-specific TFMs for desktop packages.

| Area | Target frameworks |
| --- | --- |
| Shared, plug-ins, single instance | `net47`, `net471`, `net472`, `net48`, `net481`, `net10.0`, `net11.0` |
| WPF, WinForms, PluginService | .NET Framework TFMs plus `net10.0-windows`, `net11.0-windows` |
| ReactiveUI WPF/WinForms | .NET Framework TFMs plus `net10.0-windows10.0.19041.0`, `net11.0-windows10.0.19041.0` |
| WinUI and ReactiveUI WinUI | `net10.0-windows10.0.19041.0`, `net11.0-windows10.0.19041.0` |
| Avalonia and ReactiveUI Avalonia | `net10.0`, `net11.0` |
| HyperPresentation | `net10.0`, `net11.0` |
| MAUI and ReactiveUI MAUI | `net10.0`, `net11.0`, plus Android, iOS, tvOS, Mac Catalyst, macOS and Windows 10.0.19041.0 for each |
| Identity EF Core helpers | `net10.0`, `net11.0` |
| Log4Net | .NET Framework TFMs plus `net10.0`, `net11.0` |

Avalonia 12, HyperPresentation, .NET MAUI, the Windows App SDK and EF Core 10 do not ship .NET Framework
builds, so those packages cannot target `net4x`.

## Host Builder Styles

Most packages support both Generic Host builder styles:

```csharp
using Microsoft.Extensions.Hosting;

var host = new HostBuilder()
    .ConfigureServices(services =>
    {
        // Classic IHostBuilder configuration.
    })
    .Build();
```

```csharp
using Microsoft.Extensions.Hosting;

var builder = Host.CreateApplicationBuilder(args);

// Modern IHostApplicationBuilder configuration.

using var host = builder.Build();
await host.RunAsync().ConfigureAwait(false);
```

The extension methods are fluent. Platform packages register a context, a UI-thread
adapter, and an `IHostedService` that starts the UI loop with the host. These framework
hosted-service types are public for composition and testing, but applications normally
let `Configure*` register them rather than registering them a second time.

### Configuration Order

1. Add application services and, when needed, call
   `ConfigureSplatForMicrosoftDependencyResolver()`.
2. Call the platform `Configure*` method.
3. Call the matching `Use*Lifetime` method where one exists.
4. Build the host once.
5. Call `MapSplatLocator` on the built host when Splat needs the final service provider.
6. Run and dispose the host.

`UseWpfLifetime` and `UseAvaloniaLifetime` throw `NotSupportedException` when invoked
before their matching `Configure*` method. WinUI installs its hosted lifetime from
`ConfigureWinUI(typeof(TApp), typeof(TAppWindow))`; there is no `UseWinUILifetime` method.

### Shared Platform Lifecycle

Every platform context inherits `IUiContext.IsRunning` and
`IUiContext.IsLifetimeLinked`. `IsRunning` becomes `true` when platform startup is
complete. When lifetime linking is enabled, UI exit requests
`IHostApplicationLifetime.StopApplication()`. Host shutdown dispatches the matching UI
exit operation when the context is still running.

Register platform services to perform UI-thread initialization after the platform
application has been created:

| Platform | UI-thread initialization contract |
| --- | --- |
| WPF | `IWpfService.Initialize(System.Windows.Application)` |
| WinForms | `IWinFormsService.Initialize()` |
| WinUI | `IWinUIService.Initialize(Microsoft.UI.Xaml.Application)` |
| Avalonia | `IAvaloniaService.Initialize(Avalonia.Application)` |
| MAUI | `IMauiService.Initialize(Microsoft.Maui.Controls.Application)` |

```csharp
using Microsoft.Extensions.DependencyInjection;
using ReactiveUI.Hosting.Extensions.Wpf;

public sealed class ThemeInitializer : IWpfService
{
    public void Initialize(System.Windows.Application application)
    {
        application.Resources["AccentBrush"] =
            new System.Windows.Media.SolidColorBrush(
                System.Windows.Media.Colors.CornflowerBlue);
    }
}

builder.Services.AddSingleton<IWpfService, ThemeInitializer>();
```

Keep `Initialize` work short and non-blocking because it runs on the UI thread.
Platform thread types in `*.Internals` are public for compatibility and advanced
adapter/testing scenarios. Treat them as framework-owned: prefer `Configure*` and do
not replace or double-register the context, thread, or hosted service in normal apps.

## Recommended Composition

The packages are designed to compose as small host extensions. A desktop app can combine single-instance enforcement, ReactiveUI/Splat, platform lifetime, and plug-in loading in one host.

```csharp
using Microsoft.Extensions.Hosting;
using ReactiveUI.Hosting.Extensions.AppServices;
using ReactiveUI.Hosting.Extensions.Plugins;
using ReactiveUI.Hosting.Extensions.Wpf;

var host = new HostBuilder()
    .ConfigureSplatForMicrosoftDependencyResolver()
    .ConfigureSingleInstance("{1E938C68-6B3E-4105-BE52-2432FE80F19C}")
    .ConfigurePlugins(plugins =>
    {
        plugins?.AddScanDirectories(AppContext.BaseDirectory);
        plugins?.IncludePlugins("plugins/**/*.dll");
    })
    .ConfigureWpf(wpf => wpf.UseApplication(typeof(App)).UseWindow(typeof(MainWindow)))
    .UseWpfLifetime()
    .Build();

await host.RunAsync().ConfigureAwait(false);
```
