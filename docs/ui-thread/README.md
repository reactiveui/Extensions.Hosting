# Shared UI thread infrastructure

Package: `ReactiveUI.Hosting.Extensions.MainUIThread`

Namespace: `ReactiveUI.Hosting.Extensions.UiThread`

## API

| API | Description |
| --- | --- |
| `IUiContext.IsLifetimeLinked` | When `true`, the host is stopped when the UI application exits. |
| `IUiContext.IsRunning` | Tracks whether the UI application has started and is still running. |
| `BaseUiContext` | Simple base implementation of `IUiContext`. |
| `BaseUiThread<TContext>` | Base class for UI-thread adapters where `TContext : class, IUiContext`. |
| `BaseUiThread<TContext>(IServiceProvider)` | Creates an adapter that owns a dedicated UI thread. |
| `BaseUiThread<TContext>(IServiceProvider, bool useDedicatedUiThread)` | Allows an adapter to run on a dedicated thread or synchronously on the caller. |
| `BaseUiThread<TContext>.UiContext` | Protected platform context resolved from DI. |
| `BaseUiThread<TContext>.ServiceProvider` | Protected service provider used for platform application, shell, and service resolution. |
| `BaseUiThread<TContext>.Start()` | Signals or starts the UI loop. |
| `BaseUiThread<TContext>.Dispose()` | Releases startup synchronization resources. |
| `BaseUiThread<TContext>.Dispose(bool)` | Virtual protected disposal hook for derived adapters. |
| `BaseUiThread<TContext>.PreUiThreadStart()` | Override point that runs before the UI loop starts. |
| `BaseUiThread<TContext>.UiThreadStart()` | Override point that runs the platform message loop. |
| `BaseUiThread<TContext>.HandleApplicationExit()` | Marks the UI context stopped and requests host shutdown when lifetime is linked. |

## Custom UI Adapter Example

Most applications consume a platform package instead of deriving from `BaseUiThread<TContext>` directly. Use the base class when adding a new UI framework adapter.

```csharp
using Microsoft.Extensions.DependencyInjection;
using ReactiveUI.Hosting.Extensions.UiThread;

public sealed class CustomUiContext : BaseUiContext
{
    public object? Dispatcher { get; set; }
}

public sealed class CustomUiThread(IServiceProvider services)
    : BaseUiThread<CustomUiContext>(services)
{
    protected override void PreUiThreadStart()
    {
        UiContext.Dispatcher = new object();
    }

    protected override void UiThreadStart()
    {
        try
        {
            // Run the UI framework message loop here.
        }
        finally
        {
            HandleApplicationExit();
        }
    }
}
```

On Windows, dedicated UI threads are created as STA threads. With
`useDedicatedUiThread: false`, `Start()` executes the UI loop synchronously and can
block the caller until that loop exits. `HandleApplicationExit()` requests host
shutdown only when lifetime linking is enabled and the host is not already stopping or
stopped.
