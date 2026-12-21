# Plug-in service hosting

Packages:

- `ReactiveUI.Hosting.Extensions.PluginService`
- `ReactiveUI.Hosting.Extensions.PluginService.Reactive`

Normal namespace: `ReactiveUI.Hosting.Extensions.PluginService`

Reactive namespace: `ReactiveUI.Hosting.Extensions.Reactive.PluginService`

## API

| API | Description |
| --- | --- |
| `ServiceHost.Logger` | Gets the `ILogger` created by the service host after startup. |
| `ServiceHost.Create(Type type, string[] args)` | Creates and runs a classic service host with the default plug-in rules: plug-in file names start with `ReactiveUI.Hosting.Extensions.Plugin` and the runtime is detected. |
| `ServiceHost.Create(Type type, string[] args, Func<IHostBuilder?,IHostBuilder?>? hostBuilder, Action<IHost>? configureHost, string nameSpace, string? targetRuntime)` | Full classic factory. The six-argument overload has no optional arguments. |
| `ServiceHost.CreateApplication(Type type, string[] args)` | Creates and runs a modern application-builder service host with defaults. |
| `ServiceHost.CreateApplication(Type type, string[] args, Func<IHostApplicationBuilder?,IHostApplicationBuilder?>? hostBuilder, Action<IHost>? configureHost, string nameSpace, string? targetRuntime)` | Full modern factory. The six-argument overload has no optional arguments. |
| `UseServiceBaseLifetime()` on `IHostBuilder` | Registers `ServiceBaseLifetime` as `IHostLifetime`. |
| `UseServiceBaseLifetime()` on `IHostApplicationBuilder` | Registers `ServiceBaseLifetime` as `IHostLifetime`. |
| `UseConsoleLifetime()` on `IHostApplicationBuilder` | Registers `ConsoleLifetime` as `IHostLifetime`. |
| `RunAsServiceAsync()` / `RunAsServiceAsync(CancellationToken)` on `IHostBuilder` | Builds and runs with `ServiceBaseLifetime`. |
| `RunAsServiceAsync()` / `RunAsServiceAsync(CancellationToken)` on `HostApplicationBuilder` | Configures service lifetime, builds, and runs the modern builder. |
| `ServiceBaseLifetime(IHostApplicationLifetime)` | `IHostLifetime` backed by `System.ServiceProcess.ServiceBase`. |
| `ServiceBaseLifetime.WaitForStartAsync(CancellationToken)` | Starts the Windows service dispatcher on a background task and completes when the service reports start. |
| `ServiceBaseLifetime.StopAsync(CancellationToken)` | Stops the service when the lifetime is active. |
| `DefaultLogger.Logger` | Exposes the logger used by `ServiceHost` after DI construction. |

`ServiceHost` configures:

- Content root as the current directory.
- Logging from configuration plus console, event log, log4net, and debug providers.
- Host configuration from `hostsettings.json`, environment variables with the `PREFIX_` prefix, and command line.
- Application configuration from `appsettings.json`, `appsettings.{Environment}.json`, environment variables with the `PREFIX_` prefix, and command line.
- Plug-in scanning from the process directory, framework assemblies matching `\netstandard2.0\*.FrameworkLib.dll`, and plug-ins matching `\Plugins\{runtime}\{nameSpace}*.dll`.
- Windows service lifetime when a debugger is not attached and `--console` is not supplied; console lifetime otherwise.

## Console Or Service Entry Point

```csharp
using ReactiveUI.Hosting.Extensions.PluginService;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

await ServiceHost.Create(
    typeof(Program),
    args,
    hostBuilder: builder => builder?.ConfigureServices(services =>
    {
        services.AddSingleton<SharedService>();
    }),
    configureHost: host =>
    {
        ServiceHost.Logger?.LogInformation("Host configured.");
    },
    nameSpace: "Contoso.Plugin",
    targetRuntime: "win-x64")
    .ConfigureAwait(false);
```

The full factory overload deliberately requires all six arguments. Use the
two-argument overload when every default is acceptable; do not rely on the V3
three-to-five-argument optional-parameter call forms.

## Modern Builder Entry Point

```csharp
using ReactiveUI.Hosting.Extensions.PluginService;

await ServiceHost.CreateApplication(
    typeof(Program),
    args,
    hostBuilder: builder =>
    {
        builder?.Services.AddSingleton<SharedService>();
        return builder;
    })
    .ConfigureAwait(false);
```

## Direct Service Lifetime Example

```csharp
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.DependencyInjection;
using ReactiveUI.Hosting.Extensions.PluginService;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddHostedService<Worker>();
builder.UseServiceBaseLifetime();

await builder.Build().RunAsync().ConfigureAwait(false);
```

## Reactive Service Host Example

```csharp
using ReactiveUI.Hosting.Extensions.Reactive.PluginService;

await ServiceHost.CreateApplication(typeof(Program), args)
    .ConfigureAwait(false);
```
