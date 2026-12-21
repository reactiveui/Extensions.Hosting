// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using CsCheck;
using log4net;
using log4net.Appender;
using log4net.Core;
using log4net.Repository.Hierarchy;

namespace ReactiveUI.Hosting.Extensions.DataLogging.Tests;

/// <summary>Property checks for the disposal and default-repository constructors of <see cref="Log4NetProvider"/>.</summary>
public sealed partial class Log4NetProviderTests
{
    /// <summary>The identifier of the first event of the disposal check.</summary>
    private const int FirstEvent = 1;

    /// <summary>The identifier of the second event of the disposal check.</summary>
    private const int SecondEvent = 2;

    /// <summary>Generates how often the provider is disposed and whether the unmanaged-only release runs first.</summary>
    private static readonly Gen<(int Calls, bool UnmanagedFirst)> _disposals = Gen.Select(Gen.Int[1, 3], Gen.Bool);

    /// <summary>Selects a constructor that uses the default repository.</summary>
    private enum DefaultOverload
    {
        /// <summary>The constructor without arguments.</summary>
        Parameterless = 0,

        /// <summary>The constructor that takes the default file name.</summary>
        FileName = 1,

        /// <summary>The options constructor that names a configuration assembly.</summary>
        ConfigurationAssembly = 2,

        /// <summary>The constructor that takes a blank file name.</summary>
        BlankFileName = 3,
    }

    /// <summary>Verifies disposal shuts the repository once however often it is called, clears the cached loggers, and is not undone by an earlier unmanaged-only release.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Dispose_AnyCallSequence_ShutsRepositoryDownOnceAndClearsLoggers() =>
        await Assert.That(static () => _disposals.Sample(static pair => DisposeShutsDown(pair.Calls, pair.UnmanagedFirst))).ThrowsNothing();

    /// <summary>Verifies the constructors that use the default repository read the default file, the blank file name is rejected, and a custom configuration assembly is accepted.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Constructor_DefaultRepositoryOverloads_ConfigureFromDefaultFile() =>
        await Assert.That(static () => Gen.Enum<DefaultOverload>().Sample(DefaultRepositoryOverloadWorks, iter: 4, threads: 1)).ThrowsNothing();

    /// <summary>Checks the disposal behaviour.</summary>
    /// <param name="disposeCalls">How many times <c>Dispose</c> is called.</param>
    /// <param name="releaseUnmanagedFirst">Whether the unmanaged-only release runs first.</param>
    /// <returns>true when the repository is shut down exactly as disposal requires.</returns>
    private static bool DisposeShutsDown(int disposeCalls, bool releaseUnmanagedFirst)
    {
        var repository = new MemoryRepository(Level.All, Level.All);
        var provider = new TrackedProvider(repository);
        var before = provider.CreateLogger(LogCategory);
        before.Log(LogLevel.Information, new(FirstEvent), "first", null, static (state, ignored) => state);

        if (releaseUnmanagedFirst)
        {
            provider.Release(false);
        }

        for (var call = 0; call < disposeCalls; call++)
        {
            provider.Dispose();
        }

        before.Log(LogLevel.Information, new(SecondEvent), "second", null, static (state, ignored) => state);
        return repository.Events.Length == 1
            && !ReferenceEquals(provider.CreateLogger(LogCategory), before)
            && provider.Releases.Count == disposeCalls + (releaseUnmanagedFirst ? 1 : 0);
    }

    /// <summary>Checks the constructors that use the default repository.</summary>
    /// <param name="overload">Selects the constructor.</param>
    /// <returns>true when the constructor behaves as documented.</returns>
    private static bool DefaultRepositoryOverloadWorks(DefaultOverload overload)
    {
        if (overload == DefaultOverload.BlankFileName)
        {
            return Record(static () => new Log4NetProvider(" ").Dispose()) is ArgumentException;
        }

        using var provider = CreateDefaultRepositoryProvider(overload);
        var appender = DefaultAppender();
        provider.CreateLogger(LogCategory).Log(LogLevel.Error, new(1), "message", null, static (state, ignored) => state);
        return overload == DefaultOverload.ConfigurationAssembly || appender?.GetEvents().Length == 1;
    }

    /// <summary>Creates a provider with a constructor that uses the default repository.</summary>
    /// <param name="overload">Selects the constructor.</param>
    /// <returns>The provider.</returns>
    private static Log4NetProvider CreateDefaultRepositoryProvider(DefaultOverload overload) => overload switch
    {
        DefaultOverload.Parameterless => new(),
        DefaultOverload.FileName => new(ConfigFileName),
        _ => new(new Log4NetProviderOptions { ExternalConfigurationSetup = true, ConfigurationAssembly = typeof(Log4NetProviderTests).Assembly }),
    };

    /// <summary>Finds the memory appender the default configuration file creates.</summary>
    /// <returns>The appender, or null when the default repository has none.</returns>
    private static MemoryAppender? DefaultAppender() =>
        ((Hierarchy)LogManager.GetRepository(typeof(Log4NetProvider).Assembly)).Root.GetAppender(nameof(MemoryAppender)) as MemoryAppender;

    /// <summary>Provides a provider that records every release request.</summary>
    private sealed class TrackedProvider : Log4NetProvider
    {
        /// <summary>Initializes a new instance of the <see cref="TrackedProvider"/> class.</summary>
        /// <param name="repository">The repository the provider uses.</param>
        internal TrackedProvider(MemoryRepository repository)
            : base(new Log4NetProviderOptions { ExternalConfigurationSetup = true, LoggerRepository = repository.Name })
        {
        }

        /// <summary>Gets the values of the <c>disposing</c> argument of every release request.</summary>
        internal List<bool> Releases { get; } = [];

        /// <summary>Requests an unmanaged-only release the way a finalizer does.</summary>
        /// <param name="disposing">The argument to pass.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void Release(bool disposing) => Dispose(disposing);

        /// <inheritdoc/>
        protected override void Dispose(bool disposing)
        {
            Releases.Add(disposing);
            base.Dispose(disposing);
        }
    }
}
