// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Avalonia;
using Avalonia.Controls;
using CsCheck;
using ReactiveUI.Hosting.Extensions.Avalonia.Internals;
using ReactiveUI.Hosting.Extensions.PropertyChecks;

namespace ReactiveUI.Hosting.Extensions.Avalonia.Tests;

/// <summary>Property checks for <see cref="AvaloniaBuilderExtensions"/>.</summary>
public sealed partial class AvaloniaBuilderExtensionsTests
{
    /// <summary>The share of samples with no instance.</summary>
    private const double MissingShare = 0.25;

    /// <summary>Types that derive from <see cref="Window"/>, plus types that do not, and a missing type.</summary>
    private static readonly Gen<Type?> WindowCandidates = Gen.OneOf(
        typeof(Window),
        typeof(TestShellWindow),
        typeof(string),
        typeof(int),
        typeof(object),
        typeof(Control),
        typeof(Application),
        typeof(TestApplication),
        typeof(IAvaloniaShell),
        typeof(Window[]),
        typeof(List<Window>),
        null);

    /// <summary>Types that derive from <see cref="Application"/>, plus types that do not, and a missing type.</summary>
    private static readonly Gen<Type?> ApplicationCandidates = Gen.OneOf(
        typeof(Application),
        typeof(TestApplication),
        typeof(Window),
        typeof(TestShellWindow),
        typeof(string),
        typeof(object),
        typeof(IAvaloniaShell),
        typeof(Application[]),
        null);

    /// <summary>Verifies <c>UseWindow</c> accepts exactly the types deriving from <see cref="Window"/>, records them in order and rejects the rest without changing the builder.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task UseWindow_AnyTypeSequence_AcceptsExactlyWindowTypes()
    {
        var samples = await PropertyRun.HoldsAsync(
            WindowCandidates.List,
            static candidates => TypeRuleHolds(
                candidates,
                typeof(Window),
                static (builder, type) => builder.UseWindow(type),
                static (builder, accepted) => SameTypes(builder.WindowTypes, accepted)));

        await Assert.That(samples).IsGreaterThan(0);
    }

    /// <summary>Verifies <c>UseApplication</c> accepts exactly the types deriving from <see cref="Application"/> and keeps the last accepted one.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task UseApplication_AnyTypeSequence_AcceptsExactlyApplicationTypes()
    {
        var samples = await PropertyRun.HoldsAsync(
            ApplicationCandidates.List,
            static candidates => TypeRuleHolds(
                candidates,
                typeof(Application),
                static (builder, type) => builder.UseApplication(type),
                static (builder, accepted) => builder.ApplicationType == (accepted.Count == 0 ? null : accepted[^1])));

        await Assert.That(samples).IsGreaterThan(0);
    }

    /// <summary>Verifies <c>UseCurrentApplication</c> stores the instance and its runtime type, and rejects a missing instance.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task UseCurrentApplication_AnyInstance_StoresInstanceAndRuntimeType()
    {
        var samples = await PropertyRun.HoldsAsync(Gen.Int[0, 1].Nullable(MissingShare), UseCurrentApplicationFollowsRule, threads: 1);

        await Assert.That(samples).IsGreaterThan(0);
    }

    /// <summary>Verifies the configure actions are stored by reference, the last one wins, and a missing action is stored as given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ConfigureActions_AnySequence_LastActionWins()
    {
        var samples = await PropertyRun.HoldsAsync(Gen.Bool.List, ConfigureActionsFollowRule);

        await Assert.That(samples).IsGreaterThan(0);
    }

    /// <summary>Verifies every extension on a missing builder throws <see cref="ArgumentNullException"/>, whatever the argument.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Extensions_NullBuilder_ThrowArgumentNullExceptionForEveryArgument()
    {
        var samples = await PropertyRun.HoldsAsync(Gen.Bool, NullBuilderAlwaysThrows, threads: 1);

        await Assert.That(samples).IsGreaterThan(0);
    }

    /// <summary>Verifies the concrete builder keeps every property it is given and starts empty.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AvaloniaBuilder_AnyAssignments_RoundTrip()
    {
        var samples = await PropertyRun.HoldsAsync(
            Gen.Select(Gen.Bool, Gen.Bool, WindowCandidates.List),
            static values => BuilderRoundTrips(values.Item1, values.Item2, values.Item3));

        await Assert.That(samples).IsGreaterThan(0);
    }

    /// <summary>Checks a type-selection rule over a sequence of candidate types.</summary>
    /// <param name="candidates">The candidate types in call order.</param>
    /// <param name="requiredBase">The base type an accepted candidate must derive from.</param>
    /// <param name="use">The extension under test.</param>
    /// <param name="observed">Whether the builder's state matches the accepted types so far.</param>
    /// <returns><see langword="true"/> when every outcome matches the rule.</returns>
    private static bool TypeRuleHolds(
        List<Type?> candidates,
        Type requiredBase,
        Func<IAvaloniaBuilder, Type, IAvaloniaBuilder> use,
        Func<AvaloniaBuilder, List<Type>, bool> observed)
    {
        var builder = new AvaloniaBuilder();
        var accepted = new List<Type>();
        foreach (var candidate in candidates)
        {
            var thrown = ThrownException.TypeOf(() => _ = use(builder, candidate!));
            if (thrown != ExpectedFailure(candidate, requiredBase))
            {
                return false;
            }

            if (thrown is null)
            {
                accepted.Add(candidate!);
            }

            if (!observed(builder, accepted))
            {
                return false;
            }
        }

        return true;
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

    /// <summary>Checks a new builder holds nothing.</summary>
    /// <param name="builder">The builder to inspect.</param>
    /// <returns><see langword="true"/> when no property is set.</returns>
    private static bool IsEmpty(AvaloniaBuilder builder) =>
        builder.ApplicationType is null
        && builder.Application is null
        && builder.ConfigureContextAction is null
        && builder.ConfigureAppBuilderAction is null
        && builder.WindowTypes.Count == 0;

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

    /// <summary>Checks <c>UseCurrentApplication</c> for a missing instance, an <see cref="Application"/> or a <see cref="TestApplication"/>.</summary>
    /// <param name="choice">Zero for a plain application, one for a derived one, or <see langword="null"/> for no instance.</param>
    /// <returns><see langword="true"/> when the outcome matches the rule.</returns>
    private static bool UseCurrentApplicationFollowsRule(int? choice)
    {
        var builder = new AvaloniaBuilder();
        if (choice is null)
        {
            return ThrownException.IsExactly<ArgumentNullException>(() => builder.UseCurrentApplication(null!))
                && builder.Application is null
                && builder.ApplicationType is null;
        }

        Application application = choice == 0 ? new() : new TestApplication();
        var result = builder.UseCurrentApplication(application);
        return ReferenceEquals(result, builder)
            && ReferenceEquals(builder.Application, application)
            && builder.ApplicationType == application.GetType();
    }

    /// <summary>Checks that the configure extensions store whatever delegate was given last.</summary>
    /// <param name="presence">For each call, whether a delegate (rather than <see langword="null"/>) is supplied.</param>
    /// <returns><see langword="true"/> when the stored delegates match the last ones supplied.</returns>
    private static bool ConfigureActionsFollowRule(List<bool> presence)
    {
        var builder = new AvaloniaBuilder();
        Action<IAvaloniaContext>? contextAction = null;
        Action<AppBuilder>? appBuilderAction = null;
        foreach (var present in presence)
        {
            contextAction = present ? static _ => { } : null;
            appBuilderAction = present ? static _ => { } : null;
            var first = builder.ConfigureContext(contextAction!);
            var second = builder.ConfigureAppBuilder(appBuilderAction!);
            if (!ReferenceEquals(first, builder)
                || !ReferenceEquals(second, builder)
                || builder.ConfigureContextAction != contextAction
                || builder.ConfigureAppBuilderAction != appBuilderAction)
            {
                return false;
            }
        }

        return builder.ConfigureContextAction == contextAction && builder.ConfigureAppBuilderAction == appBuilderAction;
    }

    /// <summary>Checks every builder extension throws <see cref="ArgumentNullException"/> for a missing receiver.</summary>
    /// <param name="withArguments">Whether the other arguments are valid or missing.</param>
    /// <returns><see langword="true"/> when all five extensions throw.</returns>
    private static bool NullBuilderAlwaysThrows(bool withArguments)
    {
        IAvaloniaBuilder? builder = null;
        var windowType = withArguments ? typeof(TestShellWindow) : null;
        var applicationType = withArguments ? typeof(TestApplication) : null;
        var application = withArguments ? new TestApplication() : null;
        Action<IAvaloniaContext>? contextAction = withArguments ? static _ => { } : null;
        Action<AppBuilder>? appBuilderAction = withArguments ? static _ => { } : null;
        return ThrownException.IsExactly<ArgumentNullException>(() => builder!.UseWindow(windowType!))
            && ThrownException.IsExactly<ArgumentNullException>(() => builder!.UseApplication(applicationType!))
            && ThrownException.IsExactly<ArgumentNullException>(() => builder!.UseCurrentApplication(application!))
            && ThrownException.IsExactly<ArgumentNullException>(() => builder!.ConfigureContext(contextAction!))
            && ThrownException.IsExactly<ArgumentNullException>(() => builder!.ConfigureAppBuilder(appBuilderAction!));
    }

    /// <summary>Checks the concrete builder stores each property independently.</summary>
    /// <param name="setContext">Whether to assign the context action.</param>
    /// <param name="setApplication">Whether to assign the application type.</param>
    /// <param name="windows">The window types to add.</param>
    /// <returns><see langword="true"/> when every property reads back what was written.</returns>
    private static bool BuilderRoundTrips(bool setContext, bool setApplication, List<Type?> windows)
    {
        var builder = new AvaloniaBuilder();
        var startsEmpty = IsEmpty(builder);

        Action<IAvaloniaContext> contextAction = static _ => { };
        builder.ConfigureContextAction = setContext ? contextAction : null;
        builder.ApplicationType = setApplication ? typeof(TestApplication) : null;
        foreach (var window in windows)
        {
            builder.WindowTypes.Add(window!);
        }

        return startsEmpty
            && (builder.ConfigureContextAction == contextAction) == setContext
            && (builder.ApplicationType == typeof(TestApplication)) == setApplication
            && builder.WindowTypes.Count == windows.Count;
    }
}
