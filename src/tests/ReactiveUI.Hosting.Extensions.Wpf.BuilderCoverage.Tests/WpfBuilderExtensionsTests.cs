// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using System.Windows;
using CsCheck;
using ReactiveUI.Hosting.Extensions.PropertyChecks;

namespace ReactiveUI.Hosting.Extensions.Wpf.BuilderCoverage.Tests;

/// <summary>Property checks for <see cref="WpfBuilderExtensions"/>.</summary>
public sealed class WpfBuilderExtensionsTests
{
    /// <summary>The share of samples with no type.</summary>
    private const double MissingShare = 0.25;

    /// <summary>Types that derive from <see cref="Window"/>, plus types that do not, and a missing type.</summary>
    private static readonly Gen<Type?> WindowCandidates = Gen.OneOf(
        typeof(Window),
        typeof(PropertyShellWindow),
        typeof(string),
        typeof(int),
        typeof(object),
        typeof(FrameworkElement),
        typeof(Application),
        typeof(PropertyApplication),
        typeof(IWpfShell),
        typeof(Window[]),
        typeof(List<Window>),
        null);

    /// <summary>Types that derive from <see cref="Application"/>, plus types that do not, and a missing type.</summary>
    private static readonly Gen<Type?> ApplicationCandidates = Gen.OneOf(
        typeof(Application),
        typeof(PropertyApplication),
        typeof(Window),
        typeof(PropertyShellWindow),
        typeof(string),
        typeof(object),
        typeof(IWpfShell),
        typeof(Application[]),
        null);

    /// <summary>Verifies <c>UseWindow</c> accepts exactly the types deriving from <see cref="Window"/> and records them in order.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task UseWindow_AnyTypeSequence_AcceptsExactlyWindowTypes()
    {
        var samples = await PropertyRun.HoldsAsync(WindowCandidates.List, UseWindowFollowsRule);

        await Assert.That(samples).IsGreaterThan(0);
    }

    /// <summary>Verifies <c>UseApplication</c> accepts exactly the types deriving from <see cref="Application"/> and keeps the last accepted one.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task UseApplication_AnyTypeSequence_AcceptsExactlyApplicationTypes()
    {
        var samples = await PropertyRun.HoldsAsync(ApplicationCandidates.List, UseApplicationFollowsRule);

        await Assert.That(samples).IsGreaterThan(0);
    }

    /// <summary>Verifies <c>UseCurrentApplication</c> stores the instance and its runtime type, and rejects a missing instance.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task UseCurrentApplication_AnyInstance_StoresInstanceAndRuntimeType()
    {
        var samples = await PropertyRun.HoldsAsync(Gen.Int[0, 1].Nullable(MissingShare), UseCurrentApplicationFollowsRule);

        await Assert.That(samples).IsGreaterThan(0);
    }

    /// <summary>Verifies <c>ConfigureContext</c> stores the last action it was given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ConfigureContext_AnySequence_LastActionWins()
    {
        var samples = await PropertyRun.HoldsAsync(Gen.Bool.List, ConfigureContextFollowsRule);

        await Assert.That(samples).IsGreaterThan(0);
    }

    /// <summary>Verifies a missing builder gives a missing result from <c>UseWindow</c> and throws <see cref="ArgumentNullException"/> from the others.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Extensions_NullBuilder_FollowNullReceiverContract()
    {
        var samples = await PropertyRun.HoldsAsync(WindowCandidates, NullBuilderFollowsContract);

        await Assert.That(samples).IsGreaterThan(0);
    }

    /// <summary>Checks the window rule over a sequence of candidate types.</summary>
    /// <param name="candidates">The candidate types in call order.</param>
    /// <returns><see langword="true"/> when every outcome matches the rule.</returns>
    private static bool UseWindowFollowsRule(List<Type?> candidates)
    {
        var builder = new RecordingWpfBuilder();
        var accepted = new List<Type>();
        foreach (var candidate in candidates)
        {
            IWpfBuilder? result = null;
            var thrown = ThrownException.TypeOf(() => result = builder.UseWindow(candidate!));
            if (thrown != ExpectedFailure(candidate, typeof(Window)))
            {
                return false;
            }

            if (thrown is null)
            {
                accepted.Add(candidate!);
            }

            if (thrown is null && !ReferenceEquals(result, builder))
            {
                return false;
            }

            if (!SameTypes(builder.WindowTypes, accepted))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Checks the application rule over a sequence of candidate types.</summary>
    /// <param name="candidates">The candidate types in call order.</param>
    /// <returns><see langword="true"/> when every outcome matches the rule.</returns>
    private static bool UseApplicationFollowsRule(List<Type?> candidates)
    {
        var builder = new RecordingWpfBuilder();
        Type? expected = null;
        foreach (var candidate in candidates)
        {
            IWpfBuilder? result = null;
            var thrown = ThrownException.TypeOf(() => result = builder.UseApplication(candidate!));
            if (thrown != ExpectedFailure(candidate, typeof(Application)))
            {
                return false;
            }

            if (thrown is null)
            {
                expected = candidate;
            }

            if ((thrown is null && !ReferenceEquals(result, builder)) || builder.ApplicationType != expected)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Checks <c>UseCurrentApplication</c> for a missing instance, an <see cref="Application"/> or a derived one.</summary>
    /// <param name="choice">Zero for a plain application, one for a derived one, or <see langword="null"/> for no instance.</param>
    /// <returns><see langword="true"/> when the outcome matches the rule.</returns>
    private static bool UseCurrentApplicationFollowsRule(int? choice)
    {
        var builder = new RecordingWpfBuilder();
        if (choice is null)
        {
            return ThrownException.IsExactly<ArgumentNullException>(() => builder.UseCurrentApplication(null!))
                && builder.Application is null
                && builder.ApplicationType is null;
        }

        // WPF allows one Application per process, so the instance skips its constructor.
        var type = choice == 0 ? typeof(Application) : typeof(PropertyApplication);
        var application = (Application)RuntimeHelpers.GetUninitializedObject(type);
        var result = builder.UseCurrentApplication(application);
        return ReferenceEquals(result, builder)
            && ReferenceEquals(builder.Application, application)
            && builder.ApplicationType == type;
    }

    /// <summary>Checks <c>ConfigureContext</c> stores whatever delegate was given last.</summary>
    /// <param name="presence">For each call, whether a delegate (rather than <see langword="null"/>) is supplied.</param>
    /// <returns><see langword="true"/> when the stored delegate matches the last one supplied.</returns>
    private static bool ConfigureContextFollowsRule(List<bool> presence)
    {
        var builder = new RecordingWpfBuilder();
        Action<IWpfContext>? action = null;
        foreach (var present in presence)
        {
            action = present ? static _ => { } : null;
            var result = builder.ConfigureContext(action!);
            if (!ReferenceEquals(result, builder) || builder.ConfigureContextAction != action)
            {
                return false;
            }
        }

        return builder.ConfigureContextAction == action;
    }

    /// <summary>Checks every builder extension on a missing receiver.</summary>
    /// <param name="candidate">The type argument passed to the extensions.</param>
    /// <returns><see langword="true"/> when <c>UseWindow</c> returns null and the others throw.</returns>
    private static bool NullBuilderFollowsContract(Type? candidate)
    {
        IWpfBuilder? builder = null;
        return builder!.UseWindow(candidate!) is null
            && ThrownException.IsExactly<ArgumentNullException>(() => builder!.UseApplication(candidate!))
            && ThrownException.IsExactly<ArgumentNullException>(() => builder!.UseCurrentApplication(null!))
            && ThrownException.IsExactly<ArgumentNullException>(static () => ((IWpfBuilder?)null)!.ConfigureContext(static _ => { }));
    }

    /// <summary>States the exception the type rule requires for a candidate.</summary>
    /// <param name="candidate">The candidate type.</param>
    /// <param name="requiredBase">The base type an accepted candidate must derive from.</param>
    /// <returns>The required exception type, or <see langword="null"/> when the candidate is accepted.</returns>
    private static Type? ExpectedFailure(Type? candidate, Type requiredBase)
    {
        if (candidate is null)
        {
            return typeof(ArgumentNullException);
        }

        return requiredBase.IsAssignableFrom(candidate) ? null : typeof(ArgumentException);
    }

    /// <summary>Compares the builder's window types with the accepted ones, in order.</summary>
    /// <param name="actual">The builder's window types.</param>
    /// <param name="expected">The types the rule accepted.</param>
    /// <returns><see langword="true"/> when both hold the same types in the same order.</returns>
    private static bool SameTypes(IList<Type> actual, List<Type> expected)
    {
        if (actual.Count != expected.Count)
        {
            return false;
        }

        for (var i = 0; i < expected.Count; i++)
        {
            if (actual[i] != expected[i])
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>A WPF builder that stores what the extensions give it.</summary>
    private sealed class RecordingWpfBuilder : IWpfBuilder
    {
        /// <inheritdoc />
        public Application? Application { get; set; }

        /// <inheritdoc />
        public Type? ApplicationType { get; set; }

        /// <inheritdoc />
        public Action<IWpfContext>? ConfigureContextAction { get; set; }

        /// <inheritdoc />
        public IList<Type> WindowTypes { get; } = [];
    }
}
