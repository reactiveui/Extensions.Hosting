# WinUI

Package: `ReactiveUI.Hosting.Extensions.WinUI`

Namespace: `ReactiveUI.Hosting.Extensions.WinUI`

## API

| API | Description |
| --- | --- |
| `ConfigureWinUI(typeof(TApp), typeof(TAppWindow)) where TApp : Application where TAppWindow : Window` | Registers the WinUI application, main window, context, UI thread, and hosted service. Available on both builder styles. |
| `IWinUIContext.AppWindow` | Current WinUI window instance. |
| `IWinUIContext.AppWindowType` | Window type to create. Set by `ConfigureWinUI(typeof(TApp), typeof(TAppWindow))`. |
| `IWinUIContext.Dispatcher` | `DispatcherQueue` for UI-thread work. |
| `IWinUIContext.WinUIApplication` | Current WinUI application instance. |
| `IWinUIService.Initialize(Application)` | Initializes a registered service on the hosted WinUI thread before the main window is activated. |
| `WinUIThread(IServiceProvider)` | Public platform adapter constructed automatically by `ConfigureWinUI`. |
| `WinUIHostedService(ILogger<WinUIHostedService>, WinUIThread, IWinUIContext)` | Hosted lifetime service constructed automatically by DI. |
| `WinUIHostedService.StartAsync` / `StopAsync` | Starts the WinUI loop and dispatcher-enqueues `Application.Exit()` during host shutdown. |

## Example

```csharp
using Microsoft.Extensions.Hosting;
using Microsoft.UI.Xaml;
using ReactiveUI.Hosting.Extensions.WinUI;

public partial class App : Application
{
    private readonly IHost _host;

    public App()
    {
        _host = new HostBuilder()
            .ConfigureWinUI(typeof(App), typeof(MainWindow))
            .Build();
    }
}

public sealed partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
    }
}
```

`ConfigureWinUI` provides the lifetime integration; do not look for a separate
`UseWinUILifetime`. If the application is running, `StopAsync` throws
`InvalidOperationException` when no dispatcher is available or `TryEnqueue` rejects the
exit callback. It waits for the queued exit callback and honors cancellation both
before and while waiting. A pre-cancelled `StartAsync` does not start the UI thread.
