# Log4Net logging

Package: `ReactiveUI.Hosting.Extensions.Logging.Log4Net`

Main namespace: `ReactiveUI.Hosting.Extensions.Logging`

Entity namespace: `ReactiveUI.Hosting.Extensions.Logging.Log4Net.Entities`

Extension namespace: `ReactiveUI.Hosting.Extensions.Logging.Log4Net.Extensions`

## API

| API | Description |
| --- | --- |
| `ILoggerFactory.AddLog4Net()` | Adds a provider using `log4net.config` without file watching. |
| `ILoggerFactory.AddLog4Net(string configFile)` | Adds a provider using the named configuration file. |
| `ILoggerFactory.AddLog4Net(string configFile, bool watch)` | Adds a provider and optionally reloads when the XML file changes. |
| `ILoggerFactory.AddLog4Net(Log4NetProviderOptions options)` | Adds a directly constructed provider with advanced options. |
| `ILoggingBuilder.AddLog4Net()` / `(string)` / `(string,bool)` / `(Log4NetProviderOptions)` | DI registration equivalents for Generic Host logging configuration. |
| `Log4NetProvider()` / `(string configFile)` / `(Log4NetProviderOptions options)` | Creates the concrete `ILoggerProvider`. |
| `Log4NetProvider.CreateLogger()` / `CreateLogger(string categoryName)` | Creates a default-category or named logger. |
| `ILoggerProvider.CreateLogger(Type nameType)` | Creates a type-named logger; throws `ArgumentOutOfRangeException` for a provider other than `Log4NetProvider`. |
| `Log4NetProvider.ExternalScopeProvider` / `SetScopeProvider(...)` | Gets or replaces the Microsoft logging scope provider. |
| `Log4NetProvider.Dispose()` | Disposes cached loggers/provider resources. |
| `Log4NetLogger.Name` / `BeginScope` / `IsEnabled` / `Log` | Concrete Microsoft `ILogger` implementation used by the provider. |
| `ILog.Critical(object, Exception)` / `Trace(object, Exception)` | Adds explicit log4net Critical and Trace calls. |
| `ILog4NetLoggingEventFactory.CreateLoggingEvent<TState>(...)` | Customizes conversion from Microsoft log state to a log4net `LoggingEvent`. |
| `ILog4NetLogLevelTranslator.TranslateLogLevel(...)` | Customizes Microsoft-to-log4net level mapping. |
| `Log4NetLoggingEventFactory` / `Log4NetLogLevelTranslator` | Default implementations of the two customization interfaces. |
| `MessageCandidate<TState>` | Immutable input record containing `LogLevel`, `EventId`, state, exception, and formatter for event creation. |
| `NodeInfo` | XML override descriptor with `XPath`, `NodeContent`, and a mutable get-only `Attributes` dictionary. |

`Log4NetProviderOptions` supports:

| Option | Meaning |
| --- | --- |
| `Name` | Optional provider/configuration name. |
| `Log4NetConfigFileName` | XML configuration path; defaults to `log4net.config`. |
| `LoggerRepository` | Explicit log4net repository name. |
| `OverrideCriticalLevelWith` | Maps Microsoft `Critical` to a configured log4net level name. |
| `PropertyOverrides` | Mutable get-only list of `NodeInfo` XML overrides. |
| `Watch` | Reloads the configuration file after changes. |
| `ExternalConfigurationSetup` | Leaves repository configuration to application code and skips provider configuration. |
| `UseWebOrAppConfig` | Reads log4net configuration from `web.config` or `app.config`. |
| `ConfigurationAssembly` | Assembly used to establish repository identity when no repository name is supplied. |
| `LoggingEventFactory` | Optional `ILog4NetLoggingEventFactory` replacement. |
| `LogLevelTranslator` | Optional `ILog4NetLogLevelTranslator` replacement. |

## Generic Host Example

```csharp
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ReactiveUI.Hosting.Extensions.Logging;
using ReactiveUI.Hosting.Extensions.Logging.Log4Net.Entities;

var builder = Host.CreateApplicationBuilder(args);

var log4NetOptions = new Log4NetProviderOptions("log4net.config", watch: true)
{
    Name = "Desktop",
    OverrideCriticalLevelWith = "FATAL",
};

var appenderOverride = new NodeInfo
{
    XPath = "/log4net/appender[@name='RollingFile']/file",
};
appenderOverride.Attributes["value"] = "logs/application.log";
log4NetOptions.PropertyOverrides.Add(appenderOverride);

builder.Logging.AddLog4Net(log4NetOptions);

using var host = builder.Build();
await host.RunAsync().ConfigureAwait(false);
```

If log4net is configured before the Generic Host starts, set
`ExternalConfigurationSetup = true` so the provider preserves that repository.
`PropertyOverrides` and `NodeInfo.Attributes` are get-only mutable collections: use
`Add` or index assignment instead of replacing the collection.

## Structured Message Properties

The default event factory preserves structured message fields, including
`{OriginalFormat}`, as Log4Net event properties. Numeric values, objects, and nulls
retain their types. A message such as `Order {OrderId}` exposes `OrderId` to a
Log4Net layout through `%property{OrderId}` as well as rendering the normal message.
This works with `LoggerMessage` delegates and generated logging methods.

Message fields take precedence over scope properties of the same name; duplicate
message keys use the last value. The reserved `eventId` property always contains the
actual Microsoft `EventId`. Existing scope formatting and message formatting are
unchanged.
