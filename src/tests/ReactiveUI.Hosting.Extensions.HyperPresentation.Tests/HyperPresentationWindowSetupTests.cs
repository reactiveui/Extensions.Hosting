// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Hosting;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Hosting.Extensions.HyperPresentation.Internals;
using ReactiveUI.Hosting.Extensions.PropertyChecks;

namespace ReactiveUI.Hosting.Extensions.HyperPresentation.Tests;

/// <summary>Property checks for <see cref="HyperPresentationWindowSetup"/>.</summary>
public sealed class HyperPresentationWindowSetupTests
{
    /// <summary>The window side of the second options.</summary>
    private const int SecondSide = 2;

    /// <summary>Verifies two setups are equal exactly when they hold the same two delegates, and equal setups have equal hash codes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Equality_AnyDelegatePair_EqualExactlyWhenDelegatesAreSame()
    {
        var samples = await PropertyRun.HoldsAsync(
            Gen.Select(Gen.Int[0, 1], Gen.Int[0, 1], Gen.Int[0, 1], Gen.Int[0, 1]),
            static values => EqualityFollowsDelegates(values.Item1, values.Item2, values.Item3, values.Item4));

        await Assert.That(samples).IsGreaterThan(0);
    }

    /// <summary>Opens nothing; only its identity matters.</summary>
    /// <param name="services">The host's services.</param>
    /// <returns>Never returns.</returns>
    /// <exception cref="InvalidOperationException">Always.</exception>
    private static AccessibleWindow FirstOpener(IServiceProvider services) => throw new InvalidOperationException("first");

    /// <summary>Opens nothing; only its identity matters.</summary>
    /// <param name="services">The host's services.</param>
    /// <returns>Never returns.</returns>
    /// <exception cref="InvalidOperationException">Always.</exception>
    private static AccessibleWindow SecondOpener(IServiceProvider services) => throw new InvalidOperationException("second");

    /// <summary>Gives the first set of options.</summary>
    /// <param name="services">The host's services.</param>
    /// <returns>The options.</returns>
    private static UiWindowOptions FirstOptions(IServiceProvider services) => new("first", 1, 1);

    /// <summary>Gives the second set of options.</summary>
    /// <param name="services">The host's services.</param>
    /// <returns>The options.</returns>
    private static UiWindowOptions SecondOptions(IServiceProvider services) => new("second", SecondSide, SecondSide);

    /// <summary>Picks an opener by index.</summary>
    /// <param name="index">Zero or one.</param>
    /// <returns>The opener.</returns>
    private static Func<IServiceProvider, AccessibleWindow> Opener(int index) => index == 0 ? FirstOpener : SecondOpener;

    /// <summary>Picks an options delegate by index.</summary>
    /// <param name="index">Zero or one.</param>
    /// <returns>The options delegate.</returns>
    private static Func<IServiceProvider, UiWindowOptions> Options(int index) => index == 0 ? FirstOptions : SecondOptions;

    /// <summary>Checks record equality against delegate identity for one pair of setups.</summary>
    /// <param name="firstOpener">Opener index of the first setup.</param>
    /// <param name="firstOptions">Options index of the first setup.</param>
    /// <param name="secondOpener">Opener index of the second setup.</param>
    /// <param name="secondOptions">Options index of the second setup.</param>
    /// <returns><see langword="true"/> when equality matches the model.</returns>
    private static bool EqualityFollowsDelegates(int firstOpener, int firstOptions, int secondOpener, int secondOptions)
    {
        var first = new HyperPresentationWindowSetup(Opener(firstOpener), Options(firstOptions));
        var second = new HyperPresentationWindowSetup(Opener(secondOpener), Options(secondOptions));
        var expected = firstOpener == secondOpener && firstOptions == secondOptions;
        return first.Equals(second) == expected
            && (first == second) == expected
            && (!expected || first.GetHashCode() == second.GetHashCode())
            && first.Equals(first with { });
    }
}
