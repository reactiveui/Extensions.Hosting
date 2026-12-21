// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using ReactiveUI.Hosting.Extensions.AppServices;
using ReactiveUI.Hosting.Extensions.AppServices.Internal;

namespace ReactiveUI.Hosting.Extensions.Tests;

/// <summary>Property tests for the hosted service that holds the single-instance mutex.</summary>
public class MutexLifetimeServiceTests
{
    /// <summary>The index of the lifetime constructor argument.</summary>
    private const int LifetimeArgument = 2;

    /// <summary>The number of constructor arguments.</summary>
    private const int ArgumentCount = 4;

    /// <summary>The largest number of StopAsync calls in one run.</summary>
    private const int MaxStopCalls = 3;

    /// <summary>Generates whether to start, how often to stop, whether the host announces stopping and whether the mutex is global.</summary>
    private static readonly Gen<(bool Started, int StopCalls, bool AnnounceStopping, bool IsGlobal)> SequenceInputs =
        Gen.Select(Gen.Bool, Gen.Int[0, MaxStopCalls], Gen.Bool, Gen.Bool, static (started, stopCalls, announceStopping, isGlobal) => (started, stopCalls, announceStopping, isGlobal));

    /// <summary>Verifies that a null in any constructor argument is rejected and that all valid arguments are accepted.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task Constructor_AnyNullArgument_ThrowsArgumentNullException() =>
        await Assert.That(static () => Gen.Int[0, ArgumentCount].Sample(static nullIndex =>
        {
            using LifetimeStub lifetime = new();
            try
            {
                _ = new MutexLifetimeService(
                    nullIndex == 0 ? null! : NullLogger<MutexLifetimeService>.Instance,
                    nullIndex == 1 ? null! : new EnvironmentStub(),
                    nullIndex == LifetimeArgument ? null! : lifetime,
                    nullIndex == ArgumentCount - 1 ? null! : new MutexBuilder());
            }
            catch (ArgumentNullException)
            {
                return nullIndex < ArgumentCount;
            }

            return nullIndex == ArgumentCount;
        })).ThrowsNothing();

    /// <summary>Verifies that StopAsync never throws and, once the service has started, releases the mutex however often it is called or the host announces stopping.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task StopAsync_AnyStartAndStopSequence_ReleasesMutexWithoutThrowing() =>
        await Assert.That(static () => SequenceInputs.SampleAsync(static input => RunSequence(input.Started, input.StopCalls, input.AnnounceStopping, input.IsGlobal))).ThrowsNothing();

    /// <summary>Starts a service, stops it in the chosen ways and checks the mutex is free afterwards when it should be.</summary>
    /// <param name="started">Whether StartAsync is called.</param>
    /// <param name="stopCalls">The number of StopAsync calls.</param>
    /// <param name="announceStopping">Whether the host lifetime announces stopping.</param>
    /// <param name="isGlobal">Whether the mutex is global.</param>
    /// <returns>True when nothing throws and the mutex is free when a stop was requested.</returns>
    private static async Task<bool> RunSequence(bool started, int stopCalls, bool announceStopping, bool isGlobal)
    {
        var id = $"property-{Guid.NewGuid():N}";
        using LifetimeStub lifetime = new();
        MutexBuilder builder = new() { MutexId = id, IsGlobal = isGlobal };
        MutexLifetimeService service = new(NullLogger<MutexLifetimeService>.Instance, new EnvironmentStub(), lifetime, builder);
        if (started)
        {
            await service.StartAsync(CancellationToken.None);
        }

        if (announceStopping)
        {
            lifetime.AnnounceStopping();
        }

        for (var call = 0; call < stopCalls; call++)
        {
            await service.StopAsync(CancellationToken.None);
        }

        if (started && !announceStopping && stopCalls == 0)
        {
            await service.StopAsync(CancellationToken.None);
        }

        using var probe = ResourceMutex.Create(NullLogger.Instance, id, isGlobal);
        return probe.IsLocked && lifetime.StopApplicationCalls == 0;
    }

    /// <summary>A host environment with fixed values.</summary>
    private sealed class EnvironmentStub : IHostEnvironment
    {
        /// <inheritdoc />
        public string EnvironmentName { get; set; } = Environments.Production;

        /// <inheritdoc />
        public string ApplicationName { get; set; } = nameof(MutexLifetimeServiceTests);

        /// <inheritdoc />
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;

        /// <inheritdoc />
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    /// <summary>A host lifetime that counts stop requests and announces stopping on demand.</summary>
    private sealed class LifetimeStub : IHostApplicationLifetime, IDisposable
    {
        /// <summary>Stores the stopping token source.</summary>
        private readonly CancellationTokenSource _stopping = new();

        /// <inheritdoc />
        public CancellationToken ApplicationStarted => CancellationToken.None;

        /// <inheritdoc />
        public CancellationToken ApplicationStopping => _stopping.Token;

        /// <inheritdoc />
        public CancellationToken ApplicationStopped => CancellationToken.None;

        /// <summary>Gets the number of StopApplication calls.</summary>
        public int StopApplicationCalls { get; private set; }

        /// <summary>Announces that the application is stopping.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void AnnounceStopping() => _stopping.Cancel();

        /// <inheritdoc />
        public void StopApplication()
        {
            StopApplicationCalls++;
            _stopping.Cancel();
        }

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Dispose() => _stopping.Dispose();
    }
}
