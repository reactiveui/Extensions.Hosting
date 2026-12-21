---
name: reactiveui-hosting-extensions
description: Configure, compose, troubleshoot and migrate ReactiveUI.Hosting.Extensions packages for Generic Host applications. Use for WPF, WinForms, WinUI, Avalonia, MAUI, HyperPresentation, ReactiveUI/Splat, single-instance enforcement, plug-ins, Windows service hosting, normal versus .Reactive package selection, and upgrades from the CP.Extensions.Hosting packages.
---

# ReactiveUI.Hosting.Extensions

Use this skill when a project references a `ReactiveUI.Hosting.Extensions.*` package or needs a
Microsoft Generic Host around a desktop UI, plug-in system, or Windows service.

Read the guide for the feature before changing code. The guides in
https://github.com/reactiveui/Extensions.Hosting/tree/main/docs hold the complete API
tables, platform recipes and exceptions. Treat the installed package version and the
project's target framework as authoritative.

## Select packages

Choose one platform host when the application owns a UI:

| Application | Host package | Optional ReactiveUI/Splat bridge |
| --- | --- | --- |
| WPF | `ReactiveUI.Hosting.Extensions.Wpf` | `ReactiveUI.Hosting.Extensions.ReactiveUI.Wpf` |
| WinForms | `ReactiveUI.Hosting.Extensions.WinForms` | `ReactiveUI.Hosting.Extensions.ReactiveUI.WinForms` |
| WinUI | `ReactiveUI.Hosting.Extensions.WinUI` | `ReactiveUI.Hosting.Extensions.ReactiveUI.WinUI` |
| Avalonia | `ReactiveUI.Hosting.Extensions.Avalonia` | `ReactiveUI.Hosting.Extensions.ReactiveUI.Avalonia` |
| MAUI | `ReactiveUI.Hosting.Extensions.Maui` | `ReactiveUI.Hosting.Extensions.ReactiveUI.Maui` |
| HyperPresentation | `ReactiveUI.Hosting.Extensions.HyperPresentation` | None |

Add supporting packages only for features that are used:

- `ReactiveUI.Hosting.Extensions.SingleInstance` for mutex-backed single-instance enforcement.
- `ReactiveUI.Hosting.Extensions.Plugins` for plug-in discovery and hosted-service plug-ins.
- `ReactiveUI.Hosting.Extensions.PluginService` for console or Windows service plug-in hosts.
- `ReactiveUI.Hosting.Extensions.Identity.EntityFrameworkCore.SqlServer` or `.Sqlite` for
  database and Identity registration.

Do not reference `ReactiveUI.Hosting.Extensions.MainUIThread` directly unless implementing a
new platform adapter.

## Choose the normal or `.Reactive` family

Use normal packages with the normal ReactiveUI and ReactiveUI.Primitives family.
Select the `.Reactive` variant for plug-in, PluginService, or ReactiveUI bridge
features when that project and its plug-ins use the
`ReactiveUI.Primitives.*.Reactive` or `ReactiveUI.*.Reactive` dependency family. A UI
bridge is not required for `Plugins.Reactive` or `PluginService.Reactive`.

| Normal | `.Reactive` |
| --- | --- |
| `ReactiveUI.Hosting.Extensions.Plugins` | `ReactiveUI.Hosting.Extensions.Plugins.Reactive` |
| `ReactiveUI.Hosting.Extensions.PluginService` | `ReactiveUI.Hosting.Extensions.PluginService.Reactive` |
| `ReactiveUI.Hosting.Extensions.ReactiveUI.<Platform>` | `ReactiveUI.Hosting.Extensions.ReactiveUI.<Platform>.Reactive` |
| `ReactiveUI.Hosting.Extensions.Plugins` | `ReactiveUI.Hosting.Extensions.Reactive.Plugins` |
| `ReactiveUI.Hosting.Extensions.PluginService` | `ReactiveUI.Hosting.Extensions.Reactive.PluginService` |
| `ReactiveUI.Hosting.Extensions.<Platform>` (bridge namespace) | `ReactiveUI.Hosting.Extensions.Reactive.<Platform>` |

Platform hosts (`ReactiveUI.Hosting.Extensions.Wpf`, `.WinForms`, `.WinUI`, `.Avalonia`,
`.Maui`), `ReactiveUI.Hosting.Extensions.SingleInstance`,
`ReactiveUI.Hosting.Extensions.MainUIThread`, Identity helpers, and Log4Net have no
`.Reactive` siblings. Keep those normal packages even when using a `.Reactive` bridge
or plug-in package. For example, `ReactiveUI.Hosting.Extensions.ReactiveUI.Wpf.Reactive` still
uses `ReactiveUI.Hosting.Extensions.Wpf`.

Never mix normal and `.Reactive` variants of the same feature in one project.
Do not add direct Rx.NET references merely to use these hosting APIs.

## Compose the host

Apply configuration before the matching lifetime method, then build once:

```csharp
using Microsoft.Extensions.Hosting;
using ReactiveUI.Hosting.Extensions.AppServices;
using ReactiveUI.Hosting.Extensions.Wpf;

var builder = Host.CreateApplicationBuilder(args);

builder.ConfigureSingleInstance("Contoso.Desktop");
builder.ConfigureSplatForMicrosoftDependencyResolver();
builder.ConfigureWpf(wpf => wpf
    .UseApplication(typeof(App))
    .UseWindow(typeof(MainWindow)));
builder.UseWpfLifetime();

using var host = builder.Build();
host.MapSplatLocator(_ => { });
await host.RunAsync().ConfigureAwait(false);
```

Ordering rules:

1. Register application services and optional Splat integration.
2. Configure single-instance enforcement before platform-hosted services when used.
3. Call `ConfigureWpf`, `ConfigureWinForms`, `ConfigureWinUI`, `ConfigureAvalonia`,
   `ConfigureMaui`, or `ConfigureHyperPresentation`.
4. Call the matching `Use*Lifetime` method where the platform exposes one.
5. Build the host.
6. Call `MapSplatLocator` only on the built host.
7. Run and dispose the host.

`UseWpfLifetime`, `UseAvaloniaLifetime` and `UseHyperPresentationLifetime` throw when called before their matching
`Configure*` method. WinUI installs its hosted lifetime in `ConfigureWinUI`; it has no
`UseWinUILifetime` method.

## Initialize services on the UI thread

Register platform initialization services with DI. The host invokes them on the
platform UI thread:

```csharp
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

Equivalent contracts are `IWinFormsService`, `IWinUIService`, `IAvaloniaService`,
`IMauiService`, and `IHyperPresentationService`.

## ReactiveUI schedulers

Call the platform `ConfigureSplatForMicrosoftDependencyResolver()` extension. For WPF,
the host automatically binds `RxSchedulers.MainThreadScheduler` to the dispatcher owned by
the hosted application through an internal `IWpfService`.

Do not add or register `SchedulerRegistrar`. Do not use removed `RxApp` scheduler
workarounds.

## Plug-ins

Configure scan roots and explicit include patterns:

```csharp
builder.ConfigurePlugins(plugins =>
{
    plugins?.AddScanDirectories(AppContext.BaseDirectory);
    plugins?.IncludePlugins("plugins/**/*.Plugin.dll");
    plugins?.ExcludePlugins("plugins/**/*.Disabled.dll");
    plugins?.RequirePlugins();
});
```

Implement `IPlugin.ConfigureHost` to register services. Use `PluginOrderAttribute` for
deterministic order and `HostedServiceBase<T>` only when its application-lifetime
callbacks fit the service. `OnStarted()` runs once; implement bounded retry and
cancellation explicitly when needed.

Prefer `[RegisterPlugin]` on every plug-in class. The packages' source generator then
writes a public `GeneratedPluginProvider` (an `IPluginProvider`) at build time, which
scanning uses instead of creating each plug-in type by reflection, and
`builder.ConfigureGeneratedPlugins()` configures the project's plug-ins and those of the
plug-in assemblies it references with no reflection, which suits Native AOT. Both sit in
the `ReactiveUI.Hosting.Extensions.Plugins.Generated.<AssemblyName>` namespace, and the
generator injects no attribute types. A marked
class may be `internal` but needs a parameterless constructor. `RXHP001` reports a marked
class the generator cannot create; `RXHP002` reports an unmarked public plug-in in an
assembly that marks others.

## Single-instance applications

Use `ConfigureSingleInstance` for hosted applications:

```csharp
builder.ConfigureSingleInstance(mutex =>
{
    mutex.MutexId = "Contoso.Desktop";
    mutex.IsGlobal = false;
    mutex.WhenNotFirstInstance = (_, logger) =>
        logger.LogWarning("Another instance is already running.");
});
```

Use one of the four explicit `ResourceMutex.Create` overloads for direct locking. A
blank mutex id is invalid. Dispose the mutex on its owning thread.

## Diagnose lifecycle failures

- Missing UI: verify the application/window/page type is registered and the shell
  implements the platform shell interface.
- Host never exits: enable the platform lifetime after platform configuration.
- WPF/Avalonia lifetime throws during setup: reverse the `Use*Lifetime` and
  `Configure*` calls.
- MAUI/WinUI shutdown throws: the running application must expose a usable dispatcher;
  rejected dispatch is an `InvalidOperationException`, and cancellation is honored.
- Avalonia fails on Windows startup: enter the hosted UI from an STA thread.
- HyperPresentation window never answers on macOS: call `host.Run()` from a synchronous
  `Main` before any `await`, because the window runs on the thread that starts the host.
- Splat cannot resolve host services: call `MapSplatLocator` after `Build`.
- No plug-ins load: verify scan roots, glob patterns, runtime subdirectory, and
  `ValidatePlugin`.

## Migrate from CP.Extensions.Hosting 7.x to 8.0

1. Replace every `CP.Extensions.Hosting.*` package with `ReactiveUI.Hosting.Extensions.*`,
   and `CP.Extensions.Logging.Log4Net` with `ReactiveUI.Hosting.Extensions.Logging.Log4Net`.
   Upgrade them together and rebuild every consumer, including plug-ins.
2. Replace `ReactiveMarbles.Extensions.Hosting` with `ReactiveUI.Hosting.Extensions` and
   `ReactiveMarbles.Extensions.Logging` with `ReactiveUI.Hosting.Extensions.Logging`.
3. Replace `ReactiveMarbles.Extensions.Hosting.ReactiveUI` with the platform namespace
   (`ReactiveUI.Hosting.Extensions.Wpf` and so on), and
   `ReactiveMarbles.Extensions.Hosting.Reactive.ReactiveUI` with
   `ReactiveUI.Hosting.Extensions.Reactive.<Platform>`.
4. The two-argument `ServiceHost.Create` and `CreateApplication` overloads now load
   plug-ins whose file names start with `ReactiveUI.Hosting.Extensions.Plugin`. Rename
   plug-ins, or pass the old prefix through the six-argument overload.
5. Run a warning-as-error build and exercise startup and shutdown on the native UI.

The full guide is https://github.com/reactiveui/Extensions.Hosting/blob/main/docs/migration/v7-to-v8.md.

## Validate

For a consumer project, restore, build, and test the application for every target
platform/runtime, then manually exercise native startup and shutdown.

For a repository checkout:

```bash
cd src
dotnet workload restore
dotnet build ReactiveUI.Hosting.Extensions.slnx -c Release
dotnet test --project tests/ReactiveUI.Hosting.Extensions.Tests/ReactiveUI.Hosting.Extensions.Tests.csproj -c Release
```

For consumer projects, validate both the target platform and deployment runtime.
MAUI, WinUI, WPF, WinForms, and Windows service behavior cannot be fully established
by a platform-neutral unit test alone.
