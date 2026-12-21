// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;

namespace ReactiveUI.Hosting.Extensions.DataLogging.Tests;

/// <summary>Property checks for <see cref="Log4NetLogLevelTranslator"/> and <see cref="ILog4NetLogLevelTranslator"/>.</summary>
public sealed class Log4NetLogLevelTranslatorTests
{
    /// <summary>The fraction of override texts that are left missing.</summary>
    private const double MissingOverrideFraction = 0.1;

    /// <summary>Verifies every level, defined or not, translates to the table entry and the critical override picks between critical and fatal.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TranslateLogLevel_AnyLevelAndOverride_FollowsTranslationTable() =>
        await Assert.That(static () => Gen.Select(Log4NetLevelModel.AnyLogLevel, Log4NetLevelModel.CriticalOverrideText.Null(MissingOverrideFraction))
            .Sample(static pair => TranslatesAsTable(pair.Item1, pair.Item2))).ThrowsNothing();

    /// <summary>Verifies the translator reached through its interface gives the same answer as the concrete type.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TranslateLogLevel_ThroughInterface_MatchesConcreteTranslator() =>
        await Assert.That(static () => Gen.Select(Log4NetLevelModel.AnyLogLevel, Log4NetLevelModel.CriticalOverrideText)
            .Sample(static pair => InterfaceMatchesConcrete(pair.Item1, pair.Item2))).ThrowsNothing();

    /// <summary>Verifies options are only needed for the critical level: other levels ignore a missing options object and critical rejects it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TranslateLogLevel_NullOptions_OnlyCriticalThrowsArgumentNullException() =>
        await Assert.That(static () => Log4NetLevelModel.AnyLogLevel.Sample(NullOptionsFollowsRule)).ThrowsNothing();

    /// <summary>Verifies translators share no state: results do not depend on earlier calls or on the instance used.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TranslateLogLevel_AnyCallSequence_IsIndependentOfEarlierCalls() =>
        await Assert.That(static () => Gen.Select(Log4NetLevelModel.AnyLogLevel, Log4NetLevelModel.CriticalOverrideText).List
            .Sample(CallsAreIndependent)).ThrowsNothing();

    /// <summary>Checks one translation against the table.</summary>
    /// <param name="logLevel">The level to translate.</param>
    /// <param name="overrideText">The critical override text.</param>
    /// <returns>true when the result equals the table entry.</returns>
    private static bool TranslatesAsTable(LogLevel logLevel, string? overrideText)
    {
        var options = new Log4NetProviderOptions { OverrideCriticalLevelWith = overrideText! };
        var actual = new Log4NetLogLevelTranslator().TranslateLogLevel(logLevel, options);
        return Equals(actual, Log4NetLevelModel.Expected(logLevel, overrideText));
    }

    /// <summary>Checks the interface and the concrete type agree.</summary>
    /// <param name="logLevel">The level to translate.</param>
    /// <param name="overrideText">The critical override text.</param>
    /// <returns>true when both give the same level.</returns>
    private static bool InterfaceMatchesConcrete(LogLevel logLevel, string overrideText)
    {
        var options = new Log4NetProviderOptions { OverrideCriticalLevelWith = overrideText };
        var concrete = new Log4NetLogLevelTranslator();
        options.LogLevelTranslator = concrete;
        return Equals(options.LogLevelTranslator.TranslateLogLevel(logLevel, options), concrete.TranslateLogLevel(logLevel, options));
    }

    /// <summary>Checks a missing options object against the rule.</summary>
    /// <param name="logLevel">The level to translate.</param>
    /// <returns>true when only critical throws.</returns>
    private static bool NullOptionsFollowsRule(LogLevel logLevel)
    {
        var translator = new Log4NetLogLevelTranslator();
        try
        {
            var actual = translator.TranslateLogLevel(logLevel, null!);
            return logLevel != LogLevel.Critical && Equals(actual, Log4NetLevelModel.NonCriticalLevel(logLevel));
        }
        catch (ArgumentNullException)
        {
            return logLevel == LogLevel.Critical;
        }
    }

    /// <summary>Checks a list of calls against the table, reusing and renewing translators.</summary>
    /// <param name="calls">The levels and override texts to translate in order.</param>
    /// <returns>true when every call matches the table.</returns>
    private static bool CallsAreIndependent(List<(LogLevel Level, string Text)> calls)
    {
        var shared = new Log4NetLogLevelTranslator();
        var useShared = true;
        foreach (var (logLevel, text) in calls)
        {
            var options = new Log4NetProviderOptions { OverrideCriticalLevelWith = text };
            var translator = useShared ? shared : new Log4NetLogLevelTranslator();
            useShared = !useShared;
            var expected = Log4NetLevelModel.Expected(logLevel, text);
            if (!Equals(translator.TranslateLogLevel(logLevel, options), expected))
            {
                return false;
            }
        }

        return true;
    }
}
