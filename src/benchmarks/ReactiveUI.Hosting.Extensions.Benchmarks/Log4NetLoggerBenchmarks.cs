// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using log4net;
using log4net.Appender;
using log4net.Config;
using log4net.Repository;
using log4net.Repository.Hierarchy;
using Level = log4net.Core.Level;
using LoggingEvent = log4net.Core.LoggingEvent;

namespace ReactiveUI.Hosting.Extensions.Benchmarks;

/// <summary>Measures the per-call cost of the Log4Net logger for disabled, plain, structured and scoped messages.</summary>
[MemoryDiagnoser]
[DebuggerDisplay("Repository = {RepositoryName,nq}")]
public class Log4NetLoggerBenchmarks
{
    /// <summary>The log4net repository name used by the benchmark logger.</summary>
    private const string RepositoryName = "ReactiveUI.Hosting.Extensions.Benchmarks";

    /// <summary>The item count written into structured messages.</summary>
    private const int ItemCount = 42;

    /// <summary>The customer name written into structured messages.</summary>
    private const string CustomerName = "contoso";

    /// <summary>The request or tenant identifier written into scopes.</summary>
    private const int ScopeId = 7;

    /// <summary>A message with two structured fields, written through a cached delegate.</summary>
    private static readonly Action<ILogger, int, string, Exception?> _structuredMessage =
        LoggerMessage.Define<int, string>(LogLevel.Information, new(1, "Structured"), "Processed {Count} items for {Customer}");

    /// <summary>A debug message that is below the configured threshold.</summary>
    private static readonly Action<ILogger, int, Exception?> _debugMessage =
        LoggerMessage.Define<int>(LogLevel.Debug, new(2, "BelowThreshold"), "Below threshold value {Value}");

    /// <summary>A message scope with one structured field.</summary>
    private static readonly Func<ILogger, int, IDisposable?> _requestScope =
        LoggerMessage.DefineScope<int>("Request {RequestId}");

    /// <summary>A scope that is neither text, a key/value collection nor a tuple, created once so the benchmark does not allocate it.</summary>
    private static readonly ObjectScope _objectScope = new();

    /// <summary>The logger under test.</summary>
    private Log4NetLogger _logger = null!;

    /// <summary>Creates a repository that keeps Information and above and discards every appended event.</summary>
    [GlobalSetup]
    public void Setup()
    {
        var repository = FindOrCreateRepository();
        _ = BasicConfigurator.Configure(repository, new DiscardingAppender());
        ((Hierarchy)repository).Root.Level = Level.Info;

        var options = new Log4NetProviderOptions
        {
            Name = "Benchmark",
            LoggerRepository = RepositoryName,
            ExternalConfigurationSetup = true,
            LoggingEventFactory = new Log4NetLoggingEventFactory(),
            LogLevelTranslator = new Log4NetLogLevelTranslator(),
        };

        _logger = new(options, new LoggerExternalScopeProvider());
    }

    /// <summary>Checks an enabled level.</summary>
    /// <returns>Whether the level is enabled.</returns>
    [Benchmark]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsEnabled() => _logger.IsEnabled(LogLevel.Information);

    /// <summary>Writes a message below the configured level, which must be rejected before any work.</summary>
    [Benchmark]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void LogBelowThreshold() => _debugMessage(_logger, ItemCount, null);

    /// <summary>Writes a structured message with two fields and no scopes.</summary>
    [Benchmark]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void LogStructured() => _structuredMessage(_logger, ItemCount, CustomerName, null);

    /// <summary>Writes a structured message inside a structured scope and a plain string scope.</summary>
    [Benchmark]
    public void LogStructuredInScopes()
    {
        using var requestScope = _requestScope(_logger, ScopeId);
        using var textScope = _logger.BeginScope("checkout");
        _structuredMessage(_logger, ItemCount, CustomerName, null);
    }

    /// <summary>Writes a structured message inside a key/value tuple scope.</summary>
    [Benchmark]
    public void LogStructuredInTupleScope()
    {
        using var tupleScope = _logger.BeginScope(("tenant", ScopeId));
        _structuredMessage(_logger, ItemCount, CustomerName, null);
    }

    /// <summary>Writes a structured message inside a scope that is a plain object, which falls back to its text.</summary>
    [Benchmark]
    public void LogStructuredInObjectScope()
    {
        using var objectScope = _logger.BeginScope(_objectScope);
        _structuredMessage(_logger, ItemCount, CustomerName, null);
    }

    /// <summary>Returns the benchmark repository, creating it on first use.</summary>
    /// <returns>The log4net repository.</returns>
    private static ILoggerRepository FindOrCreateRepository()
    {
        foreach (var repository in LogManager.GetAllRepositories())
        {
            if (repository.Name == RepositoryName)
            {
                return repository;
            }
        }

        return LogManager.CreateRepository(RepositoryName);
    }

    /// <summary>A scope object that only has a text form.</summary>
    private sealed class ObjectScope
    {
        /// <inheritdoc/>
        public override string ToString() => "object-scope";
    }

    /// <summary>An appender that accepts every event and keeps nothing, so only the logger pipeline is measured.</summary>
    private sealed class DiscardingAppender : AppenderSkeleton
    {
        /// <inheritdoc/>
        protected override void Append(LoggingEvent loggingEvent)
        {
        }
    }
}
