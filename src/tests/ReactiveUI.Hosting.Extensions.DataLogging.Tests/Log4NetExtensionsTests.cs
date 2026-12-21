// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using CsCheck;

namespace ReactiveUI.Hosting.Extensions.DataLogging.Tests;

/// <summary>Property checks for <see cref="Log4NetExtensions"/>.</summary>
public sealed class Log4NetExtensionsTests
{
    /// <summary>The number of generated cases for checks that start file watchers or use the shared default repository.</summary>
    private const int SharedRepositoryIterations = 12;

    /// <summary>Generates a call to one of the overloads.</summary>
    private static readonly Gen<ExtensionCase> _cases = Gen.Select(
        Gen.Enum<Overload>(),
        Gen.Enum<Input>(),
        Gen.Bool,
        Gen.Bool,
        static (overload, input, watch, nullReceiver) => new ExtensionCase(overload, input, watch, nullReceiver));

    /// <summary>Selects the overload under test.</summary>
    private enum Overload
    {
        /// <summary>The overload without arguments.</summary>
        Default = 0,

        /// <summary>The overload that takes a file name.</summary>
        File = 1,

        /// <summary>The overload that takes a file name and a watch flag.</summary>
        FileWatch = 2,

        /// <summary>The overload that takes options.</summary>
        Options = 3,
    }

    /// <summary>Selects what the arguments hold.</summary>
    private enum Input
    {
        /// <summary>Arguments that work.</summary>
        Valid = 0,

        /// <summary>A blank file name.</summary>
        Blank = 1,

        /// <summary>A file that does not exist, or missing options.</summary>
        Missing = 2,
    }

    /// <summary>Verifies every logger factory overload registers one log4net provider and returns the factory, and rejects a missing factory, a blank file and missing options.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AddLog4Net_LoggerFactoryOverloads_AddOneProviderAndReturnTheFactory() =>
        await Assert.That(static () => _cases.Sample(FactoryOverloadFollowsRules, iter: SharedRepositoryIterations, threads: 1)).ThrowsNothing();

    /// <summary>Verifies every logging builder overload registers one singleton log4net provider and returns the builder, and rejects a missing builder, a blank file and missing options.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AddLog4Net_LoggingBuilderOverloads_RegisterOneSingletonProviderAndReturnTheBuilder() =>
        await Assert.That(static () => _cases.Sample(BuilderOverloadFollowsRules, iter: SharedRepositoryIterations, threads: 1)).ThrowsNothing();

    /// <summary>Checks a call on a logger factory.</summary>
    /// <param name="call">The call to make.</param>
    /// <returns>true when the call behaves as documented.</returns>
    private static bool FactoryOverloadFollowsRules(ExtensionCase call)
    {
        var factory = new RecordingLoggerFactory();
        ILoggerFactory? receiver = call.NullReceiver ? null : factory;
        ILoggerFactory? result = null;
        var thrown = Record(() => result = CallOnFactory(receiver!, call));
        try
        {
            return OutcomeMatches(call, thrown, result is not null && ReferenceEquals(result, factory) && factory.Providers.Count == 1)
                && (thrown is not null ? factory.Providers.Count == 0 : factory.Providers[0] is Log4NetProvider);
        }
        finally
        {
            factory.Dispose();
        }
    }

    /// <summary>Checks a call on a logging builder.</summary>
    /// <param name="call">The call to make.</param>
    /// <returns>true when the call behaves as documented.</returns>
    private static bool BuilderOverloadFollowsRules(ExtensionCase call)
    {
        var services = new ServiceCollection();
        var builder = new TestLoggingBuilder(services);
        ILoggingBuilder? receiver = call.NullReceiver ? null : builder;
        ILoggingBuilder? result = null;
        var thrown = Record(() => result = CallOnBuilder(receiver!, call));
        var registered = RegisteredProvider(services);
        try
        {
            return OutcomeMatches(call, thrown, ReferenceEquals(result, builder) && registered is not null)
                && (thrown is not null ? registered is null : services.Count == 1);
        }
        finally
        {
            registered?.Dispose();
        }
    }

    /// <summary>Finds the registered log4net provider.</summary>
    /// <param name="services">The services to search.</param>
    /// <returns>The singleton instance, or null when none or a different registration exists.</returns>
    private static Log4NetProvider? RegisteredProvider(ServiceCollection services)
    {
        foreach (var descriptor in services)
        {
            if (descriptor.ServiceType == typeof(ILoggerProvider) && descriptor.Lifetime == ServiceLifetime.Singleton)
            {
                return descriptor.ImplementationInstance as Log4NetProvider;
            }
        }

        return null;
    }

    /// <summary>Checks the exception, or the success flag, against the case.</summary>
    /// <param name="call">The call that was made.</param>
    /// <param name="thrown">What the call threw.</param>
    /// <param name="succeeded">Whether the call returned the receiver after adding a provider.</param>
    /// <returns>true when the outcome is the documented one.</returns>
    private static bool OutcomeMatches(ExtensionCase call, Exception? thrown, bool succeeded)
    {
        var expected = call.ExpectedException();
        return expected is null ? thrown is null && succeeded : thrown is not null && thrown.GetType() == expected;
    }

    /// <summary>Calls the overload on a logger factory.</summary>
    /// <param name="factory">The factory.</param>
    /// <param name="call">The call to make.</param>
    /// <returns>The returned factory.</returns>
    private static ILoggerFactory CallOnFactory(ILoggerFactory factory, ExtensionCase call) => call.Overload switch
    {
        Overload.Default => factory.AddLog4Net(),
        Overload.File => factory.AddLog4Net(call.FileName()),
        Overload.FileWatch => factory.AddLog4Net(call.FileName(), call.Watch),
        _ => factory.AddLog4Net(call.ToOptions()!),
    };

    /// <summary>Calls the overload on a logging builder.</summary>
    /// <param name="builder">The builder.</param>
    /// <param name="call">The call to make.</param>
    /// <returns>The returned builder.</returns>
    private static ILoggingBuilder CallOnBuilder(ILoggingBuilder builder, ExtensionCase call) => call.Overload switch
    {
        Overload.Default => builder.AddLog4Net(),
        Overload.File => builder.AddLog4Net(call.FileName()),
        Overload.FileWatch => builder.AddLog4Net(call.FileName(), call.Watch),
        _ => builder.AddLog4Net(call.ToOptions()!),
    };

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

    /// <summary>Provides a logger factory that records the providers added to it.</summary>
    private sealed class RecordingLoggerFactory : ILoggerFactory
    {
        /// <summary>Gets the providers added so far.</summary>
        internal List<ILoggerProvider> Providers { get; } = [];

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void AddProvider(ILoggerProvider provider) => Providers.Add(provider);

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ILogger CreateLogger(string categoryName) => throw new NotSupportedException();

        /// <inheritdoc/>
        public void Dispose()
        {
            foreach (var provider in Providers)
            {
                provider.Dispose();
            }
        }
    }

    /// <summary>Provides a logging builder over a service collection.</summary>
    /// <param name="services">The service collection.</param>
    private sealed class TestLoggingBuilder(IServiceCollection services) : ILoggingBuilder
    {
        /// <inheritdoc/>
        public IServiceCollection Services => services;
    }

    /// <summary>Describes a call to an overload.</summary>
    /// <param name="Overload">The overload to call.</param>
    /// <param name="Input">What the arguments hold.</param>
    /// <param name="Watch">The watch flag for the overload that takes one.</param>
    /// <param name="NullReceiver">Whether the receiver is missing.</param>
    private sealed record ExtensionCase(Overload Overload, Input Input, bool Watch, bool NullReceiver)
    {
        /// <summary>The configuration file that is copied beside the test assembly.</summary>
        private const string ConfigFileName = "log4net.config";

        /// <summary>Gets the file name the input selects.</summary>
        /// <returns>A valid, blank or missing file name.</returns>
        internal string FileName() => Input switch
        {
            Input.Valid => ConfigFileName,
            Input.Blank => " ",
            _ => $"missing-{Guid.NewGuid():N}.config",
        };

        /// <summary>Builds the options the input selects.</summary>
        /// <returns>Options that need no file, options with a blank file, or no options.</returns>
        internal Log4NetProviderOptions? ToOptions() => Input switch
        {
            Input.Valid => new() { ExternalConfigurationSetup = true, LoggerRepository = $"extensions-{Guid.NewGuid():N}" },
            Input.Blank => new(" ") { LoggerRepository = $"extensions-{Guid.NewGuid():N}" },
            _ => null,
        };

        /// <summary>Gets the exception type the call must throw.</summary>
        /// <returns>The type, or null when the call succeeds.</returns>
        internal Type? ExpectedException() => NullReceiver ? typeof(ArgumentNullException) : Overload switch
        {
            Overload.Default => null,
            Overload.Options => OptionsException(),
            _ => FileException(),
        };

        /// <summary>Gets the exception type of the options overload.</summary>
        /// <returns>The type, or null when the call succeeds.</returns>
        private Type? OptionsException() => Input switch
        {
            Input.Valid => null,
            Input.Blank => typeof(ArgumentException),
            _ => typeof(ArgumentNullException),
        };

        /// <summary>Gets the exception type of the file name overloads.</summary>
        /// <returns>The type, or null when the call succeeds.</returns>
        private Type? FileException() => Input switch
        {
            Input.Valid => null,
            Input.Blank => typeof(ArgumentException),
            _ => Overload == Overload.FileWatch && Watch ? null : typeof(FileNotFoundException),
        };
    }
}
