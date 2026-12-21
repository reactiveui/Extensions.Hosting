# Plug-ins

Packages:

- `ReactiveUI.Hosting.Extensions.Plugins`
- `ReactiveUI.Hosting.Extensions.Plugins.Reactive`

Normal namespace: `ReactiveUI.Hosting.Extensions.Plugins`

Reactive namespace: `ReactiveUI.Hosting.Extensions.Reactive.Plugins`

## API

| API | Description |
| --- | --- |
| `ConfigurePlugins(Action<IPluginBuilder?> configurePlugin)` | Configures plug-in scanning and loading. Available on both builder styles; the callback itself may be null at runtime and receives the persisted builder instance. |
| `ConfigurePlugin(IPlugin plugin)` | Configures an explicit caller-owned plug-in instance without scanning or attribute lookup. Available on both builder styles and both package families. |
| `IPlugin.ConfigureHost(object hostBuilderContext, IServiceCollection serviceCollection)` | Called for each discovered plug-in so it can register services. |
| `IPluginBuilder.PluginDirectories` | Root directories scanned for plug-in assemblies. |
| `IPluginBuilder.FrameworkDirectories` | Root directories scanned for framework assemblies. |
| `IPluginBuilder.UseContentRoot` | Adds the host content root to the scan directories when enabled. |
| `IPluginBuilder.FailIfNoPlugins` | Throws during startup when no plug-ins are discovered. Defaults to `false`. |
| `IPluginBuilder.FrameworkMatcher` | Glob matcher for framework assemblies. |
| `IPluginBuilder.PluginMatcher` | Glob matcher for plug-in assemblies. |
| `IPluginBuilder.ValidatePlugin` | Predicate used before loading a plug-in assembly path. |
| `IPluginBuilder.AssemblyScanFunc` | Assembly scanning delegate. Defaults to `PluginScanner.ScanForPluginInstances`, which uses an assembly's generated provider when it has one. |
| `AddScanDirectories(params string[] directories)` | Adds directories to both framework and plug-in scan roots. |
| `IncludeFrameworks(params string[] frameworkGlobs)` | Adds framework include globs. |
| `ExcludeFrameworks(params string[] frameworkGlobs)` | Adds framework exclude globs. |
| `IncludePlugins(params string[] pluginGlobs)` | Adds plug-in include globs. |
| `ExcludePlugins(params string[] pluginGlobs)` | Adds plug-in exclude globs. |
| `RequirePlugins()` / `RequirePlugins(bool failIfNone)` | Requires at least one discovered plug-in or explicitly sets `FailIfNoPlugins`. |
| `PluginScanner.ByNamingConvention(Assembly pluginAssembly)` | Instantiates the public `{AssemblyName}.Plugin` type when it implements `IPlugin`. |
| `PluginScanner.ScanForPluginInstances(Assembly pluginAssembly)` | Creates the plug-ins of the assembly's generated provider when it has one; otherwise instantiates exported, public, concrete classes implementing `IPlugin`. |
| `RegisterPluginAttribute` | Marks a plug-in class for the plug-in source generator. See [Generated plug-in registration](#generated-plug-in-registration). |
| `IPluginProvider` | Interface the source generator's provider for each assembly implements. `Count`, `CreatePlugin(int)` and `GetOrder(int)` list its plug-ins in order. A hand-written provider can implement it too. |
| `ConfigurePluginProviders(params IPluginProvider[] providers)` | Configures the plug-ins of one or more providers, sorted by order across all of them, without scanning or reflection. Available on both builder styles. |
| `PluginOrderAttribute()` / `(int order)` / `(object enumValue)` | Orders discovered plug-ins. Lower values run earlier; discovery order is preserved within an equal-order bucket. |
| `PluginOrderAttribute.Order` / `EnumValue` | Integer order and, when the object constructor was used, its original enum/object value. |
| `PluginBase<T>`, `PluginBase<T1,T2>`, `PluginBase<T1,T2,T3>` | Base plug-ins that register one, two, or three types; every generic parameter must implement `IHostedService`. |
| `HostedServiceBase<T>(ILogger<T>, IHostApplicationLifetime)` | Base hosted service with logging, cleanup, and lifetime callback hooks. |

`HostedServiceBase<T>` exposes:

| Member | Description |
| --- | --- |
| `CleanUp` | Disposable collection cleaned when the service stops or is disposed. |
| `Logger` | Logger passed to the base constructor. |
| `IsDisposed` | Indicates whether the cleanup collection has been disposed. |
| `OnStarted()` | Override to start work after the application starts. |
| `OnStopping()` | Override to stop work and dispose resources. Call the base implementation unless you intentionally replace cleanup behavior. |
| `OnStopped()` | Override to run final stopped logic. |
| `StartAsync(CancellationToken)` | Registers callbacks for `ApplicationStarted`, `ApplicationStopping`, and `ApplicationStopped`. |
| `StopAsync(CancellationToken)` | Completes immediately; shutdown work is driven by lifetime callbacks. |
| `Dispose()` | Disposes the cleanup collection and suppresses finalization. |

`OnStarted()` is invoked once asynchronously after `ApplicationStarted`. Its exception
is logged and is not retried or propagated through the lifetime callback. Implement
bounded retry and cancellation explicitly when the service requires them. The normal
package uses `ReactiveUI.Primitives.Disposables.CompositeDisposable`; the `.Reactive`
package exposes the same hosting lifecycle and API shape in its reactive namespace.

The following public loader compatibility APIs live in the `.Plugins.Internals`
namespace. Prefer the higher-level builder and scanner APIs unless implementing a
custom loader:

| API | Description |
| --- | --- |
| `AssemblyDependencyResolver(string pluginPath)` | Creates a resolver rooted beside the supplied plug-in assembly path. |
| `ResolveAssemblyToPath(AssemblyName)` | Returns an existing managed assembly path or `null`. |
| `ResolveUnmanagedDllToPath(string)` | Returns an existing native DLL path or `null`; blank names throw `ArgumentException`. |
| `AssemblyLoadContext(string name)` | Creates the package's cross-target load-context abstraction. |
| `AssemblyLoadContext.Default` / `Assemblies` / `Name` | Default context, currently loaded application-domain assemblies, and context name. |
| `AssemblyLoadContext.LoadFromAssemblyPath(string)` | Static managed assembly load by full path. |
| `AssemblyLoadContext.LoadFromAssemblyName(AssemblyName)` | Instance managed assembly load by identity. |
| `AssemblyLoadContext.Load(AssemblyName)` / `LoadUnmanagedDll(string)` | Protected virtual resolution hooks for derived contexts. |
| `AssemblyLoadContext.LoadUnmanagedDllFromPath(string)` | Protected static native-load hook. |
| `TryGetAssembly(AssemblyName, out Assembly?)` | Searches loaded assemblies by simple name. |

## Explicit Plug-in Registration

For built-in modules, construct plug-ins directly instead of discovering assemblies:

```csharp
var builder = Host.CreateApplicationBuilder(args);
builder.ConfigurePlugin(new StoragePlugin());
builder.ConfigurePlugin(new WorkerPlugin());
using var host = builder.Build();
await host.RunAsync();
```

Calls execute in registration order. `IHostApplicationBuilder` invokes the plug-in
immediately with the builder as its context; `IHostBuilder` invokes it during `Build`
with a `HostBuilderContext`. Repeated registrations invoke the plug-in again.
`PluginOrderAttribute` and discovery's `RequirePlugins` setting apply only to scanned
plug-ins. The caller owns explicit instances; registration does not automatically
register or dispose the plug-in itself. This registration path performs no reflection
or assembly loading; the plug-in's own implementation determines its trimming needs.

For Native AOT hosts, use explicit registration or `ConfigureGeneratedPlugins` with
plug-ins referenced at build time. Runtime plug-in discovery and loading assemblies
from disk require a runtime that supports dynamic managed assembly loading.

## Generated Plug-in Registration

The plug-in packages include a source generator.
A source generator is code that runs inside the compiler and adds source files to your project.
This one writes the plug-in list at build time, so plug-ins are created without scanning types or calling `Activator`.

Mark each plug-in class with `[RegisterPlugin]`:

```csharp
using Microsoft.Extensions.DependencyInjection;
using ReactiveUI.Hosting.Extensions.Plugins;

[RegisterPlugin]
[PluginOrder(10)]
internal sealed class ImportPlugin : IPlugin
{
    public void ConfigureHost(object hostBuilderContext, IServiceCollection serviceCollection) =>
        serviceCollection.AddHostedService<ImportHostedService>();
}
```

The generator then writes two things.

1. A provider for the assembly. A provider is a public `GeneratedPluginProvider` class that implements `IPluginProvider` and lists the assembly's marked plug-ins, sorted by `PluginOrder` and then by full type name. Scanning finds the provider among the assembly's exported types and creates the plug-ins through it, instead of creating each exported plug-in type by reflection.
2. `ConfigureGeneratedPlugins()`, on both builder styles. It configures the project's own plug-ins and those of every plug-in assembly the project references, with no scanning or reflection at all. It works with Native AOT and trimming.

Both live in a namespace named after the assembly: `ReactiveUI.Hosting.Extensions.Plugins.Generated.<AssemblyName>`, or `ReactiveUI.Hosting.Extensions.Reactive.Plugins.Generated.<AssemblyName>` for the `.Reactive` package.
A character that cannot appear in a namespace becomes an underscore.
The generator adds no attribute or helper types.
What it writes uses only the plug-in package's public API, so projects that grant each other `InternalsVisibleTo` never see two copies of a generated type.

```csharp
using ReactiveUI.Hosting.Extensions.Plugins.Generated.MyCompany.MyApp;

var builder = Host.CreateApplicationBuilder(args);
builder.ConfigureGeneratedPlugins();
using var host = builder.Build();
await host.RunAsync();
```

Rules for a marked class:

- It must be a concrete, non-generic class that implements `IPlugin`, and it must not be nested in a generic type.
- It may be `public` or `internal`, unlike a scanned plug-in, but not `private`, `protected` or file-local.
- It needs a `public` or `internal` parameterless constructor.
- Its `PluginOrder` value must be an `int`, or an enum value that fits in an `int`.

Once an assembly marks one plug-in, scanning finds only its marked plug-ins.
Mark every plug-in in that assembly.

A custom `AssemblyScanFunc` replaces the provider lookup, as it replaces the default scan.

The generator needs the .NET 10 SDK or later.
An older compiler skips it, and scanning reads the assembly's types as before.

### Diagnostics

| Id | Severity | Reported when |
| --- | --- | --- |
| `RXHP001` | Error | A `[RegisterPlugin]` class breaks one of the rules above. The message names the rule. The generator leaves the class out. |
| `RXHP002` | Warning | An assembly marks some plug-ins, and another public plug-in class in it is not marked, so scanning would no longer find it. |

## Host Scanning Example

```csharp
using Microsoft.Extensions.Hosting;
using ReactiveUI.Hosting.Extensions.Plugins;

var host = new HostBuilder()
    .ConfigurePlugins(plugins =>
    {
        plugins?.AddScanDirectories(AppContext.BaseDirectory);
        plugins?.IncludeFrameworks("frameworks/**/*.dll");
        plugins?.IncludePlugins("plugins/**/*.Plugin.dll");
        plugins?.ExcludePlugins("plugins/**/*.Disabled.dll");
        plugins?.RequirePlugins();
        if (plugins is not null)
        {
            plugins.AssemblyScanFunc = PluginScanner.ScanForPluginInstances;
        }
    })
    .Build();

await host.RunAsync().ConfigureAwait(false);
```

## Plug-in Assembly Example

```csharp
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ReactiveUI.Hosting.Extensions.Plugins;

[PluginOrder(10)]
public sealed class Plugin : IPlugin
{
    public void ConfigureHost(object hostBuilderContext, IServiceCollection serviceCollection)
    {
        serviceCollection.AddHostedService<ImportHostedService>();
    }
}

public sealed class ImportHostedService(
    ILogger<ImportHostedService> logger,
    IHostApplicationLifetime lifetime)
    : HostedServiceBase<ImportHostedService>(logger, lifetime)
{
    public override Task OnStarted()
    {
        Logger.LogInformation("Import service started.");
        return Task.CompletedTask;
    }
}
```

## Plug-in Base Example

```csharp
using ReactiveUI.Hosting.Extensions.Plugins;

public sealed class Plugin
    : PluginBase<ImportHostedService, ExportHostedService>
{
}
```

## Reactive Plug-in Example

Only the package and namespace change.

```csharp
using Microsoft.Extensions.DependencyInjection;
using ReactiveUI.Hosting.Extensions.Reactive.Plugins;

public sealed class Plugin : IPlugin
{
    public void ConfigureHost(object hostBuilderContext, IServiceCollection serviceCollection)
    {
        serviceCollection.AddSingleton<ReactivePluginService>();
    }
}
```
