# WinForms

Package: `ReactiveUI.Hosting.Extensions.WinForms`

Namespace: `ReactiveUI.Hosting.Extensions.WinForms`

## API

| API | Description |
| --- | --- |
| `ConfigureWinForms()` / `ConfigureWinForms(Action<IWinFormsContext>? configureAction)` | Registers WinForms context, UI thread, and hosted service. Available on both host builder styles. |
| `ConfigureWinForms(typeof(TView))` / `ConfigureWinForms(typeof(TView), Action<IWinFormsContext>? configureAction)` | Registers a form as a singleton. If it implements `IWinFormsShell`, it is also mapped as the shell. |
| `ConfigureWinFormsShell(typeof(TShell)) where TShell : Form, IWinFormsShell` | Registers a singleton shell form. |
| `UseWinFormsLifetime()` | Links host shutdown to the WinForms message loop. |
| `IWinFormsContext.EnableVisualStyles` | Enables or disables WinForms visual styles before the UI starts. |
| `IWinFormsContext.Dispatcher` | Optional dispatcher used for marshaling work. |
| `IWinFormsService.Initialize()` | Initializes a registered service on the WinForms UI thread before the message loop runs. |
| `IWinFormsShell : IComponent` | Main-form contract; normal shell implementations derive from `Form`. |
| `WinFormsThread(IServiceProvider)` | Public platform adapter constructed automatically by `ConfigureWinForms`. |
| `MultiShellContext(params Form[] forms)` | `ApplicationContext` used internally to keep a multiple-form message loop alive until every shell closes. |
| `WinFormsHostedService(ILogger<WinFormsHostedService>, WinFormsThread, IWinFormsContext)` | Hosted lifetime service constructed automatically by DI. |
| `WinFormsHostedService.StartAsync` / `StopAsync` | Starts the UI thread. Shutdown snapshots all open forms, closes and disposes each, logs individual cleanup failures, and exits the UI thread. |

## Example

```csharp
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using ReactiveUI.Hosting.Extensions.WinForms;
using System.Windows.Forms;

[STAThread]
public static class Program
{
    public static async Task Main(string[] args)
    {
        using var host = new HostBuilder()
            .ConfigureServices(services =>
            {
                services.AddSingleton<MainPresenter>();
            })
            .ConfigureWinForms(typeof(MainForm), context => context.EnableVisualStyles = true)
            .UseWinFormsLifetime()
            .Build();

        await host.RunAsync().ConfigureAwait(false);
    }
}

public sealed class MainForm : Form, IWinFormsShell
{
    public MainForm(MainPresenter presenter)
    {
        Text = presenter.Title;
    }
}
```

Registering no shell starts an empty WinForms message loop. One shell is passed to
`Application.Run`; multiple shells use a shared `ApplicationContext` and exit after the
last form closes. The classic builder extensions retain nullable `IHostBuilder?` return
types for compatibility; modern builder overloads return `IHostApplicationBuilder`.
