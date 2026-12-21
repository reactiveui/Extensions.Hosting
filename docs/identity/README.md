# Identity and Entity Framework Core

SQL Server package: `ReactiveUI.Hosting.Extensions.Identity.EntityFrameworkCore.SqlServer`

SQL Server namespace: `ReactiveUI.Hosting.Extensions.Identity.EntityFrameworkCore`

SQLite package: `ReactiveUI.Hosting.Extensions.Identity.EntityFrameworkCore.Sqlite`

SQLite namespace: `ReactiveUI.Hosting.Extensions.Identity.EntityFrameworkCore.Sqlite`

Across both providers, `TContext : DbContext`; Identity user and role type parameters
are constrained to `class`. The helpers register the requested DbContext provider,
Identity stores, and the selected service lifetime.

## SQL Server API

| API | Description |
| --- | --- |
| `IConfiguration.HasConnectionString(string connectionStringName)` | Returns `true` when the named connection string exists and is not empty. |
| `IConfiguration.GetRequiredConnectionString(string connectionStringName)` | Gets the named connection string or throws a descriptive `InvalidOperationException`. |
| `IHostApplicationBuilder.AddSqlServerDbContext<TContext>(string connectionStringName, Func<IServiceProvider,DbContextOptions<TContext>,TContext> contextFactory)` / `(..., ServiceLifetime serviceLifetime)` | Registers a SQL Server `DbContext`; the short overload uses `Scoped`. |
| `IHostApplicationBuilder.AddSqlServerWithIdentity<TContext>(string connectionStringName, Func<IServiceProvider,DbContextOptions<TContext>,TContext> contextFactory, Func<IServiceCollection,IdentityBuilder> configureIdentity)` / `(..., ServiceLifetime serviceLifetime)` | Registers SQL Server EF Core plus caller-configured Identity. |
| `IServiceCollection.UseEntityFrameworkCoreSqlServer<TContext>(WebHostBuilderContext context, string connectionStringName, Func<IServiceProvider,DbContextOptions<TContext>,TContext> contextFactory, Func<IServiceCollection,IdentityBuilder> configureIdentity)` / `(..., ServiceLifetime serviceLifetime)` | Registers SQL Server EF Core plus caller-configured Identity in a web-host callback. |
| `IServiceCollection.AddSqlServerDbContext<TContext>(IConfiguration configuration, string connectionStringName, Func<IServiceProvider,DbContextOptions<TContext>,TContext> contextFactory)` / `(..., ServiceLifetime serviceLifetime)` | Registers a SQL Server `DbContext` from configuration. |
| `IServiceCollection.AddSqlServerDbContextWithConnectionString<TContext>(string connectionString, Func<IServiceProvider,DbContextOptions<TContext>,TContext> contextFactory)` / `(..., ServiceLifetime serviceLifetime)` | Registers a SQL Server `DbContext` from a direct connection string. |

## SQLite API

| API | Description |
| --- | --- |
| `IHostApplicationBuilder.AddSqliteDbContext<TContext>(string connectionStringName, Func<IServiceProvider,DbContextOptions<TContext>,TContext> contextFactory)` / `(..., ServiceLifetime serviceLifetime)` | Registers a SQLite `DbContext`; the short overload uses `Scoped`. |
| `IHostApplicationBuilder.AddSqliteWithIdentity<TContext>(string connectionStringName, Func<IServiceProvider,DbContextOptions<TContext>,TContext> contextFactory, Func<IServiceCollection,IdentityBuilder> configureIdentity)` / `(..., ServiceLifetime serviceLifetime)` | Registers SQLite EF Core plus caller-configured Identity. |
| `IServiceCollection.UseEntityFrameworkCoreSqlite<TContext>(WebHostBuilderContext context, string connectionStringName, Func<IServiceProvider,DbContextOptions<TContext>,TContext> contextFactory, Func<IServiceCollection,IdentityBuilder> configureIdentity)` / `(..., ServiceLifetime serviceLifetime)` | Registers SQLite EF Core plus caller-configured Identity in a web-host callback. |
| `IServiceCollection.AddSqliteDbContext<TContext>(IConfiguration configuration, string connectionStringName, Func<IServiceProvider,DbContextOptions<TContext>,TContext> contextFactory)` / `(..., ServiceLifetime serviceLifetime)` | Registers a SQLite `DbContext` from configuration. |
| `IServiceCollection.AddSqliteDbContextWithConnectionString<TContext>(string connectionString, Func<IServiceProvider,DbContextOptions<TContext>,TContext> contextFactory)` / `(..., ServiceLifetime serviceLifetime)` | Registers a SQLite `DbContext` from a direct connection string. |
| `CreateInMemoryConnectionString()` / `CreateInMemoryConnectionString(string? databaseName)` | Creates a named or unnamed SQLite in-memory connection string. |
| `CreateFileConnectionString(string filePath)` | Creates a SQLite file connection string. |

Both provider packages expose six `IHostBuilder.UseWebHostServices` overloads:

| Overload shape | Behavior |
| --- | --- |
| `UseWebHostServices(Action<WebHostBuilderContext,IServiceCollection> configureServices)` | Configures web-host services with default scope validation. |
| `UseWebHostServices(Action<...> configureServices, bool validateScopes)` | Also controls service-provider scope validation. |
| `UseWebHostServices(Func<IWebHostBuilder,IWebHostBuilder> configureWebHost, Action<...> configureServices)` | Customizes the web host and services. |
| Previous overload plus `bool validateScopes` | Adds explicit scope validation. |
| Previous overload plus `Func<IApplicationBuilder,IApplicationBuilder> configureApp` | Also customizes the terminal application pipeline. |
| Previous overload plus `bool validateScopes` | Full web-host, services, pipeline, and validation overload. |

When no `configureApp` delegate is supplied, the helper installs a terminal no-op
pipeline. Use the explicit `ServiceLifetime` overload when a context lifetime other
than the default `Scoped` registration is intentional.

## Modern Builder Example

```csharp
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using ReactiveUI.Hosting.Extensions.Identity.EntityFrameworkCore;

var builder = Host.CreateApplicationBuilder(args);

builder.AddSqlServerWithIdentity(
    "DefaultConnection",
    static (_, options) => new AppDbContext(options),
    static services => services.AddDefaultIdentity<IdentityUser>().AddRoles<IdentityRole>());

using var host = builder.Build();
await host.RunAsync().ConfigureAwait(false);

public sealed class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityDbContext<IdentityUser, IdentityRole, string>(options)
{
}
```

## Web Host Services Example

```csharp
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Hosting;
using ReactiveUI.Hosting.Extensions.Identity.EntityFrameworkCore.Sqlite;

var host = new HostBuilder()
    .UseWebHostServices((context, services) =>
    {
        services.UseEntityFrameworkCoreSqlite(
            context,
            "DefaultConnection",
            static (_, options) => new AppDbContext(options),
            static services => services.AddDefaultIdentity<IdentityUser>());
    })
    .Build();

await host.RunAsync().ConfigureAwait(false);
```

## Direct SQLite Connection Example

```csharp
using Microsoft.Extensions.DependencyInjection;
using ReactiveUI.Hosting.Extensions.Identity.EntityFrameworkCore.Sqlite;

var services = new ServiceCollection();
var connectionString =
    HostBuilderEntityFrameworkCoreExtensions.CreateInMemoryConnectionString("tests");

services.AddSqliteDbContextWithConnectionString(
    connectionString,
    static (_, options) => new AppDbContext(options));
```
