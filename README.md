<div align="center">

<a href="https://github.com/reactiveui/Extensions.Hosting"><img src="images/logo_256.png" alt="ReactiveUI.Hosting.Extensions" width="128"></a>

# ReactiveUI.Hosting.Extensions

**Run WPF, WinForms, WinUI, Avalonia, MAUI and HyperPresentation apps on the .NET Generic Host.**

[![Build](https://img.shields.io/github/actions/workflow/status/reactiveui/Extensions.Hosting/ci-build.yml?branch=main&label=build&logo=githubactions&logoColor=white)](https://github.com/reactiveui/Extensions.Hosting/actions/workflows/ci-build.yml)
[![Coverage](https://img.shields.io/codecov/c/github/reactiveui/Extensions.Hosting?label=coverage&logo=codecov&logoColor=white)](https://codecov.io/gh/reactiveui/Extensions.Hosting)
[![OpenSSF Scorecard](https://img.shields.io/ossf-scorecard/github.com/reactiveui/Extensions.Hosting?label=openssf%20scorecard&logo=securityscorecard&logoColor=white)](https://scorecard.dev/viewer/?uri=github.com/reactiveui/Extensions.Hosting)
[![NuGet](https://img.shields.io/nuget/v/ReactiveUI.Hosting.Extensions.Wpf?label=nuget&logo=nuget&logoColor=white&color=004880)](https://www.nuget.org/packages?q=ReactiveUI.Hosting.Extensions)
[![License](https://img.shields.io/github/license/reactiveui/Extensions.Hosting?color=blue)](https://github.com/reactiveui/Extensions.Hosting/blob/main/LICENSE.md)
[![Discussions](https://img.shields.io/badge/discussions-ask%20a%20question-8A2BE2?logo=github&logoColor=white)](https://github.com/reactiveui/Extensions.Hosting/discussions)

</div>

ReactiveUI.Hosting.Extensions runs a desktop or mobile app inside the .NET Generic Host.
The Generic Host is the part of .NET that starts an app, gives it its services, and shuts it down cleanly.
ASP.NET Core and worker services already use it.
With these packages, a WPF, WinForms, WinUI, Avalonia, MAUI or HyperPresentation app uses it too.

Your UI app then gets four things from the host:

- **Dependency injection.** Dependency injection is a way for a class to ask for the objects it needs instead of creating them. The host creates your windows and view models and supplies what they ask for.
- **Configuration** from `appsettings.json`, environment variables and the command line.
- **Logging** through `Microsoft.Extensions.Logging`.
- **Hosted services.** A hosted service is a class the host starts when the app starts and stops when the app stops.

The host and the UI share one lifetime.
Closing the last window stops the host.
Stopping the host closes the UI.

Further packages add ReactiveUI support, plug-ins, single-instance apps, Windows services, ASP.NET Core Identity with Entity Framework Core, and a log4net logging provider.
Install only the packages you use.

## Contents

- [Install](#install)
- [Quick start](#quick-start)
- [Documentation](#documentation)
- [Supported platforms](#supported-platforms)
- [Building and testing](#building-and-testing)
- [Contribute](#contribute)

## Install

Each app needs one host package for its UI framework.
This example is for WPF:

```bash
dotnet add package ReactiveUI.Hosting.Extensions.Wpf
```

For WinForms, WinUI, Avalonia or MAUI, replace `Wpf` with `WinForms`, `WinUI`, `Avalonia` or `Maui`.

Add the other packages only for the features you use.
The quick start below uses these:

```bash
dotnet add package ReactiveUI.Hosting.Extensions.ReactiveUI.Wpf
dotnet add package ReactiveUI.Hosting.Extensions.SingleInstance
dotnet add package ReactiveUI.Hosting.Extensions.Plugins
dotnet add package ReactiveUI.Hosting.Extensions.Logging.Log4Net
```

Keep every `ReactiveUI.Hosting.Extensions.*` package on the same version.

## Quick start

This WPF app uses the four most common features together.
It is a single-instance app.
A single-instance app refuses to start a second copy while one is already running.
It writes its logs to log4net.
It loads plug-ins.
A plug-in is a separate assembly that the app finds in a folder at start-up and that adds its own services.
It also lets ReactiveUI find views and view models in the host's container.

```csharp
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ReactiveUI;
using ReactiveUI.Hosting.Extensions.AppServices;
using ReactiveUI.Hosting.Extensions.Logging;
using ReactiveUI.Hosting.Extensions.Plugins;
using ReactiveUI.Hosting.Extensions.Wpf;

var builder = Host.CreateApplicationBuilder(args);

// Stop here if another copy of the app is already running.
builder.ConfigureSingleInstance(mutex =>
{
    mutex.MutexId = "Contoso.Desktop";
    mutex.WhenNotFirstInstance = (_, logger) => logger.LogWarning("Contoso is already running.");
});

// Send log messages to log4net, using the settings in log4net.config.
builder.Logging.AddLog4Net("log4net.config", watch: true);

// Let ReactiveUI and Splat resolve services from the host.
builder.ConfigureSplatForMicrosoftDependencyResolver();
builder.Services.AddSingleton<MainViewModel>();
builder.Services.AddTransient<IViewFor<MainViewModel>, MainWindow>();

// Load every plug-in assembly found under the plugins folder.
builder.ConfigurePlugins(plugins =>
{
    plugins?.AddScanDirectories(AppContext.BaseDirectory);
    plugins?.IncludePlugins("plugins/**/*.dll");
});

// Run WPF on its own UI thread, and stop the host when the last window closes.
builder.ConfigureWpf(wpf => wpf
    .UseApplication(typeof(App))
    .UseWindow(typeof(MainWindow)));
builder.UseWpfLifetime();

using var host = builder.Build();
host.MapSplatLocator(_ => { });
await host.RunAsync();
```

The main window is the shell.
The shell is the first window the host shows.
A window becomes the shell by implementing `IWpfShell`.
The host creates `MainWindow` and passes in its view model:

```csharp
public sealed partial class MainWindow : ReactiveWindow<MainViewModel>, IWpfShell
{
    public MainWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        ViewModel = viewModel;
    }
}
```

Set the host up in this order:

1. Register your services.
2. Call the platform `Configure*` method, such as `ConfigureWpf`.
3. Call the matching `Use*Lifetime` method, such as `UseWpfLifetime`.
4. Build the host.
5. Call `MapSplatLocator` on the built host.
6. Run the host.

`UseWpfLifetime` throws an exception if you call it before `ConfigureWpf`.
`MapSplatLocator` needs the built host, so it must come after `Build`.
[Getting started](https://github.com/reactiveui/Extensions.Hosting/tree/main/docs/getting-started) shows the same app with the older `HostBuilder` style.

## Documentation

Each feature has its own guide.
Each guide lists the full API and gives examples.

| Feature | Packages | Guide |
| --- | --- | --- |
| Getting started | Choosing packages, target frameworks, builder styles and set-up order | [docs/getting-started](https://github.com/reactiveui/Extensions.Hosting/tree/main/docs/getting-started) |
| WPF | `ReactiveUI.Hosting.Extensions.Wpf` | [docs/wpf](https://github.com/reactiveui/Extensions.Hosting/tree/main/docs/wpf) |
| WinForms | `ReactiveUI.Hosting.Extensions.WinForms` | [docs/winforms](https://github.com/reactiveui/Extensions.Hosting/tree/main/docs/winforms) |
| WinUI | `ReactiveUI.Hosting.Extensions.WinUI` | [docs/winui](https://github.com/reactiveui/Extensions.Hosting/tree/main/docs/winui) |
| Avalonia | `ReactiveUI.Hosting.Extensions.Avalonia` | [docs/avalonia](https://github.com/reactiveui/Extensions.Hosting/tree/main/docs/avalonia) |
| MAUI | `ReactiveUI.Hosting.Extensions.Maui` | [docs/maui](https://github.com/reactiveui/Extensions.Hosting/tree/main/docs/maui) |
| HyperPresentation | `ReactiveUI.Hosting.Extensions.HyperPresentation` | [docs/hyperpresentation](https://github.com/reactiveui/Extensions.Hosting/tree/main/docs/hyperpresentation) |
| ReactiveUI and Splat | `ReactiveUI.Hosting.Extensions.ReactiveUI.<Platform>` | [docs/reactiveui](https://github.com/reactiveui/Extensions.Hosting/tree/main/docs/reactiveui) |
| Single-instance apps | `ReactiveUI.Hosting.Extensions.SingleInstance` | [docs/single-instance](https://github.com/reactiveui/Extensions.Hosting/tree/main/docs/single-instance) |
| Plug-ins, including compile-time registration with `[RegisterPlugin]` | `ReactiveUI.Hosting.Extensions.Plugins` | [docs/plugins](https://github.com/reactiveui/Extensions.Hosting/tree/main/docs/plugins) |
| Plug-in hosts and Windows services | `ReactiveUI.Hosting.Extensions.PluginService` | [docs/plugin-service](https://github.com/reactiveui/Extensions.Hosting/tree/main/docs/plugin-service) |
| Identity and Entity Framework Core | `ReactiveUI.Hosting.Extensions.Identity.EntityFrameworkCore.SqlServer` and `.Sqlite` | [docs/identity](https://github.com/reactiveui/Extensions.Hosting/tree/main/docs/identity) |
| log4net logging | `ReactiveUI.Hosting.Extensions.Logging.Log4Net` | [docs/logging](https://github.com/reactiveui/Extensions.Hosting/tree/main/docs/logging) |
| Writing a new UI adapter | `ReactiveUI.Hosting.Extensions.MainUIThread` | [docs/ui-thread](https://github.com/reactiveui/Extensions.Hosting/tree/main/docs/ui-thread) |
| Upgrading from `CP.Extensions.Hosting.*` | All packages | [docs/migration](https://github.com/reactiveui/Extensions.Hosting/blob/main/docs/migration/v7-to-v8.md) |

`<Platform>` is `Wpf`, `WinForms`, `WinUI`, `Avalonia` or `Maui`.

Some packages also come in a `.Reactive` version.
A `.Reactive` package is for apps that use the `System.Reactive` builds of ReactiveUI, the `ReactiveUI.*.Reactive` packages.
It has the same API under a `ReactiveUI.Hosting.Extensions.Reactive.*` namespace.
The ReactiveUI bridge, plug-in and plug-in host packages each have a `.Reactive` version.

## Supported platforms

| Packages | Target frameworks |
| --- | --- |
| Plug-ins, single instance, log4net | `net47` to `net481`, `net10.0`, `net11.0` |
| WPF, WinForms, plug-in host | `net47` to `net481`, `net10.0-windows`, `net11.0-windows` |
| WinUI | `net10.0-windows10.0.19041.0`, `net11.0-windows10.0.19041.0` |
| Avalonia, HyperPresentation, Identity | `net10.0`, `net11.0` |
| MAUI | `net10.0` and `net11.0`, each with Android, iOS, tvOS, Mac Catalyst, macOS and Windows |

Avalonia, HyperPresentation, MAUI, WinUI and Entity Framework Core do not support .NET Framework, so their packages cannot either.
[Getting started](https://github.com/reactiveui/Extensions.Hosting/tree/main/docs/getting-started#target-frameworks) lists the target frameworks of every package.

## Building and testing

Run builds and tests from the `src` folder.
The .NET SDK then picks up `src/global.json` and Microsoft.Testing.Platform.

```bash
cd src
dotnet workload restore
dotnet build ReactiveUI.Hosting.Extensions.slnx -c Release
dotnet test --project tests/ReactiveUI.Hosting.Extensions.Tests/ReactiveUI.Hosting.Extensions.Tests.csproj -c Release
```

Every project builds on Linux, macOS and Windows, including the Windows-only ones.
The WPF, WinForms, WinUI, MAUI Windows and Windows service tests run only on Windows.
The benchmarks are in `src/benchmarks`.
[AGENTS.md](AGENTS.md) sets out the rules for allocations and timings.

## Core team

<table>
  <tbody>
    <tr>
      <td align="center" valign="top">
        <img width="100" height="100" src="https://github.com/ChrisPulman.png?s=150" alt="Chris Pulman">
        <br>
        <a href="https://github.com/ChrisPulman">Chris Pulman</a>
        <p>London, UK</p>
      </td>
      <td align="center" valign="top">
        <img width="100" height="100" src="https://github.com/glennawatson.png?s=150" alt="Glenn Watson">
        <br>
        <a href="https://github.com/glennawatson">Glenn Watson</a>
        <p>Melbourne, Australia</p>
      </td>
    </tr>
  </tbody>
</table>

## Contribute

ReactiveUI.Hosting.Extensions is part of [ReactiveUI](https://github.com/reactiveui).
It is released under the [MIT license](https://github.com/reactiveui/Extensions.Hosting/blob/main/LICENSE.md).
We welcome contributions of every size, from bug reports and documentation to features and tests.

- **Questions:** ask in [GitHub Discussions](https://github.com/reactiveui/Extensions.Hosting/discussions).
- **Bugs and feature requests:** open a [GitHub issue](https://github.com/reactiveui/Extensions.Hosting/issues/new/choose).
- **Larger changes:** open an issue or discussion first, so we can agree on the approach before you start.
- **Contributor guide:** read [reactiveui.net/contribute](https://www.reactiveui.net/contribute/) for [building and testing](https://www.reactiveui.net/contribute/building-and-testing/) and [pull requests](https://www.reactiveui.net/contribute/pull-requests/).

### Coding standards

Every pull request must meet these standards.
The build checks most of them.

- Follow the [ReactiveUI C# style guide](https://www.reactiveui.net/contribute/software-style-guide/code-style/).
- The `.editorconfig` and the StyleSharp, PerformanceSharp, SecuritySharp and PublicApiSharp analyzers run on every build. Fix each finding in the code. Do not suppress it or relax the `.editorconfig`.
- Add tests for every bug fix and new feature.
- Document public APIs with XML documentation comments.
- Write commit messages in the [Conventional Commits](https://www.reactiveui.net/contribute/software-style-guide/commit-message-convention/) format.
- Follow the [Code of Conduct](https://github.com/reactiveui/.github/blob/main/CODE_OF_CONDUCT.md).

### Support the project

- Sponsor the maintainers on GitHub Sponsors: [reactivemarbles](https://github.com/sponsors/reactivemarbles), [glennawatson](https://github.com/sponsors/glennawatson) and [chrispulman](https://github.com/sponsors/chrispulman).
- Ask your employer to support open source, for example with the [balanced employee IP agreement](https://github.com/github/balanced-employee-ip-agreement).

## Sponsors

[JetBrains](https://www.jetbrains.com/) gives ReactiveUI's maintainers licences for its tools through its
[open source support programme](https://www.jetbrains.com/community/opensource/).
[Anthropic](https://www.anthropic.com/) supports them with [Claude](https://claude.com/) through
[Claude for Open Source](https://claude.com/contact-sales/claude-for-oss).
[OpenAI](https://openai.com/) supports them with [Codex](https://openai.com/codex/) through
[Codex for Open Source](https://developers.openai.com/community/codex-for-oss).
[Snyk](https://snyk.io/) gives the maintainers access to security tools through its
[Secure Developer Program](https://snyk.io/open-source/).

[![JetBrains](https://raw.githubusercontent.com/reactiveui/website/main/docs/images/sponsors/jetbrains.svg)](https://www.jetbrains.com/)
[![Claude by Anthropic](https://raw.githubusercontent.com/reactiveui/website/main/docs/images/sponsors/claude.svg)](https://claude.com/)
[![OpenAI](https://raw.githubusercontent.com/reactiveui/website/main/docs/images/sponsors/openai.svg)](https://openai.com/codex/)
[![Sponsored by Snyk](https://raw.githubusercontent.com/reactiveui/website/e37a112f97ea2e9ea54b21bb7ed9e56df034d618/docs/images/sponsors/snyk.svg)](https://snyk.io/)

See [our sponsors](https://www.reactiveui.net/sponsors/) for more information.
JetBrains, Claude, Anthropic, OpenAI and Codex names and logos are trademarks of their respective owners.
Snyk and the Snyk logo are trademarks of Snyk Ltd.
