// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ReactiveUI.Hosting.Extensions.AppServices;
using ReactiveUI.Hosting.Extensions.AppServices.Internal;

namespace ReactiveUI.Hosting.Extensions.Tests;

/// <summary>Property tests for <see cref="HostBuilderApplicationExtensions"/>.</summary>
public partial class HostBuilderApplicationExtensionsTests
{
    /// <summary>The call that passes only a mutex id.</summary>
    private const int IdOnlyCall = 0;

    /// <summary>The call that passes an action which sets every member.</summary>
    private const int FullActionCall = 1;

    /// <summary>The number of call kinds, the last being a null action.</summary>
    private const int CallKindCount = 3;

    /// <summary>The largest number of ConfigureSingleInstance calls on one builder.</summary>
    private const int MaxCalls = 3;

    /// <summary>The iteration count for checks that start hosts and wait out the mutex timeout.</summary>
    private const int HostIterations = 2;

    /// <summary>Generates one ConfigureSingleInstance call.</summary>
    private static readonly Gen<ConfigureCall> _calls = Gen.Select(
        Gen.Int[0, CallKindCount - 1],
        Gen.String.Null(),
        Gen.Bool,
        Gen.Bool,
        static (kind, id, isGlobal, hasHandler) => new ConfigureCall(kind, id, isGlobal, hasHandler));

    /// <summary>Verifies that repeated calls on an <see cref="IHostBuilder"/> share one mutex builder and one hosted service, and keep the last value written.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task ConfigureSingleInstance_HostBuilder_AnyCallSequence_SharesOneBuilderAndKeepsLastValues() =>
        await Assert.That(static () => _calls.Array[1, MaxCalls].Sample(static calls =>
        {
            HostBuilder hostBuilder = new();
            var expected = new ExpectedBuilder();
            foreach (var call in calls)
            {
                if (!ReferenceEquals(Apply(hostBuilder, call, expected), hostBuilder))
                {
                    return false;
                }
            }

            using var host = hostBuilder.Build();
            var mutexBuilder = host.Services.GetRequiredService<IMutexBuilder>();
            var lifetimeServices = 0;
            foreach (var hosted in host.Services.GetServices<IHostedService>())
            {
                lifetimeServices += hosted is MutexLifetimeService ? 1 : 0;
            }

            return lifetimeServices == 1 && expected.Matches(mutexBuilder);
        })).ThrowsNothing();

    /// <summary>Verifies that repeated calls on an <see cref="IHostApplicationBuilder"/> register one mutex builder and one hosted service, and keep the last value written.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task ConfigureSingleInstance_HostApplicationBuilder_AnyCallSequence_SharesOneBuilderAndKeepsLastValues() =>
        await Assert.That(static () => _calls.Array[1, MaxCalls].Sample(static calls =>
        {
            var hostBuilder = Host.CreateEmptyApplicationBuilder(new());
            var expected = new ExpectedBuilder();
            foreach (var call in calls)
            {
                if (!ReferenceEquals(Apply(hostBuilder, call, expected), hostBuilder))
                {
                    return false;
                }
            }

            var mutexBuilderRegistrations = 0;
            var hostedRegistrations = 0;
            foreach (var descriptor in hostBuilder.Services)
            {
                mutexBuilderRegistrations += descriptor.ServiceType == typeof(IMutexBuilder) ? 1 : 0;
                hostedRegistrations += descriptor.ServiceType == typeof(IHostedService) ? 1 : 0;
            }

            using var provider = hostBuilder.Services.BuildServiceProvider();
            return mutexBuilderRegistrations == 1
                && hostedRegistrations == 1
                && expected.Matches(provider.GetRequiredService<IMutexBuilder>());
        })).ThrowsNothing();

    /// <summary>Verifies that a second host with the same mutex id runs the not-first handler once and stops, and that the id can be used again after the first host stops.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task ConfigureSingleInstance_SecondHostWithSameId_RunsHandlerAndStops() =>
        await Assert.That(static () => Gen.Bool.SampleAsync(SecondHostStopsAndIdIsReusable, iter: HostIterations)).ThrowsNothing();

    /// <summary>Starts hosts that share a mutex id and checks which ones run and which are told to stop.</summary>
    /// <param name="isGlobal">Whether the mutex is global.</param>
    /// <returns>A task that completes with true when only the first and the reused-id hosts keep running.</returns>
    private static async Task<bool> SecondHostStopsAndIdIsReusable(bool isGlobal)
    {
        var id = $"property-{Guid.NewGuid():N}";
        var secondHandlerCalls = 0;
        var thirdHandlerCalls = 0;
        using var first = BuildHost(id, isGlobal, handler: null);
        await first.StartAsync();
        using var second = BuildHost(id, isGlobal, (environment, logger) => secondHandlerCalls += environment is not null && logger is not null ? 1 : 0);
        await second.StartAsync();
        var secondStopped = second.Services.GetRequiredService<IHostApplicationLifetime>().ApplicationStopping.IsCancellationRequested;
        await first.StopAsync();
        using var third = BuildHost(id, isGlobal, (_, _) => thirdHandlerCalls++);
        await third.StartAsync();
        var thirdStopped = third.Services.GetRequiredService<IHostApplicationLifetime>().ApplicationStopping.IsCancellationRequested;
        using var fourth = BuildHost(id, isGlobal, handler: null);
        await fourth.StartAsync();
        var fourthStopped = fourth.Services.GetRequiredService<IHostApplicationLifetime>().ApplicationStopping.IsCancellationRequested;
        await third.StopAsync();
        return secondHandlerCalls == 1 && secondStopped && thirdHandlerCalls == 0 && !thirdStopped && fourthStopped;
    }

    /// <summary>Builds a host that enforces a single instance.</summary>
    /// <param name="id">The mutex id.</param>
    /// <param name="isGlobal">Whether the mutex is global.</param>
    /// <param name="handler">The handler for a second instance, or null.</param>
    /// <returns>The built host.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static IHost BuildHost(string id, bool isGlobal, Action<IHostEnvironment, ILogger>? handler) =>
        new HostBuilder()
            .ConfigureSingleInstance(builder =>
            {
                builder.MutexId = id;
                builder.IsGlobal = isGlobal;
                builder.WhenNotFirstInstance = handler;
            })
            .Build();

    /// <summary>Applies one call to a host builder and records its effect in the model.</summary>
    /// <param name="hostBuilder">The host builder.</param>
    /// <param name="call">The call.</param>
    /// <param name="expected">The model that records the expected values.</param>
    /// <returns>The builder the call returned.</returns>
    private static IHostBuilder Apply(IHostBuilder hostBuilder, ConfigureCall call, ExpectedBuilder expected)
    {
        expected.Record(call);
        return call.Kind switch
        {
            IdOnlyCall => hostBuilder.ConfigureSingleInstance(call.Id!),
            FullActionCall => hostBuilder.ConfigureSingleInstance(call.Configure(expected)),
            _ => hostBuilder.ConfigureSingleInstance(configureAction: null!),
        };
    }

    /// <summary>Applies one call to an application builder and records its effect in the model.</summary>
    /// <param name="hostBuilder">The application builder.</param>
    /// <param name="call">The call.</param>
    /// <param name="expected">The model that records the expected values.</param>
    /// <returns>The builder the call returned.</returns>
    private static IHostApplicationBuilder Apply(IHostApplicationBuilder hostBuilder, ConfigureCall call, ExpectedBuilder expected)
    {
        expected.Record(call);
        return call.Kind switch
        {
            IdOnlyCall => hostBuilder.ConfigureSingleInstance(call.Id!),
            FullActionCall => hostBuilder.ConfigureSingleInstance(call.Configure(expected)),
            _ => hostBuilder.ConfigureSingleInstance(configureAction: null!),
        };
    }

    /// <summary>Describes one ConfigureSingleInstance call.</summary>
    /// <param name="Kind">The call kind: id only, full action, or null action.</param>
    /// <param name="Id">The mutex id the call writes.</param>
    /// <param name="IsGlobal">The global flag the call writes.</param>
    /// <param name="HasHandler">Whether the call writes a not-first-instance handler.</param>
    private readonly record struct ConfigureCall(int Kind, string? Id, bool IsGlobal, bool HasHandler)
    {
        /// <summary>Builds the action a full call passes, writing the handler the model also records.</summary>
        /// <param name="expected">The model that owns the handler instance.</param>
        /// <returns>The configure action.</returns>
        public Action<IMutexBuilder> Configure(ExpectedBuilder expected)
        {
            var self = this;
            return builder =>
            {
                builder.MutexId = self.Id;
                builder.IsGlobal = self.IsGlobal;
                builder.WhenNotFirstInstance = self.HasHandler ? expected.Handler : null;
            };
        }
    }

    /// <summary>Models the values a mutex builder should hold after a series of calls.</summary>
    private sealed record ExpectedBuilder
    {
        /// <summary>Gets the handler instance full calls write when they set one.</summary>
        public Action<IHostEnvironment, ILogger> Handler { get; } = static (_, _) => { };

        /// <summary>Gets the expected values: the id slot, the global slot and the handler slot.</summary>
        public object?[] Values { get; } = [null, false, null];

        /// <summary>Records the effect of a call.</summary>
        /// <param name="call">The call.</param>
        public void Record(ConfigureCall call)
        {
            if (call.Kind == IdOnlyCall)
            {
                Values[0] = call.Id;
            }
            else if (call.Kind == FullActionCall)
            {
                Values[0] = call.Id;
                Values[1] = call.IsGlobal;
                Values[2] = call.HasHandler ? Handler : null;
            }
        }

        /// <summary>Checks a mutex builder against the recorded values.</summary>
        /// <param name="builder">The builder to check.</param>
        /// <returns>True when every member holds the expected value.</returns>
        public bool Matches(IMutexBuilder builder) =>
            builder.MutexId == (string?)Values[0]
            && builder.IsGlobal == (bool)Values[1]!
            && ReferenceEquals(builder.WhenNotFirstInstance, Values[2]);
    }
}
