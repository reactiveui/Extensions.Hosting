# Avalonia

Package: `ReactiveUI.Hosting.Extensions.Avalonia`

Namespace: `ReactiveUI.Hosting.Extensions.Avalonia`

## API

| API | Description |
| --- | --- |
| `ConfigureAvalonia()` / `ConfigureAvalonia(Action<IAvaloniaBuilder>? configureDelegate)` | Registers Avalonia context, application builder, hosted service, and optional application/window types. Available on both builder styles. |
| `UseAvaloniaLifetime()` / `UseAvaloniaLifetime(ShutdownMode shutdownMode)` | Links host shutdown to the desktop lifetime. The no-argument overload uses `OnLastWindowClose`. Call after `ConfigureAvalonia`; otherwise it throws `NotSupportedException`. |
| `IAvaloniaBuilder.UseApplication(typeof(TApplication))` | Registers an Avalonia `Application` type. |
| `IAvaloniaBuilder.UseCurrentApplication(Application currentApplication)` | Registers an existing Avalonia application instance. |
| `IAvaloniaBuilder.UseWindow(typeof(TWindow))` | Registers an Avalonia `Window` type. If it implements `IAvaloniaShell`, it is also registered as the shell. |
| `IAvaloniaBuilder.ConfigureContext(Action<IAvaloniaContext> configureAction)` | Customizes the Avalonia context. |
| `IAvaloniaBuilder.ConfigureAppBuilder(Action<AppBuilder> configureAction)` | Customizes Avalonia `AppBuilder` before startup. |
| `IAvaloniaBuilder.ApplicationType` / `Application` | Configured application type and optional current application instance. |
| `IAvaloniaBuilder.WindowTypes` | Ordered list of singleton window types to register. |
| `IAvaloniaBuilder.ConfigureContextAction` / `ConfigureAppBuilderAction` | Callbacks recorded by the fluent builder. |
| `IAvaloniaContext.ShutdownMode` | Avalonia shutdown behavior. |
| `IAvaloniaContext.AvaloniaApplication` | Current Avalonia application. |
| `IAvaloniaContext.ApplicationLifetime` | Avalonia desktop lifetime. |
| `IAvaloniaContext.Dispatcher` | Avalonia dispatcher. |
| `IAvaloniaService.Initialize(Application)` | Initializes a registered service on the Avalonia UI thread during desktop startup. |
| `IAvaloniaShell : IInputElement` | Shell contract; normal implementations derive from `Window`. |
| `AvaloniaThread(IServiceProvider, AppBuilder)` | Public platform adapter constructed automatically by `ConfigureAvalonia`. |
| `AvaloniaHostedService(ILogger<AvaloniaHostedService>, AvaloniaThread, IAvaloniaContext)` | Hosted lifetime service constructed automatically by DI. |
| `AvaloniaHostedService.StartAsync` / `StopAsync` | Runs classic desktop lifetime and dispatcher-invokes lifetime shutdown. |

## Example

```csharp
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Microsoft.Extensions.Hosting;
using ReactiveUI.Hosting.Extensions.Avalonia;

public static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        using var host = new HostBuilder()
            .ConfigureAvalonia(avalonia =>
            {
                avalonia.UseApplication(typeof(App));
                avalonia.UseWindow(typeof(MainWindow));
                avalonia.ConfigureAppBuilder(appBuilder =>
                    appBuilder.UsePlatformDetect().LogToTrace());
            })
            .UseAvaloniaLifetime(ShutdownMode.OnLastWindowClose)
            .Build();

        host.Run();
        return 0;
    }
}

public sealed class MainWindow : Window, IAvaloniaShell
{
}
```

On Windows, call `RunAsync` from an STA entry thread; `AvaloniaHostedService.StartAsync`
throws `InvalidOperationException` when the entry thread is not STA. One registered
shell becomes `MainWindow`; multiple shells are shown in registration order. Zero
shells is valid when the application creates its own windows.
