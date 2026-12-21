// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using CsCheck;
using log4net.Core;
using ILogger = Microsoft.Extensions.Logging.ILogger;

namespace ReactiveUI.Hosting.Extensions.DataLogging.Tests;

/// <summary>Property checks for the loggers and scope handling of <see cref="Log4NetProvider"/>.</summary>
public sealed partial class Log4NetProviderTests
{
    /// <summary>The scope handling the provider starts with.</summary>
    private const int DefaultScopeProvider = 0;

    /// <summary>A recording scope provider supplied by the test.</summary>
    private const int CustomScopeProvider = 1;

    /// <summary>The category the logging check uses.</summary>
    private const string LogCategory = "category";

    /// <summary>Provides a small alphabet so names tie and differ only by letter case.</summary>
    private static readonly Gen<string> _categoryNames = Gen.String[Gen.Char["abAB."], 0, 3];

    /// <summary>Provides scope states of two types.</summary>
    private static readonly Gen<object> _scopeStates = Gen.OneOf(
        Gen.Int.Select(static number => (object)number),
        Gen.String[0, 5].Select(static text => (object)text));

    /// <summary>Generates one logging call through a provider.</summary>
    private static readonly Gen<ProviderLogCase> _providerLogCases = Gen.Select(
        Log4NetLevelModel.CriticalOverrideText,
        Gen.Bool,
        Gen.Bool,
        Gen.Int[0, 6].Select(static value => (LogLevel)value),
        static (overrideText, counting, customTranslator, level) => new ProviderLogCase(overrideText, counting, customTranslator, level));

    /// <summary>Verifies the provider gives one logger per exact category name, named by that category, and rejects a missing category.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CreateLogger_AnyCategoryNames_GivesOneLoggerPerExactName() =>
        await Assert.That(static () => Gen.Select(Gen.String[0, 3], _categoryNames.List[0, 6])
            .Sample(static pair => LoggersAreCachedByName(pair.Item1, pair.Item2))).ThrowsNothing();

    /// <summary>Verifies loggers use the provider's translator, factory and critical override, and write to the repository of the provider.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CreateLogger_AnyProviderOptions_LoggersUseTheOptionsAndRepository() =>
        await Assert.That(static () => _providerLogCases.Sample(LoggerUsesProviderOptions)).ThrowsNothing();

    /// <summary>Verifies the scope provider is never missing, loggers made after <c>SetScopeProvider</c> push to the supplied one, and a missing one disables scopes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SetScopeProvider_AnyProviderChoice_LoggersPushToTheCurrentProvider() =>
        await Assert.That(static () => Gen.Select(Gen.Int[0, 3], _scopeStates.List[0, 3])
            .Sample(static pair => ScopeProviderIsUsed(pair.Item1, pair.Item2))).ThrowsNothing();

    /// <summary>Creates a provider over an existing repository without reading any configuration.</summary>
    /// <param name="repository">The repository to use.</param>
    /// <param name="configure">Changes the options before the provider is created.</param>
    /// <returns>The provider.</returns>
    private static Log4NetProvider CreateProvider(MemoryRepository repository, Action<Log4NetProviderOptions>? configure)
    {
        var options = new Log4NetProviderOptions { ExternalConfigurationSetup = true, LoggerRepository = repository.Name };
        configure?.Invoke(options);
        return new(options);
    }

    /// <summary>Checks the caching of loggers by name.</summary>
    /// <param name="defaultName">The name in the options.</param>
    /// <param name="names">The category names to ask for.</param>
    /// <returns>true when loggers are shared exactly for equal names and carry their name.</returns>
    private static bool LoggersAreCachedByName(string defaultName, List<string> names)
    {
        using var provider = CreateProvider(new(Level.All, Level.All), options => options.Name = defaultName);
        var loggers = new List<ILogger>(names.Count);
        foreach (var name in names)
        {
            loggers.Add(provider.CreateLogger(name));
        }

        for (var first = 0; first < names.Count; first++)
        {
            var named = loggers[first] is Log4NetLogger logger && logger.Name == names[first];
            if (!named || !SharedExactlyForEqualNames(names, loggers, first))
            {
                return false;
            }
        }

        return ReferenceEquals(provider.CreateLogger(), provider.CreateLogger(defaultName))
            && Record(() => provider.CreateLogger(null!)) is ArgumentNullException;
    }

    /// <summary>Checks one logger against every later one.</summary>
    /// <param name="names">The names asked for.</param>
    /// <param name="loggers">The loggers returned.</param>
    /// <param name="first">The index of the logger to check.</param>
    /// <returns>true when the logger is shared with exactly the later loggers of the same name.</returns>
    private static bool SharedExactlyForEqualNames(List<string> names, List<ILogger> loggers, int first)
    {
        for (var second = first + 1; second < names.Count; second++)
        {
            if (ReferenceEquals(loggers[first], loggers[second]) != string.Equals(names[first], names[second], StringComparison.Ordinal))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Checks that loggers honour the provider options.</summary>
    /// <param name="logCase">The logging call.</param>
    /// <returns>true when the events and factory calls match the model.</returns>
    private static bool LoggerUsesProviderOptions(ProviderLogCase logCase)
    {
        var repository = new MemoryRepository(Level.All, Level.All);
        var countingFactory = logCase.Counting ? new NullLoggingEventFactory() : null;
        using var provider = CreateProvider(repository, options =>
        {
            options.OverrideCriticalLevelWith = logCase.OverrideText;
            options.LoggingEventFactory = countingFactory;
            options.LogLevelTranslator = logCase.CustomTranslator ? new FixedLevelTranslator(Level.Warn) : null;
        });

        provider.CreateLogger(LogCategory).Log(logCase.Level, new(1), "message", null, static (state, ignored) => state);

        var translated = logCase.CustomTranslator ? Level.Warn : Log4NetLevelModel.Expected(logCase.Level, logCase.OverrideText);
        var events = repository.Events;
        if (countingFactory is not null)
        {
            return events.Length == 0 && countingFactory.Calls == (translated is null ? 0 : 1);
        }

        return translated is null
            ? events.Length == 0
            : events.Length == 1 && Equals(events[0].Level, translated) && events[0].LoggerName == LogCategory;
    }

    /// <summary>Checks the scope provider handling.</summary>
    /// <param name="choice">Selects the default, a custom, a missing or a replaced provider.</param>
    /// <param name="states">The scope states to begin.</param>
    /// <returns>true when scopes reach the provider that was current when the logger was created.</returns>
    private static bool ScopeProviderIsUsed(int choice, List<object> states)
    {
        var recording = new RecordingScopeProvider();
        using var provider = CreateProvider(new(Level.All, Level.All), null);
        if (choice != DefaultScopeProvider)
        {
            ((ISupportExternalScope)provider).SetScopeProvider(choice == CustomScopeProvider ? recording : null!);
        }

        var logger = provider.CreateLogger(LogCategory);
        var allUsable = true;
        foreach (var state in states)
        {
            allUsable &= logger.BeginScope(state) is not null;
        }

        return provider.ExternalScopeProvider is not null
            && allUsable
            && (choice == CustomScopeProvider ? ReferenceEquals(provider.ExternalScopeProvider, recording) && recording.Pushed.SequenceEqual(states) : recording.Pushed.Count == 0);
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
            return NullDisposable.Instance;
        }
    }

    /// <summary>Provides a disposable that does nothing.</summary>
    private sealed class NullDisposable : IDisposable
    {
        /// <summary>Gets the shared instance.</summary>
        internal static NullDisposable Instance { get; } = new();

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Dispose()
        {
        }
    }

    /// <summary>Describes a logging call through a provider.</summary>
    /// <param name="OverrideText">The critical override text.</param>
    /// <param name="Counting">Whether the provider uses a counting factory that creates nothing.</param>
    /// <param name="CustomTranslator">Whether the provider uses a translator that always gives the warning level.</param>
    /// <param name="Level">The level to log at.</param>
    private sealed record ProviderLogCase(string OverrideText, bool Counting, bool CustomTranslator, LogLevel Level);
}
