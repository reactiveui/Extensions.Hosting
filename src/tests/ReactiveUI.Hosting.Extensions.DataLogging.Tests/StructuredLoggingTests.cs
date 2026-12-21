// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using log4net;
using log4net.Appender;
using log4net.Config;

namespace ReactiveUI.Hosting.Extensions.DataLogging.Tests;

/// <summary>Verifies that structured message fields reach Log4Net appenders.</summary>
public class StructuredLoggingTests
{
    /// <summary>The state field that carries an object value.</summary>
    private const string ValueKey = "value";

    /// <summary>The message the test formatters return.</summary>
    private const string FormattedMessage = "formatted";

    /// <summary>Verifies both structured array scope types preserve value conversion and merge order.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task ArrayScopes_MergeValuesInScopeOrder()
    {
        const string routeKey = "route";
        const decimal outerRoute = 1.5M;
        KeyValuePair<string, object?>[] outerProperties = [new(routeKey, outerRoute), new("missing", null)];
        KeyValuePair<string, string>[] innerProperties = [new(routeKey, "west")];
        var scopes = new LoggerExternalScopeProvider();
        using var outerScope = scopes.Push(outerProperties);
        using var innerScope = scopes.Push(innerProperties);
        var candidate = new MessageCandidate<string>(LogLevel.Information, default, "message", null, static (state, _) => state);
        var options = new Log4NetProviderOptions { LogLevelTranslator = new Log4NetLogLevelTranslator() };
        var factory = new Log4NetLoggingEventFactory();
        var logger = LogManager.GetLogger(nameof(StructuredLoggingTests)).Logger;

        var loggingEvent = factory.CreateLoggingEvent(in candidate, logger, options, scopes);

        await Assert.That(loggingEvent).IsNotNull();
        await Assert.That(loggingEvent!.Properties[routeKey]).IsEqualTo("1.5 west");
        await Assert.That(loggingEvent.Properties["missing"]).IsEqualTo(string.Empty);
    }

    /// <summary>Verifies scope pairs that arrive as a sequence without an indexer are still merged.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task SequenceScopes_MergeStringAndObjectPairs()
    {
        const int count = 3;
        var scopes = new LoggerExternalScopeProvider();
        using var objectScope = scopes.Push(new Queue<KeyValuePair<string, object>>([new("count", count)]));
        using var stringScope = scopes.Push(new Queue<KeyValuePair<string, string>>([new("region", "west")]));
        var candidate = new MessageCandidate<string>(LogLevel.Information, default, "message", null, static (state, _) => state);
        var options = new Log4NetProviderOptions { LogLevelTranslator = new Log4NetLogLevelTranslator() };
        var logger = LogManager.GetLogger(nameof(StructuredLoggingTests)).Logger;

        var loggingEvent = new Log4NetLoggingEventFactory().CreateLoggingEvent(in candidate, logger, options, scopes);

        await Assert.That(loggingEvent).IsNotNull();
        await Assert.That(loggingEvent!.Properties["count"]).IsEqualTo("3");
        await Assert.That(loggingEvent.Properties["region"]).IsEqualTo("west");
    }

    /// <summary>Verifies message state that is a sequence without an indexer still copies every field.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task SequenceState_CopiesEveryField()
    {
        var value = new object();
        var state = new Queue<KeyValuePair<string, object?>>([new(ValueKey, value), new("empty", null)]);
        var candidate = new MessageCandidate<Queue<KeyValuePair<string, object?>>>(
            LogLevel.Information,
            default,
            state,
            null,
            static (_, _) => FormattedMessage);
        var options = new Log4NetProviderOptions { LogLevelTranslator = new Log4NetLogLevelTranslator() };
        var logger = LogManager.GetLogger(nameof(StructuredLoggingTests)).Logger;

        var loggingEvent = new Log4NetLoggingEventFactory().CreateLoggingEvent(in candidate, logger, options, new LoggerExternalScopeProvider());

        await Assert.That(loggingEvent).IsNotNull();
        await Assert.That(loggingEvent!.Properties[ValueKey]).IsSameReferenceAs(value);
        await Assert.That(loggingEvent.Properties.Contains("empty")).IsTrue();
    }

    /// <summary>Verifies message templates preserve typed fields and their original format.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task MessageTemplate_PreservesTypedFieldsAndOriginalFormat()
    {
        var repositoryName = $"structured-{Guid.NewGuid():N}";
        var repository = LogManager.CreateRepository(repositoryName);
        var appender = new MemoryAppender();
        _ = BasicConfigurator.Configure(repository, appender);

        try
        {
            var scopes = new LoggerExternalScopeProvider();
            var logger = new Log4NetLogger(
                new Log4NetProviderOptions
                {
                    Name = nameof(StructuredLoggingTests),
                    LoggerRepository = repositoryName,
                    LogLevelTranslator = new Log4NetLogLevelTranslator(),
                    LoggingEventFactory = new Log4NetLoggingEventFactory(),
                },
                scopes);
            using var scope = scopes.Push(new Dictionary<string, object?> { ["OrderId"] = "ambient", ["Tenant"] = "north" });
            const int orderId = 42;
            const decimal amount = 12.5M;
            const string template = "Order {OrderId} costs {Amount}";
            var logOrder = LoggerMessage.Define<int, decimal>(LogLevel.Information, default, template);
            logOrder(logger, orderId, amount, null);

            var events = appender.GetEvents();
            await Assert.That(events.Length).IsEqualTo(1);
            var loggingEvent = events[0];
            await Assert.That(loggingEvent.Properties["OrderId"]).IsEqualTo(orderId);
            await Assert.That(loggingEvent.Properties["Amount"]).IsEqualTo(amount);
            await Assert.That(loggingEvent.Properties["Tenant"]).IsEqualTo("north");
            await Assert.That(loggingEvent.Properties["{OriginalFormat}"]).IsEqualTo(template);
            await Assert.That(loggingEvent.RenderedMessage).IsEqualTo("Order 42 costs 12.5");
        }
        finally
        {
            repository.Shutdown();
        }
    }

    /// <summary>Verifies custom structured state retains nulls and objects while protecting the event identifier.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task CustomState_PreservesValuesAndProtectsEventId()
    {
        var value = new object();
        const string emptyKey = "empty";
        const string duplicateKey = "duplicate";
        const int eventIdentifier = 7;
        var state = new List<KeyValuePair<string, object?>> { new(ValueKey, value), new(emptyKey, null), new("eventId", "state override"), new(duplicateKey, "first"), new(duplicateKey, "last") };
        var eventId = new EventId(eventIdentifier, "created");
        var candidate = new MessageCandidate<List<KeyValuePair<string, object?>>>(
            LogLevel.Information,
            eventId,
            state,
            null,
            static (_, _) => FormattedMessage);
        var factory = new Log4NetLoggingEventFactory();
        var options = new Log4NetProviderOptions { LogLevelTranslator = new Log4NetLogLevelTranslator() };
        var loggingEvent = factory.CreateLoggingEvent(
            in candidate,
            LogManager.GetLogger(nameof(StructuredLoggingTests)).Logger,
            options,
            new LoggerExternalScopeProvider());

        await Assert.That(loggingEvent).IsNotNull();
        await Assert.That(loggingEvent!.Properties[ValueKey]).IsSameReferenceAs(value);
        await Assert.That(loggingEvent.Properties.Contains(emptyKey)).IsTrue();
        await Assert.That(loggingEvent.Properties[emptyKey]).IsNull();
        await Assert.That(loggingEvent.Properties["eventId"]).IsEqualTo(eventId);
        await Assert.That(loggingEvent.Properties[duplicateKey]).IsEqualTo("last");
        await Assert.That(loggingEvent.RenderedMessage).IsEqualTo(FormattedMessage);
    }
}
