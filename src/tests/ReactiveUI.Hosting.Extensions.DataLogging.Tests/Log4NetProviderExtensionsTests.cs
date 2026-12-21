// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using CsCheck;
using log4net.Core;
using ILogger = Microsoft.Extensions.Logging.ILogger;

namespace ReactiveUI.Hosting.Extensions.DataLogging.Tests;

/// <summary>Property checks for <see cref="Log4NetProviderExtensions"/>.</summary>
public sealed class Log4NetProviderExtensionsTests
{
    /// <summary>Provides a generic parameter, whose full name is missing.</summary>
    private static readonly Type _genericParameter = typeof(List<>).GetGenericArguments()[0];

    /// <summary>Provides types of every kind the name of a logger can come from, including types without a full name.</summary>
    private static readonly Type?[] _types =
    [
        typeof(int),
        typeof(string),
        typeof(List<int>),
        typeof(Dictionary<string, List<int>>),
        typeof(int[]),
        typeof(Log4NetProviderExtensionsTests),
        typeof(Log4NetProviderOptions),
        typeof(List<>),
        typeof(Dictionary<,>),
        _genericParameter,
        typeof(Dictionary<,>).MakeGenericType(typeof(int), _genericParameter),
        typeof(int).MakeByRefType(),
        typeof(int).MakePointerType(),
        null,
    ];

    /// <summary>Selects the provider the extension is called on.</summary>
    private enum ProviderKind
    {
        /// <summary>No provider.</summary>
        Missing = 0,

        /// <summary>A provider that is not a log4net provider.</summary>
        Foreign = 1,

        /// <summary>A log4net provider.</summary>
        Log4Net = 2,
    }

    /// <summary>Verifies the extension rejects a missing provider or type, rejects other providers, and otherwise names the logger after the type.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CreateLogger_AnyProviderAndType_NamesLoggerAfterTheType() =>
        await Assert.That(static () => Gen.Select(Gen.Enum<ProviderKind>(), Gen.Int[0, _types.Length - 1])
            .Sample(static pair => ExtensionFollowsRules(pair.Item1, _types[pair.Item2]))).ThrowsNothing();

    /// <summary>Checks the extension against the rules.</summary>
    /// <param name="kind">The kind of provider.</param>
    /// <param name="type">The type to name the logger after.</param>
    /// <returns>true when the extension behaves as documented.</returns>
    private static bool ExtensionFollowsRules(ProviderKind kind, Type? type)
    {
        var repository = new MemoryRepository(Level.All, Level.All);
        using var log4NetProvider = new Log4NetProvider(new Log4NetProviderOptions { ExternalConfigurationSetup = true, LoggerRepository = repository.Name });
        ILoggerProvider? provider = kind switch
        {
            ProviderKind.Missing => null,
            ProviderKind.Foreign => new ForeignProvider(),
            _ => log4NetProvider,
        };

        ILogger? logger = null;
        var thrown = Record(() => logger = provider!.CreateLogger(type!));

        if (kind == ProviderKind.Missing || type is null)
        {
            return thrown is ArgumentNullException;
        }

        return kind == ProviderKind.Foreign
            ? thrown is ArgumentOutOfRangeException
            : thrown is null && logger is Log4NetLogger named && named.Name == (type.FullName ?? type.Name);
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

    /// <summary>Provides a provider that is not a log4net provider.</summary>
    private sealed class ForeignProvider : ILoggerProvider
    {
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ILogger CreateLogger(string categoryName) => throw new NotSupportedException();

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Dispose()
        {
        }
    }
}
