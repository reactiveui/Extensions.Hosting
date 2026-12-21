// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using CsCheck;
using log4net.Core;

namespace ReactiveUI.Hosting.Extensions.DataLogging.Tests;

/// <summary>Provides the plain lookup table the property checks compare the log level translation against.</summary>
internal static class Log4NetLevelModel
{
    /// <summary>Provides every log4net level, ordered from the lowest value to the highest.</summary>
    internal static readonly IReadOnlyList<Level> AllLevels =
    [
        Level.All,
        Level.Verbose,
        Level.Finest,
        Level.Trace,
        Level.Finer,
        Level.Fine,
        Level.Debug,
        Level.Info,
        Level.Notice,
        Level.Warn,
        Level.Error,
        Level.Severe,
        Level.Critical,
        Level.Alert,
        Level.Fatal,
        Level.Emergency,
        Level.Off,
    ];

    /// <summary>Provides a generator of any log4net level.</summary>
    internal static readonly Gen<Level> AnyLevel = Gen.Int[0, AllLevels.Count - 1].Select(static index => AllLevels[index]);

    /// <summary>Provides log levels the logging abstractions define plus values outside the defined range.</summary>
    internal static readonly Gen<LogLevel> AnyLogLevel = Gen.Frequency(
        (8, Gen.Int[0, 6].Select(static value => (LogLevel)value)),
        (2, Gen.OneOf(Gen.Int[7, 40], Gen.Int[-40, -1]).Select(static value => (LogLevel)value)));

    /// <summary>Provides override texts that match the critical level in several casings, near misses and unrelated text.</summary>
    internal static readonly Gen<string> CriticalOverrideText = Gen.Frequency(
        (3, Gen.Bool.Array[8].Select(static flags => MixCase("Critical", flags))),
        (2, Gen.OneOf("Critical", "CRITICAL", "critical", "Fatal", "FATAL", string.Empty, " Critical", "Critical ", "Critica", "Criticals", "Error")),
        (2, Gen.String[0, 12]));

    /// <summary>Provides the log4net level every non-critical log level maps to, or null when none applies.</summary>
    /// <param name="logLevel">The logging abstraction level.</param>
    /// <returns>The mapped level.</returns>
    internal static Level? NonCriticalLevel(LogLevel logLevel) => logLevel switch
    {
        LogLevel.Trace => Level.Trace,
        LogLevel.Debug => Level.Debug,
        LogLevel.Information => Level.Info,
        LogLevel.Warning => Level.Warn,
        LogLevel.Error => Level.Error,
        _ => null,
    };

    /// <summary>Determines whether the override text selects the critical level, ignoring letter case.</summary>
    /// <param name="overrideText">The configured override text.</param>
    /// <returns>true when the text spells "critical" in any casing.</returns>
    internal static bool SelectsCritical(string? overrideText) =>
        overrideText is not null && string.Equals(overrideText.ToUpperInvariant(), "CRITICAL", StringComparison.Ordinal);

    /// <summary>Computes the level the default translation must produce.</summary>
    /// <param name="logLevel">The logging abstraction level.</param>
    /// <param name="overrideText">The critical override text.</param>
    /// <returns>The expected level, or null when the level has no log4net equivalent.</returns>
    internal static Level? Expected(LogLevel logLevel, string? overrideText)
    {
        if (logLevel != LogLevel.Critical)
        {
            return NonCriticalLevel(logLevel);
        }

        return SelectsCritical(overrideText) ? Level.Critical : Level.Fatal;
    }

    /// <summary>Determines whether a level is enabled given the repository threshold and the logger's effective level.</summary>
    /// <param name="candidate">The level being checked.</param>
    /// <param name="threshold">The repository threshold.</param>
    /// <param name="effective">The effective logger level.</param>
    /// <returns>true when the candidate is at or above both.</returns>
    internal static bool IsEnabled(Level candidate, Level threshold, Level effective) =>
        candidate.Value >= threshold.Value && candidate.Value >= effective.Value;

    /// <summary>Changes the letter case of a word one letter at a time.</summary>
    /// <param name="word">The word to change.</param>
    /// <param name="upperFlags">Per letter, true for upper case and false for lower case.</param>
    /// <returns>The word with the requested casing.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static string MixCase(string word, bool[] upperFlags) =>
        string.Create(word.Length, (word, upperFlags), static (span, state) =>
        {
            for (var index = 0; index < span.Length; index++)
            {
                span[index] = state.upperFlags[index % state.upperFlags.Length]
                    ? char.ToUpperInvariant(state.word[index])
                    : char.ToLowerInvariant(state.word[index]);
            }
        });
}
