# WPF

Package: `ReactiveUI.Hosting.Extensions.Wpf`

Namespace: `ReactiveUI.Hosting.Extensions.Wpf`

## API

| API | Description |
| --- | --- |
| `ConfigureWpf()` / `ConfigureWpf(Action<IWpfBuilder>? configureDelegate)` | Registers WPF context, UI thread, hosted service, and optional application/window types. Both overloads are available on `IHostBuilder` and `IHostApplicationBuilder`. |
| `ConfigureWpfApplication<TApplication>(Func<IServiceProvider, TApplication> applicationFactory)` | Registers WPF hosting and a deferred application factory on either host builder. The concrete type and `Application` resolve to the same singleton. |
| `UseWpfLifetime()` / `UseWpfLifetime(ShutdownMode shutdownMode)` | Links host shutdown to WPF. The no-argument overload uses `OnLastWindowClose`. Call after `ConfigureWpf`; otherwise it throws `NotSupportedException`. |
| `IWpfBuilder.UseApplication(typeof(TApplication))` | Registers a WPF `Application` type. |
| `IWpfBuilder.UseCurrentApplication(Application currentApplication)` | Registers an existing WPF `Application` instance. |
| `IWpfBuilder.UseWindow(typeof(TWindow)) where TWindow : Window` | Registers a singleton WPF window. If it implements `IWpfShell`, it is also registered as the shell. |
| `IWpfBuilder.ConfigureContext(Action<IWpfContext> configureAction)` | Customizes the WPF context before it is used. |
| `IWpfBuilder.ApplicationType` / `Application` | Configured application type and optional current application instance. |
| `IWpfBuilder.WindowTypes` | Ordered list of singleton window types to register and show. |
| `IWpfBuilder.ConfigureContextAction` | Context callback recorded by the fluent builder. |
| `IWpfContext.ShutdownMode` | WPF shutdown behavior. |
| `IWpfContext.WpfApplication` | Current WPF application instance. |
| `IWpfContext.Dispatcher` | WPF dispatcher for UI-thread work. |
| `IWpfService.Initialize(Application)` | Initializes a registered service on the hosted WPF UI thread. |
| `IWpfShell : IInputElement` | Shell contract. A registered shell normally also derives from `Window`. |
| `WpfThread(IServiceProvider)` | Public platform adapter constructed automatically by `ConfigureWpf`. |
| `WpfHostedService(ILogger<WpfHostedService>, WpfThread, IWpfContext)` | Hosted lifetime service constructed automatically by DI. |
| `WpfHostedService.StartAsync` / `StopAsync` | Starts the registered `WpfThread`; on host shutdown, dispatcher-invokes `Application.Shutdown()` when WPF is running. |

## Example

```csharp
using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using ReactiveUI.Hosting.Extensions.Wpf;

public sealed partial class App : Application
{
    private IHost? _host;

    protected override void OnStartup(StartupEventArgs e)
    {
        _host = new HostBuilder()
            .ConfigureServices(services =>
            {
                services.AddSingleton<MainViewModel>();
            })
            .ConfigureWpf(wpf =>
            {
                wpf.UseCurrentApplication(this);
                wpf.UseWindow(typeof(MainWindow));
                wpf.ConfigureContext(context =>
                    context.ShutdownMode = ShutdownMode.OnLastWindowClose);
            })
            .UseWpfLifetime()
            .Build();

        _ = _host.RunAsync();
        base.OnStartup(e);
    }
}

public sealed partial class MainWindow : Window, IWpfShell
{
    public MainWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
    }
}
```

Register zero, one, or multiple shell windows. One shell is passed to
`Application.Run`; multiple shells are shown at startup. When using an existing
application whose dispatcher belongs to another thread, remove `StartupUri` and
provide a shell window or an existing `MainWindow`.

## WPF Application Factory

Supply a factory when your application needs constructor dependencies or explicit
initialization. This avoids DI constructor discovery for the application:

```csharp
var builder = Host.CreateApplicationBuilder(args);
builder.ConfigureWpfApplication<App>(services =>
    new App(services.GetRequiredService<IConfiguration>()));
builder.ConfigureWpf(wpf => wpf.UseWindow(typeof(MainWindow)));
builder.UseWpfLifetime();
using var host = builder.Build();
await host.RunAsync();
```

The factory runs on first service resolution, normally during hosted WPF startup on
the UI thread. Do not resolve the application early on a background thread. Use one
application registration strategy per host; the factory must return a non-null WPF
application. Existing `IWpfBuilder` implementations need no new members.
