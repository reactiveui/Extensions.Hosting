// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.Runtime.CompilerServices;
using CsCheck;
using log4net;
using log4net.Core;
using ScopeSpec = ReactiveUI.Hosting.Extensions.DataLogging.Tests.Log4NetScopeModel.ScopeSpec;

namespace ReactiveUI.Hosting.Extensions.DataLogging.Tests;

/// <summary>Property checks for <see cref="Log4NetLoggingEventFactory"/> and <see cref="ILog4NetLoggingEventFactory"/>.</summary>
public sealed class Log4NetLoggingEventFactoryTests
{
    /// <summary>The marker value the hook writes into the event.</summary>
    private const string HookedValue = "hooked";

    /// <summary>The state number used when the state carries no fields.</summary>
    private const int NumberState = 5;

    /// <summary>The logger every event is created for.</summary>
    private static readonly log4net.Core.ILogger _logger = LogManager.GetLogger(new MemoryRepository(Level.All, Level.All).Name, "factory").Logger;

    /// <summary>Generates scopes in the order they are begun.</summary>
    private static readonly Gen<List<ScopeSpec>> _scopes = Log4NetScopeModel.Specs.List[0, 5];

    /// <summary>Generates message fields.</summary>
    private static readonly Gen<List<Field>> _fields = Gen.Select(Log4NetScopeModel.Keys, Log4NetScopeModel.FieldValues, static (key, value) => new Field(key, value)).List[0, 4];

    /// <summary>Generates the way message fields are supplied.</summary>
    private static readonly Gen<StateKind> _stateKinds = Gen.Enum<StateKind>();

    /// <summary>Generates one complete event creation request.</summary>
    private static readonly Gen<EventCase> _eventCases = Gen.Select(
        Log4NetLevelModel.AnyLogLevel,
        Log4NetLevelModel.CriticalOverrideText,
        Gen.Enum<TranslatorKind>(),
        Gen.String[0, 3].Null(),
        Gen.Bool,
        Gen.Int,
        static (level, overrideText, kind, message, withException, eventNumber) => new EventCase(level, overrideText, kind, message, withException, eventNumber));

    /// <summary>Selects how the message state supplies its fields.</summary>
    private enum StateKind
    {
        /// <summary>A read-only list of pairs.</summary>
        List = 0,

        /// <summary>An array of pairs.</summary>
        Array = 1,

        /// <summary>A sequence of pairs that is not a list.</summary>
        Lazy = 2,

        /// <summary>A dictionary of pairs.</summary>
        Dictionary = 3,

        /// <summary>A text that carries no fields.</summary>
        Text = 4,

        /// <summary>A number that carries no fields.</summary>
        Number = 5,

        /// <summary>A missing state.</summary>
        Missing = 6,
    }

    /// <summary>Selects how the translator of the options behaves.</summary>
    private enum TranslatorKind
    {
        /// <summary>The standard translator.</summary>
        Standard = 0,

        /// <summary>No translator is configured.</summary>
        Missing = 1,

        /// <summary>A translator that has no level for any input.</summary>
        NeverTranslates = 2,
    }

    /// <summary>Verifies scopes become properties by the joining rule for every scope shape, whatever the current culture.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CreateLoggingEvent_AnyScopes_JoinsValuesPerKeyWithInvariantFormatting() =>
        await Assert.That(static () => Gen.Select(_scopes, Gen.Bool).Sample(static pair => ScopesBecomeProperties(pair.Item1, pair.Item2))).ThrowsNothing();

    /// <summary>Verifies message fields override scope values, the last duplicate wins, values keep their type and the event identifier always wins.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CreateLoggingEvent_AnyMessageFields_OverrideScopesAndEventIdWins() =>
        await Assert.That(static () => Gen.Select(_scopes, _fields, _stateKinds, Gen.Int)
            .Sample(static tuple => FieldsOverrideScopes(tuple.Item1, tuple.Item2, tuple.Item3, tuple.Item4))).ThrowsNothing();

    /// <summary>Verifies an event exists only for a translatable level with a message or an exception, and carries the level, name, message, exception and repository.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CreateLoggingEvent_AnyLevelAndMessage_CreatesEventOnlyForTranslatableNonEmptyMessages() =>
        await Assert.That(static () => _eventCases.Sample(EventFollowsRules)).ThrowsNothing();

    /// <summary>Verifies missing options or logger are rejected, a missing scope provider is accepted, and the contract type behaves like the class.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CreateLoggingEvent_MissingArguments_RejectsOptionsAndLoggerOnly() =>
        await Assert.That(static () => Gen.Select(Gen.Bool, Gen.Bool, Gen.Bool)
            .Sample(static tuple => ArgumentsFollowRules(tuple.Item1, tuple.Item2, tuple.Item3))).ThrowsNothing();

    /// <summary>Verifies a derived factory's scope hook runs once per created event, receives that event and the scope provider, and decides whether scopes are applied.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EnrichWithScopes_OverriddenInDerivedFactory_RunsOncePerEventAndCanReplaceScopes() =>
        await Assert.That(static () => Gen.Select(_scopes, _fields, Log4NetScopeModel.Keys, Gen.Bool, Gen.Bool)
            .Sample(static tuple => HookFollowsRules(tuple.Item1, tuple.Item2, tuple.Item3, tuple.Item4, tuple.Item5))).ThrowsNothing();

    /// <summary>Checks scope properties against the joining model.</summary>
    /// <param name="specs">The scopes to begin.</param>
    /// <param name="unusualCulture">Whether to run under a culture that formats numbers differently.</param>
    /// <returns>true when the event properties equal the model.</returns>
    private static bool ScopesBecomeProperties(List<ScopeSpec> specs, bool unusualCulture)
    {
        var expected = Log4NetScopeModel.ExpectedProperties(specs);
        expected[Log4NetScopeModel.EventIdKey] = new EventId(0);
        var created = unusualCulture
            ? RunUnderUnusualCulture(() => CreateEvent(specs, new Log4NetLoggingEventFactory(), StateKind.Text, [], 0))
            : CreateEvent(specs, new Log4NetLoggingEventFactory(), StateKind.Text, [], 0);

        return created is not null && PropertiesEqual(created, expected);
    }

    /// <summary>Checks message fields against the override model.</summary>
    /// <param name="specs">The scopes to begin.</param>
    /// <param name="fields">The message fields.</param>
    /// <param name="kind">How the fields are supplied.</param>
    /// <param name="eventNumber">The event identifier number.</param>
    /// <returns>true when the event properties equal the model.</returns>
    private static bool FieldsOverrideScopes(List<ScopeSpec> specs, List<Field> fields, StateKind kind, int eventNumber)
    {
        var expected = Log4NetScopeModel.ExpectedProperties(specs);
        if (kind is StateKind.List or StateKind.Array or StateKind.Lazy or StateKind.Dictionary)
        {
            foreach (var field in fields)
            {
                expected[field.Key] = field.Value;
            }
        }

        expected[Log4NetScopeModel.EventIdKey] = new EventId(eventNumber);
        var created = CreateEvent(specs, new Log4NetLoggingEventFactory(), kind, fields, eventNumber);

        return created is not null && PropertiesEqual(created, expected);
    }

    /// <summary>Checks the creation rules for the event itself.</summary>
    /// <param name="eventCase">The request.</param>
    /// <returns>true when the result follows the rules.</returns>
    private static bool EventFollowsRules(EventCase eventCase)
    {
        var options = new Log4NetProviderOptions { OverrideCriticalLevelWith = eventCase.OverrideText, LogLevelTranslator = CreateTranslator(eventCase.Kind) };
        var translated = eventCase.Kind switch
        {
            TranslatorKind.Standard => Log4NetLevelModel.Expected(eventCase.Level, eventCase.OverrideText),
            _ => null,
        };
        var formatterCalls = 0;
        var exception = eventCase.WithException ? new InvalidOperationException("failure") : null;
        var candidate = new MessageCandidate<string?>(eventCase.Level, new(eventCase.EventNumber), eventCase.Message, exception, (state, ignored) =>
        {
            _ = Interlocked.Increment(ref formatterCalls);
            return state!;
        });
        options.LoggingEventFactory = new Log4NetLoggingEventFactory();

        var created = options.LoggingEventFactory.CreateLoggingEvent(in candidate, _logger, options, new ListScopeProvider([]));
        var expectsEvent = translated is not null && (!string.IsNullOrEmpty(eventCase.Message) || exception is not null);

        return formatterCalls <= 1
            && (created is null ? !expectsEvent : expectsEvent && EventMatches(created, translated!, eventCase, exception));
    }

    /// <summary>Checks the fixed fields of a created event.</summary>
    /// <param name="created">The event.</param>
    /// <param name="translated">The level the event must have.</param>
    /// <param name="eventCase">The request.</param>
    /// <param name="exception">The exception that was logged.</param>
    /// <returns>true when the fields match.</returns>
    private static bool EventMatches(LoggingEvent created, Level translated, EventCase eventCase, Exception? exception) =>
        Equals(created.Level, translated)
            && created.LoggerName == _logger.Name
            && Equals(created.MessageObject, eventCase.Message)
            && ReferenceEquals(created.ExceptionObject, exception)
            && ReferenceEquals(created.Repository, _logger.Repository)
            && Equals(created.Properties[Log4NetScopeModel.EventIdKey], new EventId(eventCase.EventNumber));

    /// <summary>Checks the argument rules.</summary>
    /// <param name="nullOptions">Whether the options are missing.</param>
    /// <param name="nullLogger">Whether the logger is missing.</param>
    /// <param name="nullScopeProvider">Whether the scope provider is missing.</param>
    /// <returns>true when the call behaves as documented.</returns>
    private static bool ArgumentsFollowRules(bool nullOptions, bool nullLogger, bool nullScopeProvider)
    {
        var options = new Log4NetProviderOptions { LogLevelTranslator = new Log4NetLogLevelTranslator(), LoggingEventFactory = new Log4NetLoggingEventFactory() };
        var candidate = new MessageCandidate<string>(LogLevel.Information, new(1), "text", null, static (state, ignored) => state);
        var contract = options.LoggingEventFactory;
        LoggingEvent? created = null;
        var logger = nullLogger ? null! : _logger;
        var checkedOptions = nullOptions ? null! : options;
        var scopeProvider = nullScopeProvider ? null! : new ListScopeProvider([]);
        var thrown = Record(() => created = contract.CreateLoggingEvent(in candidate, logger, checkedOptions, scopeProvider));

        return nullOptions || nullLogger ? thrown is ArgumentNullException && created is null : thrown is null && created is not null;
    }

    /// <summary>Checks the hook rules of a derived factory.</summary>
    /// <param name="specs">The scopes to begin.</param>
    /// <param name="fields">The message fields.</param>
    /// <param name="hookKey">The property the hook writes.</param>
    /// <param name="callBase">Whether the hook also applies the standard scope handling.</param>
    /// <param name="createsEvent">Whether the message is non-empty so an event is created.</param>
    /// <returns>true when the hook behaves as documented.</returns>
    private static bool HookFollowsRules(List<ScopeSpec> specs, List<Field> fields, string hookKey, bool callBase, bool createsEvent)
    {
        var factory = new HookedFactory(hookKey, callBase);
        var provider = new ListScopeProvider(Log4NetScopeModel.BuildAll(specs));
        var message = createsEvent ? "text" : string.Empty;
        var created = CreateEvent(provider, factory, StateKind.List, fields, 0, message);

        if (!createsEvent)
        {
            return created is null && factory.Calls == 0;
        }

        var expected = callBase ? Log4NetScopeModel.ExpectedProperties(specs) : [];
        expected[hookKey] = HookedValue;
        foreach (var field in fields)
        {
            expected[field.Key] = field.Value;
        }

        expected[Log4NetScopeModel.EventIdKey] = new EventId(0);
        return created is not null
            && factory.Calls == 1
            && ReferenceEquals(factory.LastEvent, created)
            && ReferenceEquals(factory.LastProvider, provider)
            && PropertiesEqual(created, expected);
    }

    /// <summary>Creates an event for scopes and message fields.</summary>
    /// <param name="specs">The scopes to begin.</param>
    /// <param name="factory">The factory to use.</param>
    /// <param name="kind">How the fields are supplied.</param>
    /// <param name="fields">The message fields.</param>
    /// <param name="eventNumber">The event identifier number.</param>
    /// <returns>The created event.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static LoggingEvent? CreateEvent(List<ScopeSpec> specs, ILog4NetLoggingEventFactory factory, StateKind kind, List<Field> fields, int eventNumber) =>
        CreateEvent(new ListScopeProvider(Log4NetScopeModel.BuildAll(specs)), factory, kind, fields, eventNumber, "text");

    /// <summary>Creates an event for a scope provider and message fields.</summary>
    /// <param name="provider">The scope provider.</param>
    /// <param name="factory">The factory to use.</param>
    /// <param name="kind">How the fields are supplied.</param>
    /// <param name="fields">The message fields.</param>
    /// <param name="eventNumber">The event identifier number.</param>
    /// <param name="message">The formatted message.</param>
    /// <returns>The created event.</returns>
    private static LoggingEvent? CreateEvent(IExternalScopeProvider provider, ILog4NetLoggingEventFactory factory, StateKind kind, List<Field> fields, int eventNumber, string message)
    {
        var options = new Log4NetProviderOptions { LogLevelTranslator = new Log4NetLogLevelTranslator() };
        var candidate = new MessageCandidate<object?>(LogLevel.Warning, new(eventNumber), BuildState(kind, fields), null, (state, ignored) => message);
        return factory.CreateLoggingEvent(in candidate, _logger, options, provider);
    }

    /// <summary>Builds the message state of a kind.</summary>
    /// <param name="kind">How the fields are supplied.</param>
    /// <param name="fields">The message fields.</param>
    /// <returns>The state object.</returns>
    private static object? BuildState(StateKind kind, List<Field> fields)
    {
        var pairs = new List<KeyValuePair<string, object?>>(fields.Count);
        foreach (var field in fields)
        {
            pairs.Add(new(field.Key, field.Value));
        }

        return kind switch
        {
            StateKind.List => pairs,
            StateKind.Array => pairs.ToArray(),
            StateKind.Lazy => new Log4NetScopeModel.LazyPairs<object?>(pairs),
            StateKind.Dictionary => ToDictionary(pairs),
            StateKind.Text => "state",
            StateKind.Number => NumberState,
            _ => null,
        };
    }

    /// <summary>Builds a dictionary where a later pair replaces an earlier one with the same key.</summary>
    /// <param name="pairs">The pairs in order.</param>
    /// <returns>The dictionary.</returns>
    private static Dictionary<string, object?> ToDictionary(List<KeyValuePair<string, object?>> pairs)
    {
        var dictionary = new Dictionary<string, object?>(StringComparer.Ordinal);
        foreach (var pair in pairs)
        {
            dictionary[pair.Key] = pair.Value;
        }

        return dictionary;
    }

    /// <summary>Creates the translator of a kind.</summary>
    /// <param name="kind">The kind to create.</param>
    /// <returns>The translator, or null for the missing kind.</returns>
    private static ILog4NetLogLevelTranslator? CreateTranslator(TranslatorKind kind) => kind switch
    {
        TranslatorKind.Standard => new Log4NetLogLevelTranslator(),
        TranslatorKind.NeverTranslates => new FixedLevelTranslator(null),
        _ => null,
    };

    /// <summary>Compares the properties of an event with the expected ones.</summary>
    /// <param name="created">The event.</param>
    /// <param name="expected">The expected property values by name.</param>
    /// <returns>true when both hold the same names and values.</returns>
    private static bool PropertiesEqual(LoggingEvent created, Dictionary<string, object?> expected)
    {
        var keys = created.Properties.GetKeys();
        if (keys.Length != expected.Count)
        {
            return false;
        }

        foreach (var pair in expected)
        {
            if (!created.Properties.Contains(pair.Key) || !Equals(created.Properties[pair.Key], pair.Value))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Runs a function with the current culture replaced by one that formats numbers differently.</summary>
    /// <param name="function">The function to run.</param>
    /// <returns>What the function returned.</returns>
    private static LoggingEvent? RunUnderUnusualCulture(Func<LoggingEvent?> function)
    {
        var original = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = Log4NetScopeModel.CreateUnusualCulture();
        try
        {
            return function();
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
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

    /// <summary>Provides a scope provider that reports a fixed list of scopes, oldest first.</summary>
    /// <param name="scopes">The scopes to report.</param>
    private sealed class ListScopeProvider(List<object?> scopes) : IExternalScopeProvider
    {
        /// <inheritdoc/>
        public void ForEachScope<TState>(Action<object?, TState> callback, TState state)
        {
            foreach (var scope in scopes)
            {
                callback(scope, state);
            }
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IDisposable Push(object? state) => throw new NotSupportedException();
    }

    /// <summary>Provides a factory that overrides the scope hook.</summary>
    /// <param name="key">The property the hook writes.</param>
    /// <param name="callBase">Whether the hook also applies the standard scope handling.</param>
    private sealed class HookedFactory(string key, bool callBase) : Log4NetLoggingEventFactory
    {
        /// <summary>Gets the number of times the hook ran.</summary>
        internal int Calls { get; private set; }

        /// <summary>Gets the event the hook last received.</summary>
        internal LoggingEvent? LastEvent { get; private set; }

        /// <summary>Gets the scope provider the hook last received.</summary>
        internal IExternalScopeProvider? LastProvider { get; private set; }

        /// <inheritdoc/>
        protected override void EnrichWithScopes(LoggingEvent loggingEvent, IExternalScopeProvider scopeProvider)
        {
            Calls++;
            LastEvent = loggingEvent;
            LastProvider = scopeProvider;
            if (callBase)
            {
                base.EnrichWithScopes(loggingEvent, scopeProvider);
            }

            loggingEvent.Properties[key] = HookedValue;
        }
    }

    /// <summary>Describes a message field.</summary>
    /// <param name="Key">The field name.</param>
    /// <param name="Value">The field value.</param>
    private sealed record Field(string Key, object? Value);

    /// <summary>Describes an event creation request.</summary>
    /// <param name="Level">The level to log at.</param>
    /// <param name="OverrideText">The critical override text.</param>
    /// <param name="Kind">The kind of translator.</param>
    /// <param name="Message">The formatted message, which may be missing.</param>
    /// <param name="WithException">Whether an exception is logged.</param>
    /// <param name="EventNumber">The event identifier number.</param>
    private sealed record EventCase(LogLevel Level, string OverrideText, TranslatorKind Kind, string? Message, bool WithException, int EventNumber);
}
