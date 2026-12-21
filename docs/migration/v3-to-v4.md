# Migrate from 3.1.26 to 4.0.0

These notes describe the 4.0.0 release, when the packages were still named `CP.Extensions.Hosting.*`. For the move to `ReactiveUI.Hosting.Extensions.*`, see [the 8.0 migration guide](v7-to-v8.md).

V4 is a major-version migration. Upgrade all `CP.Extensions.Hosting.*` references
together and rebuild every consuming assembly, including plug-ins. Source calls that
still look the same may bind to different explicit overloads, so copying V3 binaries
into a V4 process is unsupported.

## Migration Checklist

1. Move the application to a supported target framework and install the .NET workloads
   required by its UI platform.
2. Upgrade all Extensions.Hosting packages to `4.0.0`.
3. Choose either the normal or `.Reactive` package family for plug-ins,
   PluginService, and ReactiveUI bridges.
4. Update reactive namespaces when choosing `.Reactive`.
5. Replace V3 `System.Reactive` disposable contracts used through
   `HostedServiceBase<T>`.
6. Rebuild custom shell implementations against the new platform-typed interfaces.
7. Update `ResourceMutex` and `ServiceHost` calls to explicit V4 overloads.
8. Remove application `SchedulerRegistrar`/`RxApp` workarounds.
9. Exercise native startup, dispatcher shutdown, cancellation, plug-in discovery, and
   service/console mode.

## Package And Namespace Selection

V4 default packages use the normal ReactiveUI.Primitives family. V4 adds explicit
`.Reactive` packages for applications that use the reactive bridge family:

| V3.1.26 package | V4 default | V4 `.Reactive` alternative |
| --- | --- | --- |
| `CP.Extensions.Hosting.Plugins` | Same package | `CP.Extensions.Hosting.Plugins.Reactive` |
| `CP.Extensions.Hosting.PluginService` | Same package | `CP.Extensions.Hosting.PluginService.Reactive` |
| `CP.Extensions.Hosting.ReactiveUI.Wpf` | Same package | `CP.Extensions.Hosting.ReactiveUI.Wpf.Reactive` |
| `CP.Extensions.Hosting.ReactiveUI.WinForms` | Same package | `CP.Extensions.Hosting.ReactiveUI.WinForms.Reactive` |
| `CP.Extensions.Hosting.ReactiveUI.WinUI` | Same package | `CP.Extensions.Hosting.ReactiveUI.WinUI.Reactive` |
| `CP.Extensions.Hosting.ReactiveUI.Avalonia` | Same package | `CP.Extensions.Hosting.ReactiveUI.Avalonia.Reactive` |
| `CP.Extensions.Hosting.ReactiveUI.Maui` | Same package | `CP.Extensions.Hosting.ReactiveUI.Maui.Reactive` |

```xml
<!-- V3.1.26 or the V4 default/Primitives path -->
<PackageReference Include="CP.Extensions.Hosting.Plugins" Version="4.0.0" />

<!-- V4 explicit reactive bridge path -->
<PackageReference Include="CP.Extensions.Hosting.Plugins.Reactive" Version="4.0.0" />
```

```csharp
// V4 default packages
using ReactiveMarbles.Extensions.Hosting.Plugins;
using ReactiveMarbles.Extensions.Hosting.PluginService;
using ReactiveMarbles.Extensions.Hosting.ReactiveUI;

// V4 .Reactive packages
using ReactiveMarbles.Extensions.Hosting.Reactive.Plugins;
using ReactiveMarbles.Extensions.Hosting.Reactive.PluginService;
using ReactiveMarbles.Extensions.Hosting.Reactive.ReactiveUI;
```

Do not mix a normal package and its `.Reactive` sibling in the same project.

## HostedServiceBase Disposable And Startup Changes

`HostedServiceBase<T>` no longer implements `System.Reactive.ICancelable`. It implements
`ReactiveUI.Primitives.Disposables.IsDisposed`, remains `IDisposable`, and exposes a
Primitives `CompositeDisposable` through `CleanUp`.

```csharp
// V3
System.Reactive.ICancelable service = hostedService;
if (!service.IsDisposed)
{
    service.Dispose();
}

// V4
ReactiveUI.Primitives.Disposables.IsDisposed service = hostedService;
if (!service.IsDisposed)
{
    ((IDisposable)hostedService).Dispose();
}
```

`OnStarted()` is now invoked once asynchronously after `ApplicationStarted`.
Exceptions are logged and are neither retried nor propagated through the lifetime
callback. Replace any reliance on the previous Rx `Retry()` path with an explicit,
bounded retry policy that honors application cancellation.

## Platform-Typed Shell Contracts

The shell interfaces are no longer unconstrained markers:

| V4 shell | Required base interface |
| --- | --- |
| `IWpfShell` | `System.Windows.IInputElement` |
| `IAvaloniaShell` | `Avalonia.Input.IInputElement` |
| `IWinFormsShell` | `System.ComponentModel.IComponent` |
| `IMauiShell` | `Microsoft.Maui.IView` |

Normal `Window`, `Form`, `Page`, and `Shell` implementations already satisfy these
requirements. Custom marker-only implementations must now implement the platform
interface or, preferably, compose the shell contract into a real platform view.

## Explicit Overload Changes

V3 exposed optional arguments for `ResourceMutex.Create`; V4 exposes four methods:

```csharp
// V3
using var mutex = ResourceMutex.Create(
    logger,
    "Contoso.Desktop",
    resourceName: "Desktop application",
    global: true);

// V4: select one explicit overload
using var mutex = ResourceMutex.Create(
    logger,
    "Contoso.Desktop",
    "Desktop application",
    global: true);
```

V3 allowed partial `ServiceHost.Create` and `CreateApplication` calls through optional
arguments. V4 supports either two arguments or all six:

```csharp
// V3.1.26
await ServiceHost.Create(
    typeof(Program),
    args,
    hostBuilder: ConfigureHostBuilder);

// V4 default path
await ServiceHost.Create(typeof(Program), args);

// V4 configured path
await ServiceHost.Create(
    typeof(Program),
    args,
    ConfigureHostBuilder,
    configureHost: null,
    nameSpace: "Contoso.Plugin",
    targetRuntime: null);
```

`RunAsServiceAsync(CancellationToken cancellationToken = default)` was likewise split
into parameterless and `CancellationToken` overloads. Normal parameterless call syntax
is unchanged.

V4 implementation source uses C# extension blocks and explicit no-argument/full
overload pairs throughout the hosting APIs. Consumer syntax remains
`builder.ConfigureWpf(...)`, `builder.ConfigurePlugins(...)`, and so on, but
reflection-based code must not assume V3 optional-parameter metadata.

## Scheduler And UI Lifecycle Changes

- WPF `ConfigureSplatForMicrosoftDependencyResolver()` now installs hosted dispatcher
  scheduling through an internal `IWpfService`. Remove `SchedulerRegistrar` and old
  `RxApp` scheduler setup; use `RxSchedulers`.
- MAUI application construction is deferred to UI startup. Do not resolve an eagerly
  built `MauiApp` immediately after `ConfigureMaui`.
- MAUI and WinUI shutdown now fails fast instead of waiting indefinitely when the
  dispatcher is absent or rejects the callback. Handle `InvalidOperationException`,
  and expect `OperationCanceledException` when shutdown is cancelled.
- WinForms shutdown snapshots open forms before closing and disposing them. One form's
  cleanup failure is logged and does not prevent the remaining forms from being
  processed.
- WPF and Avalonia lifetime methods must follow their `Configure*` methods and throw
  `NotSupportedException` when that order is violated.

## Plug-in API Changes

Plug-ins with the same `PluginOrderAttribute.Order` retain discovery order within that
order bucket. The attribute lookup is cached per plug-in type.
`PluginOrderAttribute(object enumValue)` now preserves the supplied value through
`EnumValue` as well as exposing its converted integer `Order`.

Types under `ReactiveMarbles.Extensions.Hosting.Plugins.Internals` are public for
historical compatibility but remain implementation APIs. V4 changes include:

- `AssemblyDependencyResolver` is sealed and
  `ResolveUnmanagedDllToPath` returns `string?`.
- `AssemblyLoadContext.Assemblies`, `LoadFromAssemblyPath`, and
  `LoadUnmanagedDllFromPath` are static.
- `PluginLoadContext` is sealed and its former public `ResolveAssemblyPath` is
  internal.

Migrate callers to `ConfigurePlugins`, `IPluginBuilder`, and `PluginScanner` instead of
binding to those loader implementation types.

## Log4Net Changes

`CP.Extensions.Logging.Log4Net` no longer targets `netstandard2.0`. Move consumers to
.NET Framework 4.6.2 or later, or .NET 8 or later.

```csharp
// V3
ILogger logger = provider.CreateLogger<MyCategory>();

// V4
ILogger logger = provider.CreateLogger(typeof(MyCategory));
```

`Log4NetProviderOptions.PropertyOverrides` and `NodeInfo.Attributes` are get-only
mutable collections:

```csharp
// V3 assignment
options.PropertyOverrides = new List<NodeInfo> { node };
node.Attributes = new Dictionary<string, string> { ["value"] = "app.log" };

// V4 mutation
options.PropertyOverrides.Add(node);
node.Attributes["value"] = "app.log";
```

When `ExternalConfigurationSetup` is `true`, V4 preserves the externally configured
repository and skips provider configuration.

## Target Framework And Dependency Changes

- Most packages add `net48` and `net11.0`/`net11.0-windows`; net11 support is preview.
- The base MAUI host retains `net9.0`, but V4 MAUI platform workload assets begin at
  `net10.0-*`. ReactiveUI MAUI V4 begins at net10.
- Log4Net removes `netstandard2.0`.
- ReactiveUI moves from 23.2.27 to 24.2.0, Splat from 19.3.1 to 21.0.0, Avalonia from
  12.0.2 to 12.1.2, and the default packages use ReactiveUI.Primitives 7.3.
- EF helper call sites remain conceptually compatible. Short overloads use
  `ServiceLifetime.Scoped`; use the new explicit-lifetime overloads when a different
  lifetime is required.

Consumers do not need to enable C# preview merely because V4 implementation assemblies
use preview language features; they need only a supported SDK and target framework.
