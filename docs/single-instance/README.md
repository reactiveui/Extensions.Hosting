# Single-instance applications

Package: `ReactiveUI.Hosting.Extensions.SingleInstance`

Namespace: `ReactiveUI.Hosting.Extensions.AppServices`

## API

| API | Description |
| --- | --- |
| `ConfigureSingleInstance(Action<IMutexBuilder> configureAction)` | Registers mutex-backed single-instance enforcement. Available on `IHostBuilder` and `IHostApplicationBuilder`. |
| `ConfigureSingleInstance(string mutexId)` | Convenience overload that sets only the mutex id. |
| `IMutexBuilder.MutexId` | Unique named mutex identifier. |
| `IMutexBuilder.IsGlobal` | Uses the `Global\` mutex namespace when `true`; otherwise uses `Local\`. |
| `IMutexBuilder.WhenNotFirstInstance` | Callback invoked with `IHostEnvironment` and `ILogger` when another instance already owns the mutex. |
| `ResourceMutex.Create(ILogger? logger, string? mutexId)` | Creates and locks a local named mutex whose resource name is the mutex id. |
| `ResourceMutex.Create(ILogger? logger, string? mutexId, string? resourceName)` | Creates and locks a local mutex with a diagnostic resource name. |
| `ResourceMutex.Create(ILogger? logger, string? mutexId, bool global)` | Creates and locks a local or global mutex. |
| `ResourceMutex.Create(ILogger? logger, string? mutexId, string? resourceName, bool global)` | Full explicit factory overload. |
| `ResourceMutex.IsLocked` | Indicates whether the mutex was acquired. |
| `ResourceMutex.Lock()` | Attempts to acquire the mutex. |
| `ResourceMutex.Dispose()` | Releases the mutex on the owning thread. |

## Host Example

```csharp
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ReactiveUI.Hosting.Extensions.AppServices;

var host = new HostBuilder()
    .ConfigureSingleInstance(singleInstance =>
    {
        singleInstance.MutexId = "{D7F93D6D-6B4D-4F58-8E76-E68C51D9E92C}";
        singleInstance.IsGlobal = false;
        singleInstance.WhenNotFirstInstance = (environment, logger) =>
        {
            logger.LogWarning(
                "Application {ApplicationName} is already running.",
                environment.ApplicationName);
        };
    })
    .Build();

await host.RunAsync().ConfigureAwait(false);
```

## Direct ResourceMutex Example

```csharp
using Microsoft.Extensions.Logging;
using ReactiveUI.Hosting.Extensions.AppServices;

using var loggerFactory = LoggerFactory.Create(builder => builder.AddConsole());
var logger = loggerFactory.CreateLogger("Mutex");

using var mutex = ResourceMutex.Create(
    logger,
    "import-job",
    resourceName: "Nightly import",
    global: false);

if (!mutex.IsLocked)
{
    return;
}

// Run the protected work.
```

The factory attempts acquisition immediately, waits up to two seconds, and `Lock()` can
be called again when the instance does not own the mutex. A null logger uses internal
no-op logging. A null,
empty, or whitespace `mutexId` throws `ArgumentException`. Global mutexes require the
process permissions needed for the `Global\` namespace. Dispose on the thread that
owns the mutex; disposal coordinates release with that owner thread.
