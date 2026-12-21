// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;

namespace ReactiveUI.Hosting.Extensions.DataLogging.Tests;

/// <summary>Property checks for <see cref="MessageCandidate{TState}"/>.</summary>
public sealed class MessageCandidateTests
{
    /// <summary>Provides the formatters a candidate may carry; delegates compare by method and target, so each entry is distinct.</summary>
    private static readonly Func<int, Exception?, string>[] _formatters =
    [
        static (state, _) => state.ToString(System.Globalization.CultureInfo.InvariantCulture),
        static (_, exception) => exception?.Message ?? string.Empty,
        static (_, _) => string.Empty,
    ];

    /// <summary>Provides the exceptions a candidate may carry; exceptions compare by reference, so each entry is distinct.</summary>
    private static readonly Exception?[] _exceptions =
    [
        null,
        new InvalidOperationException("first"),
        new InvalidOperationException("second"),
        new ArgumentException("third"),
    ];

    /// <summary>Generates event identifiers whose identity is the number alone.</summary>
    private static readonly Gen<EventId> _eventIds = Gen.Select(Gen.Int, Gen.String[0, 6].Null(), static (id, name) => new EventId(id, name));

    /// <summary>Generates a defined log level.</summary>
    private static readonly Gen<LogLevel> _logLevels = Gen.Enum<LogLevel>();

    /// <summary>Generates an exception from the shared pool.</summary>
    private static readonly Gen<Exception?> _exceptionChoices = Gen.OneOf(_exceptions);

    /// <summary>Generates a formatter from the shared pool.</summary>
    private static readonly Gen<Func<int, Exception?, string>> _formatterChoices = Gen.OneOf(_formatters);

    /// <summary>Generates candidates over an integer state.</summary>
    private static readonly Gen<MessageCandidate<int>> _candidates = Gen.Select(
        _logLevels,
        _eventIds,
        Gen.Int,
        _exceptionChoices,
        _formatterChoices,
        static (level, eventId, state, exception, formatter) => new MessageCandidate<int>(level, eventId, state, exception, formatter));

    /// <summary>Verifies every constructor argument is exposed unchanged and the formatter still formats the state.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Constructor_AnyArguments_ExposesThemUnchanged() =>
        await Assert.That(static () => _candidates.Sample(static candidate => ExposesArguments(in candidate))).ThrowsNothing();

    /// <summary>Verifies equality, hash code and the comparison operators agree, and that each of the five components takes part in equality.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Equality_AnyCandidates_ComparesEveryComponent() =>
        await Assert.That(static () => _candidates.Equality(static fields => fields
            .Compared(WithLevel, _logLevels)
            .Compared(WithEventId, _eventIds)
            .Compared(WithState, Gen.Int)
            .Compared(WithException, _exceptionChoices)
            .Compared(WithFormatter, _formatterChoices))).ThrowsNothing();

    /// <summary>Verifies the equality operators match <c>Equals</c> and a candidate always equals itself.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EqualityOperators_AnyPair_MatchEquals() =>
        await Assert.That(static () => Gen.Select(_candidates, _candidates)
            .Sample(static pair => OperatorsMatchEquals(in pair.Item1, in pair.Item2))).ThrowsNothing();

    /// <summary>Verifies the text form names the level, the event and the state.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ToString_AnyCandidate_ShowsLevelEventAndState() =>
        await Assert.That(static () => _candidates.Sample(static candidate => TextShowsMembers(in candidate))).ThrowsNothing();

    /// <summary>Verifies a default candidate holds default components and equals every other default candidate.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Default_Candidate_HoldsDefaultComponents()
    {
        var candidate = default(MessageCandidate<string>);

        await Assert.That(candidate.LogLevel).IsEqualTo(LogLevel.Trace);
        await Assert.That(candidate.EventId).IsEqualTo(default(EventId));
        await Assert.That(candidate.State).IsNull();
        await Assert.That(candidate.Exception).IsNull();
        await Assert.That(candidate.Formatter).IsNull();
        await Assert.That(candidate).IsEqualTo(default(MessageCandidate<string>));
    }

    /// <summary>Rebuilds a candidate with another level.</summary>
    /// <param name="candidate">The candidate to copy.</param>
    /// <param name="level">The level to use.</param>
    /// <returns>The rebuilt candidate.</returns>
    private static MessageCandidate<int> WithLevel(MessageCandidate<int> candidate, LogLevel level) =>
        new(level, candidate.EventId, candidate.State, candidate.Exception, candidate.Formatter);

    /// <summary>Rebuilds a candidate with another event identifier.</summary>
    /// <param name="candidate">The candidate to copy.</param>
    /// <param name="eventId">The event identifier to use.</param>
    /// <returns>The rebuilt candidate.</returns>
    private static MessageCandidate<int> WithEventId(MessageCandidate<int> candidate, EventId eventId) =>
        new(candidate.LogLevel, eventId, candidate.State, candidate.Exception, candidate.Formatter);

    /// <summary>Rebuilds a candidate with another state.</summary>
    /// <param name="candidate">The candidate to copy.</param>
    /// <param name="state">The state to use.</param>
    /// <returns>The rebuilt candidate.</returns>
    private static MessageCandidate<int> WithState(MessageCandidate<int> candidate, int state) =>
        new(candidate.LogLevel, candidate.EventId, state, candidate.Exception, candidate.Formatter);

    /// <summary>Rebuilds a candidate with another exception.</summary>
    /// <param name="candidate">The candidate to copy.</param>
    /// <param name="exception">The exception to use.</param>
    /// <returns>The rebuilt candidate.</returns>
    private static MessageCandidate<int> WithException(MessageCandidate<int> candidate, Exception? exception) =>
        new(candidate.LogLevel, candidate.EventId, candidate.State, exception, candidate.Formatter);

    /// <summary>Rebuilds a candidate with another formatter.</summary>
    /// <param name="candidate">The candidate to copy.</param>
    /// <param name="formatter">The formatter to use.</param>
    /// <returns>The rebuilt candidate.</returns>
    private static MessageCandidate<int> WithFormatter(MessageCandidate<int> candidate, Func<int, Exception?, string> formatter) =>
        new(candidate.LogLevel, candidate.EventId, candidate.State, candidate.Exception, formatter);

    /// <summary>Checks the constructor arguments are exposed through the properties.</summary>
    /// <param name="source">A candidate whose components are rebuilt.</param>
    /// <returns>true when a rebuilt candidate exposes the components it was built from.</returns>
    private static bool ExposesArguments(in MessageCandidate<int> source)
    {
        var rebuilt = new MessageCandidate<int>(source.LogLevel, source.EventId, source.State, source.Exception, source.Formatter);
        return rebuilt.LogLevel == source.LogLevel
            && rebuilt.EventId.Id == source.EventId.Id
            && rebuilt.EventId.Name == source.EventId.Name
            && rebuilt.State == source.State
            && ReferenceEquals(rebuilt.Exception, source.Exception)
            && rebuilt.Formatter == source.Formatter
            && rebuilt.Formatter(rebuilt.State, rebuilt.Exception) == source.Formatter(source.State, source.Exception);
    }

    /// <summary>Checks the operators and <c>Equals</c> agree.</summary>
    /// <param name="left">The first candidate.</param>
    /// <param name="right">The second candidate.</param>
    /// <returns>true when all comparisons agree.</returns>
    private static bool OperatorsMatchEquals(in MessageCandidate<int> left, in MessageCandidate<int> right)
    {
        var equal = left.Equals(right);
        var copy = left;
        return (left == right) == equal
            && (left != right) == !equal
            && left.Equals((object)right) == equal
            && left == copy
            && (left != copy) is false;
    }

    /// <summary>Checks the text form mentions the members.</summary>
    /// <param name="candidate">The candidate to print.</param>
    /// <returns>true when the text names the level, the event and the state.</returns>
    private static bool TextShowsMembers(in MessageCandidate<int> candidate)
    {
        var text = candidate.ToString();
        return text.Contains($"LogLevel = {candidate.LogLevel}", StringComparison.Ordinal)
            && text.Contains($"State = {candidate.State}", StringComparison.Ordinal)
            && text.Contains("EventId = ", StringComparison.Ordinal);
    }
}
