# Migrate from 7.x to 8.0

Version 8.0 moves the project into the ReactiveUI organisation. Every package and
namespace has a new name. The hosting APIs keep the same shape, so most apps only
change package references and `using` lines.

Upgrade every package in one step and rebuild every assembly that uses them,
including plug-ins. Old and new packages cannot be mixed in one process. Target
frameworks are unchanged from 7.x.

## Steps

1. Replace each `CP.Extensions.*` package reference with its new name from the
   [package table](#package-names).
2. Replace `ReactiveMarbles.Extensions.Hosting` with `ReactiveUI.Hosting.Extensions`
   in `using` lines and fully qualified names.
3. Replace `ReactiveMarbles.Extensions.Logging` with
   `ReactiveUI.Hosting.Extensions.Logging`.
4. Move ReactiveUI bridge calls to the platform namespace, as shown in
   [ReactiveUI bridge namespaces](#reactiveui-bridge-namespaces).
5. If you use `ServiceHost.Create(type, args)` or `ServiceHost.CreateApplication(type, args)`,
   rename your plug-in assemblies to start with `ReactiveUI.Hosting.Extensions.Plugin`,
   or call the six-argument overload and pass your own prefix as `nameSpace`.
6. If you call `AddSqliteWithIdentity`, `AddSqlServerWithIdentity`,
   `UseEntityFrameworkCoreSqlite` or `UseEntityFrameworkCoreSqlServer` with user or role
   type arguments, move to the overload that takes a context factory and an Identity
   callback, as shown in [Identity overloads](#identity-overloads).
7. If you construct `Log4NetProvider` with a blank configuration file name, either pass a
   file name or set `UseWebOrAppConfig` or `ExternalConfigurationSetup`. A blank name now
   throws `ArgumentException` on every operating system.
8. Make sure every connection string the SQLite and SQL Server overloads read from
   configuration has a value. A connection string that is present but blank now throws
   `InvalidOperationException` when the overload is called, the same as a missing one.
   In 7.x it failed later, when the context was first resolved.
9. Build with warnings as errors and run the app's start-up and shutdown paths.

## Package names

| 7.x package | 8.0 package |
| --- | --- |
| `CP.Extensions.Hosting.MainUIThread` | `ReactiveUI.Hosting.Extensions.MainUIThread` |
| `CP.Extensions.Hosting.Wpf` | `ReactiveUI.Hosting.Extensions.Wpf` |
| `CP.Extensions.Hosting.WinForms` | `ReactiveUI.Hosting.Extensions.WinForms` |
| `CP.Extensions.Hosting.WinUI` | `ReactiveUI.Hosting.Extensions.WinUI` |
| `CP.Extensions.Hosting.Avalonia` | `ReactiveUI.Hosting.Extensions.Avalonia` |
| `CP.Extensions.Hosting.Maui` | `ReactiveUI.Hosting.Extensions.Maui` |
| `CP.Extensions.Hosting.SingleInstance` | `ReactiveUI.Hosting.Extensions.SingleInstance` |
| `CP.Extensions.Hosting.Plugins` | `ReactiveUI.Hosting.Extensions.Plugins` |
| `CP.Extensions.Hosting.Plugins.Reactive` | `ReactiveUI.Hosting.Extensions.Plugins.Reactive` |
| `CP.Extensions.Hosting.PluginService` | `ReactiveUI.Hosting.Extensions.PluginService` |
| `CP.Extensions.Hosting.PluginService.Reactive` | `ReactiveUI.Hosting.Extensions.PluginService.Reactive` |
| `CP.Extensions.Hosting.ReactiveUI.<Platform>` | `ReactiveUI.Hosting.Extensions.ReactiveUI.<Platform>` |
| `CP.Extensions.Hosting.ReactiveUI.<Platform>.Reactive` | `ReactiveUI.Hosting.Extensions.ReactiveUI.<Platform>.Reactive` |
| `CP.Extensions.Hosting.Identity.EntityFrameworkCore.SqlServer` | `ReactiveUI.Hosting.Extensions.Identity.EntityFrameworkCore.SqlServer` |
| `CP.Extensions.Hosting.Identity.EntityFrameworkCore.Sqlite` | `ReactiveUI.Hosting.Extensions.Identity.EntityFrameworkCore.Sqlite` |
| `CP.Extensions.Logging.Log4Net` | `ReactiveUI.Hosting.Extensions.Logging.Log4Net` |

`<Platform>` is `Wpf`, `WinForms`, `WinUI`, `Avalonia` or `Maui`.

## ReactiveUI bridge namespaces

In 7.x every bridge used `ReactiveMarbles.Extensions.Hosting.ReactiveUI`. A namespace
segment named `ReactiveUI` hides the real `ReactiveUI` namespace inside any code that
sits under it, so 8.0 puts each bridge in its platform namespace instead.

| 7.x namespace | 8.0 namespace |
| --- | --- |
| `ReactiveMarbles.Extensions.Hosting.ReactiveUI` | `ReactiveUI.Hosting.Extensions.<Platform>` |
| `ReactiveMarbles.Extensions.Hosting.Reactive.ReactiveUI` | `ReactiveUI.Hosting.Extensions.Reactive.<Platform>` |

For a WPF app, the bridge and the WPF host now share one `using`:

```csharp
// 7.x
using ReactiveMarbles.Extensions.Hosting.ReactiveUI;
using ReactiveMarbles.Extensions.Hosting.Wpf;

// 8.0
using ReactiveUI.Hosting.Extensions.Wpf;
```

## Identity overloads

Version 8.0 removes the Identity overloads whose user and role types appeared only as
type arguments, such as `AddSqliteWithIdentity<TContext, TUser, TRole>(string)`.
The compiler could not infer those type arguments, so every call had to spell them out.
Use the overload that takes a context factory and an Identity callback instead.
The callback names the user and role types, so nothing else changes.

```csharp
// 7.x
builder.AddSqliteWithIdentity<AppDbContext, AppUser, AppRole>("Default");

// 8.0
builder.AddSqliteWithIdentity(
    "Default",
    static (_, options) => new AppDbContext(options),
    static services => services.AddDefaultIdentity<AppUser>().AddRoles<AppRole>());
```

The same change applies to `AddSqlServerWithIdentity`, `UseEntityFrameworkCoreSqlite` and
`UseEntityFrameworkCoreSqlServer`. Each overload that took a `ServiceLifetime` has a
matching replacement that also takes one.

## New package

Version 8.0 adds `ReactiveUI.Hosting.Extensions.HyperPresentation`, which runs a HyperPresentation
window in the Generic Host. See [the HyperPresentation guide](../hyperpresentation/README.md).

## Older releases

For the 3.1.26 to 4.0.0 changes, see [v3-to-v4.md](v3-to-v4.md).
