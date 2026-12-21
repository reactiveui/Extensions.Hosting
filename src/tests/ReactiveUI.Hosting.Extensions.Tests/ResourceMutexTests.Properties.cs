// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using ReactiveUI.Hosting.Extensions.AppServices;

namespace ReactiveUI.Hosting.Extensions.Tests;

/// <summary>Property tests for <see cref="ResourceMutex"/>.</summary>
public partial class ResourceMutexTests
{
    /// <summary>The model state slot that says the lock is held.</summary>
    private const int HeldIndex = 0;

    /// <summary>The model state slot that counts Lock calls that returned true.</summary>
    private const int TrueResultsIndex = 1;

    /// <summary>The model state slot that counts Lock calls that threw an object disposed exception.</summary>
    private const int DisposedThrowsIndex = 2;

    /// <summary>The model state slot that says Dispose was called.</summary>
    private const int DisposedIndex = 3;

    /// <summary>The overload with only a logger and an id.</summary>
    private const int PlainOverload = 0;

    /// <summary>The overload with a resource name.</summary>
    private const int NamedOverload = 1;

    /// <summary>The overload with the global flag.</summary>
    private const int GlobalOverload = 2;

    /// <summary>The number of public Create overloads.</summary>
    private const int OverloadCount = 4;

    /// <summary>The largest number of mutexes held at once.</summary>
    private const int MaxHeldMutexes = 4;

    /// <summary>The largest number of Dispose calls on one mutex.</summary>
    private const int MaxDisposeCalls = 3;

    /// <summary>The iteration count for checks that wait out the two second acquisition timeout.</summary>
    private const int ContendedIterations = 3;

    /// <summary>The iteration count for sequences of operations.</summary>
    private const int SequenceIterations = 60;

    /// <summary>Generates ids that are null, empty or only white space.</summary>
    private static readonly Gen<string?> _blankIds = Gen.Select(
        Gen.OneOf(string.Empty, " ", "\t", "  \t  "),
        Gen.Bool,
        static (blank, useNull) => useNull ? null : blank);

    /// <summary>Generates the inputs for one Create call.</summary>
    private static readonly Gen<CreateArguments> _createArguments = Gen.Select(
        Gen.Int[0, OverloadCount - 1],
        Gen.Bool,
        Gen.Bool,
        Gen.String["abc"].Null(),
        static (overload, global, useLogger, resourceName) => new CreateArguments(overload, global, useLogger, resourceName));

    /// <summary>Verifies that every Create overload rejects a blank mutex id.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task Create_BlankMutexId_ThrowsArgumentException() =>
        await Assert.That(static () => Gen.Select(_blankIds, _createArguments).Sample(static input =>
        {
            try
            {
                Create(input.Item2, input.Item1)?.Dispose();
            }
            catch (ArgumentException)
            {
                return true;
            }

            return false;
        })).ThrowsNothing();

    /// <summary>Verifies that every Create overload locks a unique id, and that disposing any number of times releases it so it can be locked again.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task Create_UniqueId_LocksUntilDisposedThenCanBeLockedAgain() =>
        await Assert.That(static () => Gen.Select(_createArguments, Gen.Int[1, MaxDisposeCalls]).Sample(static input =>
        {
            var id = $"property-{Guid.NewGuid():N}";
            var mutex = Create(input.Item1, id)!;
            var lockedAtCreate = mutex.IsLocked;
            for (var call = 0; call < input.Item2; call++)
            {
                mutex.Dispose();
            }

            var releasedAfterDispose = !mutex.IsLocked;
            var again = Create(input.Item1, id)!;
            var lockedAgain = again.IsLocked;
            again.Dispose();
            return lockedAtCreate && releasedAfterDispose && lockedAgain;
        })).ThrowsNothing();

    /// <summary>Verifies that several local and global mutexes with distinct ids can all be held at the same time.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task Create_DistinctIdsAndScopes_AreAllLockedTogether() =>
        await Assert.That(static () => Gen.Int[1, MaxHeldMutexes].Sample(static count =>
        {
            List<ResourceMutex> held = new();
            try
            {
                for (var index = 0; index < count; index++)
                {
                    // Local and global names share one namespace in session 0, where SSH sessions on Windows run, so each scope gets its own id.
                    var id = $"property-{Guid.NewGuid():N}";
                    held.Add(ResourceMutex.Create(NullLogger.Instance, $"{id}-local", global: false));
                    held.Add(ResourceMutex.Create(NullLogger.Instance, $"{id}-global", global: true));
                }

                return held.TrueForAll(static mutex => mutex.IsLocked);
            }
            finally
            {
                foreach (var mutex in held)
                {
                    mutex.Dispose();
                }
            }
        })).ThrowsNothing();

    /// <summary>Verifies that Lock and Dispose sequences follow a model: Lock keeps a held lock, Dispose releases it, and Lock after Dispose throws.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task Lock_AnyLockAndDisposeSequence_FollowsHoldModel() =>
        await Assert.That(static () => Gen.Const(static () => (new MutexProbe(), new MutexModel())).SampleModelBased(
            [
                Gen.Operation<MutexProbe, MutexModel>(nameof(MutexModel.Lock), static probe => probe.LockOnce(), static model => model.Lock()),
                Gen.Operation<MutexProbe, MutexModel>("Dispose", static probe => probe.Mutex.Dispose(), static model => model.DisposeMutex()),
            ],
            equal: ProbeMatchesModel,
            iter: SequenceIterations)).ThrowsNothing();

    /// <summary>Verifies that Lock on a mutex that already holds its lock returns true and keeps the lock, so a repeated call cannot lose it.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task Lock_WhenAlreadyHeld_ReturnsTrueAndKeepsTheLock()
    {
        using var mutex = ResourceMutex.Create(NullLogger.Instance, $"property-{Guid.NewGuid():N}");

        var relocked = mutex.Lock();

        await Assert.That(relocked).IsTrue();
        await Assert.That(mutex.IsLocked).IsTrue();
    }

    /// <summary>Verifies that Lock after Dispose throws instead of starting an owner thread on released resources.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task Lock_AfterDispose_ThrowsObjectDisposedException()
    {
        var mutex = ResourceMutex.Create(NullLogger.Instance, $"property-{Guid.NewGuid():N}");
        mutex.Dispose();

        await Assert.That(mutex.Lock).Throws<ObjectDisposedException>();
    }

    /// <summary>Verifies that a second live mutex with the same id is not locked until the first is disposed, after which Lock succeeds.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task Create_SameIdWhileHeld_IsNotLockedUntilFirstIsDisposed() =>
        await Assert.That(static () => Gen.Bool.Sample(SecondInstanceWaitsForFirst, iter: ContendedIterations)).ThrowsNothing();

    /// <summary>Holds a mutex, tries to take it again, releases the first and retries.</summary>
    /// <param name="global">Whether the mutex is global.</param>
    /// <returns>True when the second instance is blocked until the first is disposed and then locks.</returns>
    private static bool SecondInstanceWaitsForFirst(bool global)
    {
        var id = $"property-{Guid.NewGuid():N}";
        var first = ResourceMutex.Create(NullLogger.Instance, id, global);
        using var second = ResourceMutex.Create(NullLogger.Instance, id, global);
        var blocked = first.IsLocked && !second.IsLocked;
        first.Dispose();
        return blocked && second.Lock() && second.IsLocked;
    }

    /// <summary>Compares the observable state of a probe with the model.</summary>
    /// <param name="probe">The probe.</param>
    /// <param name="model">The model.</param>
    /// <returns>True when the lock state and Lock outcome counts agree.</returns>
    private static bool ProbeMatchesModel(MutexProbe probe, MutexModel model) =>
        probe.Mutex.IsLocked == model.Held
        && probe.LocksReturnedTrue == model.LocksReturnedTrue
        && probe.LocksThatThrewDisposed == model.LocksThatThrewDisposed;

    /// <summary>Calls the Create overload an argument set selects.</summary>
    /// <param name="arguments">The overload and its arguments.</param>
    /// <param name="id">The mutex id.</param>
    /// <returns>The created mutex.</returns>
    private static ResourceMutex? Create(CreateArguments arguments, string? id)
    {
        ILogger? logger = arguments.UseLogger ? NullLogger.Instance : null;
        return arguments.Overload switch
        {
            PlainOverload => ResourceMutex.Create(logger, id),
            NamedOverload => ResourceMutex.Create(logger, id, arguments.ResourceName),
            GlobalOverload => ResourceMutex.Create(logger, id, arguments.Global),
            _ => ResourceMutex.Create(logger, id, arguments.ResourceName, arguments.Global),
        };
    }

    /// <summary>Describes one Create call.</summary>
    /// <param name="Overload">The overload index.</param>
    /// <param name="Global">Whether a global mutex is requested, for overloads that take it.</param>
    /// <param name="UseLogger">Whether a logger is passed.</param>
    /// <param name="ResourceName">The resource name, for overloads that take it.</param>
    private readonly record struct CreateArguments(int Overload, bool Global, bool UseLogger, string? ResourceName);

    /// <summary>A held mutex with counters for the results of Lock calls.</summary>
    private sealed class MutexProbe
    {
        /// <summary>Initializes a new instance of the <see cref="MutexProbe"/> class holding a unique mutex.</summary>
        public MutexProbe() => Mutex = ResourceMutex.Create(NullLogger.Instance, $"property-{Guid.NewGuid():N}");

        /// <summary>Gets the mutex under test.</summary>
        public ResourceMutex Mutex { get; }

        /// <summary>Gets the number of Lock calls that returned true.</summary>
        public int LocksReturnedTrue { get; private set; }

        /// <summary>Gets the number of Lock calls that threw an object disposed exception.</summary>
        public int LocksThatThrewDisposed { get; private set; }

        /// <summary>Calls Lock and records its outcome.</summary>
        /// <exception cref="InvalidOperationException">Thrown when Lock returns false.</exception>
        public void LockOnce()
        {
            try
            {
                if (!Mutex.Lock())
                {
                    throw new InvalidOperationException("Lock returned false.");
                }

                LocksReturnedTrue++;
            }
            catch (ObjectDisposedException)
            {
                LocksThatThrewDisposed++;
            }
        }
    }

    /// <summary>Models whether a mutex is held and what Lock calls do.</summary>
    private sealed record MutexModel
    {
        /// <summary>Gets the model counters: held flag, true results, disposed throws, disposed flag.</summary>
        public int[] State { get; } = [1, 0, 0, 0];

        /// <summary>Gets a value indicating whether the lock is held.</summary>
        public bool Held => State[HeldIndex] == 1;

        /// <summary>Gets the number of Lock calls that returned true.</summary>
        public int LocksReturnedTrue => State[TrueResultsIndex];

        /// <summary>Gets the number of Lock calls that threw an object disposed exception.</summary>
        public int LocksThatThrewDisposed => State[DisposedThrowsIndex];

        /// <summary>Models a Lock call.</summary>
        public void Lock()
        {
            if (State[DisposedIndex] == 1)
            {
                State[DisposedThrowsIndex]++;
                return;
            }

            State[HeldIndex] = 1;
            State[TrueResultsIndex]++;
        }

        /// <summary>Models a Dispose call.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void DisposeMutex()
        {
            State[HeldIndex] = 0;
            State[DisposedIndex] = 1;
        }
    }
}
