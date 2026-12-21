// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using CsCheck;
using log4net.Core;

namespace ReactiveUI.Hosting.Extensions.DataLogging.Tests;

/// <summary>Property checks for <see cref="Log4NetLogger"/>.</summary>
public sealed class Log4NetLoggerTests
{
    /// <summary>The name of the parent logger the level checks configure.</summary>
    private const string ParentName = "outer";

    /// <summary>The name of the logger under test.</summary>
    private const string ChildName = "outer.inner";

    /// <summary>The key of the scope property the default event factory writes.</summary>
    private const string ScopeKey = "scope";

    /// <summary>The key of the event identifier property.</summary>
    private const string EventIdKey = "eventId";

    /// <summary>The repository choice that leaves the repository name missing.</summary>
    private const int MissingRepository = 0;

    /// <summary>The repository choice that gives an empty repository name.</summary>
    private const int EmptyRepository = 1;

    /// <summary>The repository choice that gives a blank repository name.</summary>
    private const int BlankRepository = 2;

    /// <summary>The token every push to the recording scope provider returns.</summary>
    private static readonly IDisposable _scopeToken = new TokenScope();

    /// <summary>Generates a full logger configuration.</summary>
    private static readonly Gen<LoggerSetup> _setups = Gen.Select(
        Log4NetLevelModel.AnyLevel,
        Log4NetLevelModel.AnyLevel,
        Log4NetLevelModel.AnyLevel.Null(),
        Log4NetLevelModel.AnyLevel.Null(),
        Gen.Enum<TranslatorKind>(),
        Log4NetLevelModel.CriticalOverrideText,
        static (root, threshold, parent, own, kind, overrideText) => new LoggerSetup(root, threshold, parent, own, kind, overrideText));

    /// <summary>Generates scope texts that are never empty, so each one counts in the joined value.</summary>
    private static readonly Gen<List<string>> _scopeTexts = Gen.String[1, 4].List[0, 4];

    /// <summary>Generates one logging call together with the logger it is made on.</summary>
    private static readonly Gen<LogCase> _logCases = Gen.Select(
        _setups,
        Log4NetLevelModel.AnyLogLevel,
        Gen.Enum<FactoryKind>(),
        Gen.String[0, 6],
        Gen.Bool,
        Gen.Bool,
        _scopeTexts,
        Gen.Int,
        static (setup, level, factory, message, withException, withFormatter, scopes, eventNumber) =>
            new LogCase(setup, level, factory, message, withException, withFormatter, scopes, eventNumber));

    /// <summary>Generates states of two different types for scopes.</summary>
    private static readonly Gen<object> _scopeStates = Gen.OneOf(
        Gen.Int.Select(static number => (object)number),
        Gen.String[0, 5].Select(static text => (object)text));

    /// <summary>Selects how the translator of a logger behaves.</summary>
    private enum TranslatorKind
    {
        /// <summary>The standard translator.</summary>
        Standard = 0,

        /// <summary>No translator is configured.</summary>
        Missing = 1,

        /// <summary>A translator that has no level for any input.</summary>
        NeverTranslates = 2,

        /// <summary>A translator that gives the warning level for every input.</summary>
        AlwaysWarning = 3,
    }

    /// <summary>Selects how the logging event factory of a logger behaves.</summary>
    private enum FactoryKind
    {
        /// <summary>The standard factory.</summary>
        Standard = 0,

        /// <summary>No factory is configured.</summary>
        Missing = 1,

        /// <summary>A factory that counts its calls and creates nothing.</summary>
        Counting = 2,
    }

    /// <summary>Verifies <c>IsEnabled</c> is true when the translated level reaches the repository threshold and the effective level, false for none, and an error for an unmapped level.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task IsEnabled_AnyLevelThresholdAndLoggerLevels_FollowsLevelComparison() =>
        await Assert.That(static () => Gen.Select(_setups, Log4NetLevelModel.AnyLogLevel)
            .Sample(static pair => IsEnabledFollowsModel(pair.Item1, pair.Item2))).ThrowsNothing();

    /// <summary>Verifies <c>Log</c> stores one event only when the level is enabled, the factory creates an event and the message is not empty, and formats nothing otherwise.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Log_AnyLevelFactoryAndMessage_StoresEventsOnlyWhenEnabled() =>
        await Assert.That(static () => _logCases.Sample(LogFollowsModel)).ThrowsNothing();

    /// <summary>Verifies the constructor rejects missing arguments and exposes the configured name for the default and for a named repository.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Constructor_AnyNameAndRepository_RejectsMissingArgumentsAndExposesName() =>
        await Assert.That(static () => Gen.Select(Gen.String[0, 10], Gen.Int[0, 3], Gen.Bool, Gen.Bool)
            .Sample(static tuple => ConstructorFollowsRules(tuple.Item1, tuple.Item2, tuple.Item3, tuple.Item4))).ThrowsNothing();

    /// <summary>Verifies <c>BeginScope</c> hands the state to the scope provider unchanged and returns what the provider returns.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task BeginScope_AnyStates_ForwardsToScopeProvider() =>
        await Assert.That(static () => _scopeStates.List.Sample(BeginScopeForwards)).ThrowsNothing();

    /// <summary>Verifies scopes begun through the logger are seen oldest first by a real scope provider and disappear in reverse order when disposed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task BeginScope_AnyPushAndPopSequence_MatchesStackModel() =>
        await Assert.That(static () => Gen.Select(Gen.Bool, Gen.String[0, 4]).List.Sample(ScopesMatchStack)).ThrowsNothing();

    /// <summary>Checks <c>IsEnabled</c> against the level comparison model.</summary>
    /// <param name="setup">The logger configuration.</param>
    /// <param name="logLevel">The level to check.</param>
    /// <returns>true when the logger agrees with the model.</returns>
    private static bool IsEnabledFollowsModel(LoggerSetup setup, LogLevel logLevel)
    {
        var repository = CreateRepository(setup);
        var logger = new Log4NetLogger(CreateOptions(repository, setup, FactoryKind.Standard, out _), new LoggerExternalScopeProvider());

        return Observe(logger, logLevel) == Expected(setup, logLevel);
    }

    /// <summary>Checks <c>Log</c> against the model.</summary>
    /// <param name="logCase">The logging call to make.</param>
    /// <returns>true when the stored events match the model.</returns>
    private static bool LogFollowsModel(LogCase logCase)
    {
        var run = RunLog(logCase);
        var expected = Expected(logCase.Setup, logCase.Level);

        if (expected.ThrewOutOfRange)
        {
            return run.Thrown is ArgumentOutOfRangeException && run.Events.Length == 0 && run.FormatterCalls == 0;
        }

        if (!expected.Enabled)
        {
            return run.Thrown is null && run.Events.Length == 0 && run.FormatterCalls == 0 && run.FactoryCalls == 0;
        }

        return logCase.WithFormatter ? EnabledCallMatches(logCase, run) : run.Thrown is ArgumentNullException && run.Events.Length == 0;
    }

    /// <summary>Checks an enabled call that supplied a formatter.</summary>
    /// <param name="logCase">The logging call that was made.</param>
    /// <param name="run">What the call did.</param>
    /// <returns>true when the effects match the factory kind.</returns>
    private static bool EnabledCallMatches(LogCase logCase, LogRun run)
    {
        if (run.Thrown is not null)
        {
            return false;
        }

        return logCase.Factory switch
        {
            FactoryKind.Standard => StandardEventMatches(logCase, run),
            FactoryKind.Counting => run.Events.Length == 0 && run.FactoryCalls == 1 && run.FormatterCalls == 0,
            _ => run.Events.Length == 0 && run.FormatterCalls == 0,
        };
    }

    /// <summary>Performs a logging call on a fresh repository.</summary>
    /// <param name="logCase">The logging call to make.</param>
    /// <returns>What the call did.</returns>
    private static LogRun RunLog(LogCase logCase)
    {
        var repository = CreateRepository(logCase.Setup);
        var logger = new Log4NetLogger(CreateOptions(repository, logCase.Setup, logCase.Factory, out var countingFactory), new LoggerExternalScopeProvider());
        foreach (var scope in logCase.Scopes)
        {
            _ = logger.BeginScope(scope);
        }

        var formatterCalls = 0;
        Func<string, Exception?, string>? formatter = null;
        if (logCase.WithFormatter)
        {
            formatter = (state, ignored) =>
            {
                _ = Interlocked.Increment(ref formatterCalls);
                return state;
            };
        }

        Exception? exception = logCase.WithException ? new InvalidOperationException(logCase.Message) : null;
        var thrown = Record(() => logger.Log(logCase.Level, new(logCase.EventNumber), logCase.Message, exception, formatter!));
        return new(thrown, exception, repository.Events, formatterCalls, countingFactory?.Calls ?? 0);
    }

    /// <summary>Checks the single event the standard factory must have stored.</summary>
    /// <param name="logCase">The logging call that was made.</param>
    /// <param name="run">What the call did.</param>
    /// <returns>true when the stored events match.</returns>
    private static bool StandardEventMatches(LogCase logCase, LogRun run)
    {
        if (run.FormatterCalls != 1)
        {
            return false;
        }

        var storesNothing = logCase.Message.Length == 0 && run.Exception is null;
        return storesNothing ? run.Events.Length == 0 : run.Events.Length == 1 && StoredEventMatches(logCase, run, run.Events[0]);
    }

    /// <summary>Checks the properties of the stored event.</summary>
    /// <param name="logCase">The logging call that was made.</param>
    /// <param name="run">What the call did.</param>
    /// <param name="stored">The stored event.</param>
    /// <returns>true when the event has the expected level, text, exception and properties.</returns>
    private static bool StoredEventMatches(LogCase logCase, LogRun run, LoggingEvent stored)
    {
        var expectedScope = logCase.Scopes.Count == 0 ? null : string.Join(' ', logCase.Scopes);
        return Equals(stored.Level, TranslatedLevel(logCase.Setup, logCase.Level))
            && stored.LoggerName == ChildName
            && Equals(stored.MessageObject, logCase.Message)
            && ReferenceEquals(stored.ExceptionObject, run.Exception)
            && Equals(stored.Properties[EventIdKey], new EventId(logCase.EventNumber))
            && stored.Properties[ScopeKey] as string == expectedScope;
    }

    /// <summary>Checks the constructor rules.</summary>
    /// <param name="name">The logger name.</param>
    /// <param name="repositoryChoice">Selects a missing, empty, blank or named repository.</param>
    /// <param name="nullOptions">Whether the options are missing.</param>
    /// <param name="nullScopeProvider">Whether the scope provider is missing.</param>
    /// <returns>true when the constructor behaves as documented.</returns>
    private static bool ConstructorFollowsRules(string name, int repositoryChoice, bool nullOptions, bool nullScopeProvider)
    {
        var options = new Log4NetProviderOptions { Name = name, LoggerRepository = RepositoryName(repositoryChoice) };
        var scopeProvider = new LoggerExternalScopeProvider();
        var thrown = Record(() => GC.KeepAlive(new Log4NetLogger(nullOptions ? null! : options, nullScopeProvider ? null! : scopeProvider)));

        return nullOptions || nullScopeProvider
            ? thrown is ArgumentNullException
            : thrown is null && new Log4NetLogger(options, scopeProvider).Name == name;
    }

    /// <summary>Selects the repository name for a choice.</summary>
    /// <param name="repositoryChoice">The choice made by the generator.</param>
    /// <returns>A missing, empty or blank name, or the name of a new repository.</returns>
    private static string? RepositoryName(int repositoryChoice) => repositoryChoice switch
    {
        MissingRepository => null,
        EmptyRepository => string.Empty,
        BlankRepository => "  ",
        _ => new MemoryRepository(Level.All, Level.All).Name,
    };

    /// <summary>Checks <c>BeginScope</c> forwards to a recording provider.</summary>
    /// <param name="states">The states to begin.</param>
    /// <returns>true when each state reached the provider and its result was returned.</returns>
    private static bool BeginScopeForwards(List<object> states)
    {
        var provider = new RecordingScopeProvider();
        var logger = new Log4NetLogger(new Log4NetProviderOptions { Name = ChildName }, provider);

        foreach (var state in states)
        {
            if (!ReferenceEquals(logger.BeginScope(state), _scopeToken))
            {
                return false;
            }
        }

        return provider.Pushed.SequenceEqual(states);
    }

    /// <summary>Checks scopes against a stack model.</summary>
    /// <param name="operations">Per operation, true to begin a scope with the text and false to dispose the newest one.</param>
    /// <returns>true when the visible scopes always equal the model.</returns>
    private static bool ScopesMatchStack(List<(bool Push, string Text)> operations)
    {
        var provider = new LoggerExternalScopeProvider();
        var logger = new Log4NetLogger(new Log4NetProviderOptions { Name = ChildName }, provider);
        var open = new Stack<IDisposable>();
        var model = new List<string>();

        foreach (var (push, text) in operations)
        {
            if (push)
            {
                open.Push(logger.BeginScope(text)!);
                model.Add(text);
            }
            else if (open.Count > 0)
            {
                open.Pop().Dispose();
                model.RemoveAt(model.Count - 1);
            }

            if (!VisibleScopes(provider).SequenceEqual(model))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Reads the scopes a provider currently reports.</summary>
    /// <param name="provider">The provider to ask.</param>
    /// <returns>The scope texts in the order reported.</returns>
    private static List<string> VisibleScopes(LoggerExternalScopeProvider provider)
    {
        var seen = new List<string>();
        provider.ForEachScope(static (scope, list) => list.Add((string)scope!), seen);
        return seen;
    }

    /// <summary>Creates a repository with the levels of a configuration.</summary>
    /// <param name="setup">The logger configuration.</param>
    /// <returns>The repository.</returns>
    private static MemoryRepository CreateRepository(LoggerSetup setup)
    {
        var repository = new MemoryRepository(setup.Root, setup.Threshold);
        repository.SetLoggerLevel(ParentName, setup.Parent);
        repository.SetLoggerLevel(ChildName, setup.Own);
        return repository;
    }

    /// <summary>Creates the options for a logger over a repository.</summary>
    /// <param name="repository">The repository the logger writes to.</param>
    /// <param name="setup">The logger configuration.</param>
    /// <param name="factoryKind">The kind of event factory.</param>
    /// <param name="countingFactory">The counting factory when one was created.</param>
    /// <returns>The options.</returns>
    private static Log4NetProviderOptions CreateOptions(MemoryRepository repository, LoggerSetup setup, FactoryKind factoryKind, out NullLoggingEventFactory? countingFactory)
    {
        countingFactory = factoryKind == FactoryKind.Counting ? new() : null;
        return new Log4NetProviderOptions
        {
            Name = ChildName,
            LoggerRepository = repository.Name,
            OverrideCriticalLevelWith = setup.OverrideText,
            LogLevelTranslator = CreateTranslator(setup.Kind),
            LoggingEventFactory = factoryKind switch
            {
                FactoryKind.Standard => new Log4NetLoggingEventFactory(),
                FactoryKind.Counting => countingFactory,
                _ => null,
            },
        };
    }

    /// <summary>Creates the translator of a kind.</summary>
    /// <param name="kind">The kind to create.</param>
    /// <returns>The translator, or null for the missing kind.</returns>
    private static ILog4NetLogLevelTranslator? CreateTranslator(TranslatorKind kind) => kind switch
    {
        TranslatorKind.Standard => new Log4NetLogLevelTranslator(),
        TranslatorKind.NeverTranslates => new FixedLevelTranslator(null),
        TranslatorKind.AlwaysWarning => new FixedLevelTranslator(Level.Warn),
        _ => null,
    };

    /// <summary>Computes the level the translator of a configuration gives.</summary>
    /// <param name="setup">The logger configuration.</param>
    /// <param name="logLevel">The level to translate.</param>
    /// <returns>The level, or null when none applies.</returns>
    private static Level? TranslatedLevel(LoggerSetup setup, LogLevel logLevel) => setup.Kind switch
    {
        TranslatorKind.Standard => Log4NetLevelModel.Expected(logLevel, setup.OverrideText),
        TranslatorKind.AlwaysWarning => Level.Warn,
        _ => null,
    };

    /// <summary>Computes the outcome <c>IsEnabled</c> must give.</summary>
    /// <param name="setup">The logger configuration.</param>
    /// <param name="logLevel">The level to check.</param>
    /// <returns>The expected outcome.</returns>
    private static Outcome Expected(LoggerSetup setup, LogLevel logLevel)
    {
        var translated = TranslatedLevel(setup, logLevel);
        return translated is null
            ? new(false, logLevel != LogLevel.None)
            : new(Log4NetLevelModel.IsEnabled(translated, setup.Threshold, setup.Own ?? setup.Parent ?? setup.Root), false);
    }

    /// <summary>Calls <c>IsEnabled</c> and records whether it threw the range error.</summary>
    /// <param name="logger">The logger to ask.</param>
    /// <param name="logLevel">The level to check.</param>
    /// <returns>The observed outcome.</returns>
    private static Outcome Observe(Log4NetLogger logger, LogLevel logLevel)
    {
        try
        {
            return new(logger.IsEnabled(logLevel), false);
        }
        catch (ArgumentOutOfRangeException)
        {
            return new(false, true);
        }
    }

    /// <summary>Runs an action and returns what it threw.</summary>
    /// <param name="action">The action to run.</param>
    /// <returns>The exception thrown, or null.</returns>
    private static Exception? Record(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }

    /// <summary>Describes what a level check observed.</summary>
    /// <param name="Enabled">The result returned.</param>
    /// <param name="ThrewOutOfRange">Whether the range error was thrown.</param>
    private readonly record struct Outcome(bool Enabled, bool ThrewOutOfRange);

    /// <summary>Provides the disposable every push to the recording scope provider returns.</summary>
    private sealed class TokenScope : IDisposable
    {
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Dispose()
        {
        }
    }

    /// <summary>Provides a scope provider that records the states pushed to it.</summary>
    private sealed class RecordingScopeProvider : IExternalScopeProvider
    {
        /// <summary>Gets the states pushed so far.</summary>
        internal List<object?> Pushed { get; } = [];

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void ForEachScope<TState>(Action<object?, TState> callback, TState state)
        {
        }

        /// <inheritdoc/>
        public IDisposable Push(object? state)
        {
            Pushed.Add(state);
            return _scopeToken;
        }
    }

    /// <summary>Describes a logger configuration.</summary>
    /// <param name="Root">The level of the root logger.</param>
    /// <param name="Threshold">The repository threshold.</param>
    /// <param name="Parent">The level of the parent logger, or null to inherit.</param>
    /// <param name="Own">The level of the logger, or null to inherit.</param>
    /// <param name="Kind">The kind of translator.</param>
    /// <param name="OverrideText">The critical override text.</param>
    private sealed record LoggerSetup(Level Root, Level Threshold, Level? Parent, Level? Own, TranslatorKind Kind, string OverrideText);

    /// <summary>Describes a logging call and the logger it is made on.</summary>
    /// <param name="Setup">The logger configuration.</param>
    /// <param name="Level">The level to log at.</param>
    /// <param name="Factory">The kind of event factory.</param>
    /// <param name="Message">The text the formatter returns.</param>
    /// <param name="WithException">Whether an exception is logged.</param>
    /// <param name="WithFormatter">Whether a formatter is supplied.</param>
    /// <param name="Scopes">The scopes to begin before logging.</param>
    /// <param name="EventNumber">The event identifier number.</param>
    private sealed record LogCase(
        LoggerSetup Setup,
        LogLevel Level,
        FactoryKind Factory,
        string Message,
        bool WithException,
        bool WithFormatter,
        List<string> Scopes,
        int EventNumber);

    /// <summary>Describes what a logging call did.</summary>
    /// <param name="Thrown">The exception the call threw, or null.</param>
    /// <param name="Exception">The exception that was logged, or null.</param>
    /// <param name="Events">The events stored in the repository.</param>
    /// <param name="FormatterCalls">How many times the formatter ran.</param>
    /// <param name="FactoryCalls">How many times the counting factory ran.</param>
    private sealed record LogRun(Exception? Thrown, Exception? Exception, LoggingEvent[] Events, int FormatterCalls, int FactoryCalls);
}
