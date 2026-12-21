// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using CsCheck;
using log4net;
using log4net.Core;

namespace ReactiveUI.Hosting.Extensions.DataLogging.Tests;

/// <summary>Property checks for <see cref="LogExtensions"/>.</summary>
public sealed class LogExtensionsTests
{
    /// <summary>The name of the logger the checks write to.</summary>
    private const string LoggerName = "extensions";

    /// <summary>Generates a call: levels of the repository, the message and whether an exception is passed.</summary>
    private static readonly Gen<CallCase> _calls = Gen.Select(
        Log4NetLevelModel.AnyLevel,
        Log4NetLevelModel.AnyLevel,
        Gen.OneOf(
            Gen.String[0, 4].Select(static text => (object?)text),
            Gen.Int.Select(static number => (object?)number),
            Gen.Bool.Select(static _ => (object?)null)),
        Gen.Bool,
        static (root, threshold, message, withException) => new CallCase(root, threshold, message, withException));

    /// <summary>Verifies <c>Critical</c> stores the message and exception at the critical level exactly when that level passes the repository threshold and the logger level.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Critical_AnyLevelsAndMessage_StoresCriticalEventWhenEnabled() =>
        await Assert.That(static () => _calls.Sample(static call => LogsAtLevel(call, Level.Critical, CallCritical))).ThrowsNothing();

    /// <summary>Verifies <c>Trace</c> stores the message and exception at the trace level exactly when that level passes the repository threshold and the logger level.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Trace_AnyLevelsAndMessage_StoresTraceEventWhenEnabled() =>
        await Assert.That(static () => _calls.Sample(static call => LogsAtLevel(call, Level.Trace, CallTrace))).ThrowsNothing();

    /// <summary>Verifies both extensions ignore a missing logger instead of throwing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Extensions_MissingLogger_DoNothing() =>
        await Assert.That(static () => Gen.Select(Gen.String[0, 4], Gen.Bool).Sample(static pair => MissingLoggerIsIgnored(pair.Item1, pair.Item2))).ThrowsNothing();

    /// <summary>Calls the critical extension.</summary>
    /// <param name="log">The logger.</param>
    /// <param name="message">The message.</param>
    /// <param name="exception">The exception.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void CallCritical(ILog log, object? message, Exception? exception) => log.Critical(message!, exception!);

    /// <summary>Calls the trace extension.</summary>
    /// <param name="log">The logger.</param>
    /// <param name="message">The message.</param>
    /// <param name="exception">The exception.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void CallTrace(ILog log, object? message, Exception? exception) => log.Trace(message!, exception!);

    /// <summary>Checks one call.</summary>
    /// <param name="call">The call to make.</param>
    /// <param name="level">The level the extension writes at.</param>
    /// <param name="invoke">Calls the extension.</param>
    /// <returns>true when the stored events match the model.</returns>
    private static bool LogsAtLevel(CallCase call, Level level, Action<ILog, object?, Exception?> invoke)
    {
        var repository = new MemoryRepository(call.Root, call.Threshold);
        var exception = call.WithException ? new InvalidOperationException("failure") : null;

        invoke(LogManager.GetLogger(repository.Name, LoggerName), call.Message, exception);

        var events = repository.Events;
        return Log4NetLevelModel.IsEnabled(level, call.Threshold, call.Root)
            ? events.Length == 1
                && Equals(events[0].Level, level)
                && events[0].LoggerName == LoggerName
                && Equals(events[0].MessageObject, call.Message)
                && ReferenceEquals(events[0].ExceptionObject, exception)
            : events.Length == 0;
    }

    /// <summary>Checks that a missing logger is ignored.</summary>
    /// <param name="message">The message.</param>
    /// <param name="withException">Whether an exception is passed.</param>
    /// <returns>true when neither extension throws.</returns>
    private static bool MissingLoggerIsIgnored(string message, bool withException)
    {
        ILog? log = null;
        var exception = withException ? new InvalidOperationException("failure") : null;

        log!.Critical(message, exception!);
        log!.Trace(message, exception!);
        return true;
    }

    /// <summary>Describes a call to an extension.</summary>
    /// <param name="Root">The level of the root logger.</param>
    /// <param name="Threshold">The repository threshold.</param>
    /// <param name="Message">The message object.</param>
    /// <param name="WithException">Whether an exception is passed.</param>
    private sealed record CallCase(Level Root, Level Threshold, object? Message, bool WithException);
}
