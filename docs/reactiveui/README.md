# ReactiveUI and Splat

Packages:

- `ReactiveUI.Hosting.Extensions.ReactiveUI.Wpf`
- `ReactiveUI.Hosting.Extensions.ReactiveUI.WinForms`
- `ReactiveUI.Hosting.Extensions.ReactiveUI.WinUI`
- `ReactiveUI.Hosting.Extensions.ReactiveUI.Avalonia`
- `ReactiveUI.Hosting.Extensions.ReactiveUI.Maui`
- `.Reactive` siblings for each package

Each bridge lives in its platform namespace, beside the platform host API:

| Package | Namespace |
| --- | --- |
| `ReactiveUI.Hosting.Extensions.ReactiveUI.<Platform>` | `ReactiveUI.Hosting.Extensions.<Platform>` |
| `ReactiveUI.Hosting.Extensions.ReactiveUI.<Platform>.Reactive` | `ReactiveUI.Hosting.Extensions.Reactive.<Platform>` |

`<Platform>` is `Wpf`, `WinForms`, `WinUI`, `Avalonia` or `Maui`. No namespace has a
`ReactiveUI` segment, so `using ReactiveUI;` in your code always means the ReactiveUI
library itself.

## API

| API | Description |
| --- | --- |
| `ConfigureSplatForMicrosoftDependencyResolver()` on `IHostBuilder` | Registers Splat to use Microsoft.Extensions.DependencyInjection and initializes ReactiveUI for the target platform. |
| `ConfigureSplatForMicrosoftDependencyResolver()` on `IHostApplicationBuilder` | Same behavior for the modern builder API. |
| `MapSplatLocator(Action<IServiceProvider?> containerFactory)` on `IHost` | Maps Splat to the built host service provider, invokes the callback, and returns the same host (or `null` for a null receiver). Call after `Build`. |

Each platform package initializes the matching ReactiveUI builder extension:

| Package | ReactiveUI builder call |
| --- | --- |
| WPF | `WithWpf()` |
| WinForms | `WithWinForms()` |
| WinUI | `WithWinUI()` |
| Avalonia | `WithAvalonia()` |
| MAUI | `WithMaui()` |

For hosted WPF, `ConfigureSplatForMicrosoftDependencyResolver()` also registers an
internal `IWpfService` that binds `RxSchedulers.MainThreadScheduler` to the dispatcher
owned by the hosted application. Do not add a `SchedulerRegistrar`, and do not use
removed `RxApp` scheduler workarounds. The same public configuration call selects the
appropriate ReactiveUI platform initialization for the other four UI frameworks.

## WPF Example

```csharp
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using ReactiveUI;
using ReactiveUI.Hosting.Extensions.Wpf;

var host = new HostBuilder()
    .ConfigureSplatForMicrosoftDependencyResolver()
    .ConfigureServices(services =>
    {
        services.AddSingleton<MainWindowViewModel>();
        services.AddTransient<IViewFor<MainWindowViewModel>, MainWindow>();
    })
    .ConfigureWpf(wpf => wpf.UseApplication(typeof(App)).UseWindow(typeof(MainWindow)))
    .UseWpfLifetime()
    .Build();

host.MapSplatLocator(serviceProvider =>
{
    // Register additional Splat services that need the built provider.
});

await host.RunAsync().ConfigureAwait(false);
```

The modern Avalonia form is identical at the call site:

```csharp
using ReactiveUI.Hosting.Extensions.Avalonia;

var builder = Host.CreateApplicationBuilder(args);
builder.ConfigureSplatForMicrosoftDependencyResolver();
builder.ConfigureAvalonia(avalonia => avalonia
    .UseApplication(typeof(App))
    .UseWindow(typeof(MainWindow)));
builder.UseAvaloniaLifetime();

using var host = builder.Build();
host.MapSplatLocator(_ => { });
await host.RunAsync().ConfigureAwait(false);
```

## Reactive Package Example

The API is the same. Use the `.Reactive` package and namespace. The platform host
package (`ReactiveUI.Hosting.Extensions.Wpf` here) has no `.Reactive` sibling.

```csharp
using Microsoft.Extensions.Hosting;
using ReactiveUI.Hosting.Extensions.Reactive.Wpf;
using ReactiveUI.Hosting.Extensions.Wpf;

var host = new HostBuilder()
    .ConfigureSplatForMicrosoftDependencyResolver()
    .ConfigureWpf(wpf => wpf.UseApplication(typeof(App)).UseWindow(typeof(MainWindow)))
    .UseWpfLifetime()
    .Build();
```

## ReactiveUI.Primitives View Model Example

```csharp
using ReactiveUI;

public sealed class SearchViewModel : ReactiveObject
{
    private string? _searchText;
    private IReadOnlyList<string> _results = [];

    public string? SearchText
    {
        get => _searchText;
        set => this.RaiseAndSetIfChanged(ref _searchText, value);
    }

    public IReadOnlyList<string> Results
    {
        get => _results;
        private set => this.RaiseAndSetIfChanged(ref _results, value);
    }

    public void Search(IEnumerable<string> source)
    {
        var filter = SearchText ?? string.Empty;
        Results = source
            .Where(item => item.Contains(filter, StringComparison.OrdinalIgnoreCase))
            .ToArray();
    }
}
```
