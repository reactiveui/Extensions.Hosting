// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Hosting;
using ReactiveUI.Hosting.Extensions.Maui.Internals;
using ReactiveUI.Hosting.Extensions.PropertyChecks;
using MauiContext = ReactiveUI.Hosting.Extensions.Maui.Internals.MauiContext;

namespace ReactiveUI.Hosting.Extensions.Maui.Platform.Tests;

/// <summary>Property checks for <see cref="MauiBuilderExtensions"/>.</summary>
public partial class MauiBuilderExtensionsTests
{
    /// <summary>The most pages or actions in one sample.</summary>
    private const int MaxItems = 5;

    /// <summary>Gets page candidates, including types that are not pages and a missing type.</summary>
    private static Gen<Type?> PageCandidates { get; } = Gen.OneOf(
        typeof(ContentPage),
        typeof(Page),
        typeof(PropertyContentPage),
        typeof(Application),
        typeof(string),
        null);

    /// <summary>Verifies adding pages keeps the valid ones in order, rejects the first invalid one, and gives a missing result for a missing builder.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AddSingletonPage_AnyPages_KeepsValidPagesInOrder()
    {
        var samples = await PropertyRun.HoldsAsync(Gen.Select(PageCandidates.List[0, MaxItems], Gen.Bool), static values => PagesFollowRules(values.Item1, values.Item2), threads: 1);

        await Assert.That(samples).IsGreaterThan(0);
    }

    /// <summary>Verifies the last context action wins, the builder is returned, and a missing builder is rejected.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ConfigureContext_AnyActions_KeepsTheLastAction()
    {
        var samples = await PropertyRun.HoldsAsync(Gen.Select(Gen.Int[0, MaxItems], Gen.Bool), static values => ContextActionsFollowRules(values.Item1, values.Item2), threads: 1);

        await Assert.That(samples).IsGreaterThan(0);
    }

    /// <summary>Verifies the application overloads reject missing arguments and otherwise record the application, its factory and the customization call.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task UseMauiApp_AnyOverloadAndArguments_FollowRules()
    {
        var samples = await PropertyRun.HoldsAsync(
            Gen.Select(Gen.Bool, Gen.Bool, Gen.Bool, Gen.Bool),
            static values => ApplicationOverloadFollowsRules(new(values.Item1, values.Item2, values.Item3 || values.Item1, values.Item4)),
            threads: 1);

        await Assert.That(samples).IsGreaterThan(0);
    }

    /// <summary>Adds pages to a builder and compares the outcome with the rules.</summary>
    /// <param name="pages">The pages to add, in order.</param>
    /// <param name="nullReceiver"><see langword="true"/> to call the extension on a missing builder.</param>
    /// <returns><see langword="true"/> when the outcome follows the rules.</returns>
    private static bool PagesFollowRules(List<Type?> pages, bool nullReceiver)
    {
        if (nullReceiver)
        {
            var missing = true;
            foreach (var page in pages)
            {
                missing &= ((IMauiBuilder)null!).AddSingletonPage(page!) is null;
            }

            return missing;
        }

        var builder = new MauiBuilder(static _ => { });
        var expected = new List<Type>();
        Type? expectedFailure = null;
        foreach (var page in pages)
        {
            expectedFailure = PageFailureOf(page);
            if (expectedFailure is not null)
            {
                break;
            }

            expected.Add(page!);
        }

        var thrown = ThrownException.TypeOf(() =>
        {
            foreach (var page in pages)
            {
                if (!ReferenceEquals(builder.AddSingletonPage(page!), builder))
                {
                    throw new InvalidOperationException("The builder was not returned.");
                }
            }
        });

        return thrown == expectedFailure && builder.PageTypes.SequenceEqual(expected);
    }

    /// <summary>States the exception a page type must throw.</summary>
    /// <param name="page">The page type.</param>
    /// <returns>The exception type, or <see langword="null"/> when the type is accepted.</returns>
    private static Type? PageFailureOf(Type? page)
    {
        if (page is null)
        {
            return typeof(ArgumentNullException);
        }

        return typeof(Page).IsAssignableFrom(page) ? null : typeof(ArgumentException);
    }

    /// <summary>Sets context actions on a builder and checks which one is kept.</summary>
    /// <param name="actions">How many actions to set.</param>
    /// <param name="nullReceiver"><see langword="true"/> to call the extension on a missing builder.</param>
    /// <returns><see langword="true"/> when the last action is kept and a missing builder is rejected.</returns>
    private static bool ContextActionsFollowRules(int actions, bool nullReceiver)
    {
        if (nullReceiver)
        {
            return ThrownException.IsExactly<ArgumentNullException>(static () => ((IMauiBuilder)null!).ConfigureContext(static _ => { }));
        }

        var builder = new MauiBuilder(static _ => { });
        var invoked = -1;
        var returned = true;
        for (var i = 0; i < actions; i++)
        {
            var index = i;
            returned &= ReferenceEquals(builder.ConfigureContext(_ => invoked = index), builder);
        }

        if (actions == 0)
        {
            return builder.ConfigureContextAction is null;
        }

        builder.ConfigureContextAction!(new MauiContext());
        return returned && invoked == actions - 1;
    }

    /// <summary>Calls one application overload with the generated arguments and checks the outcome.</summary>
    /// <param name="plan">Which overload and which arguments to use.</param>
    /// <returns><see langword="true"/> when the outcome follows the rules.</returns>
    private static bool ApplicationOverloadFollowsRules(ApplicationPlan plan)
    {
        var builder = plan.NullReceiver ? null : new MauiBuilder(static _ => { });
        var configured = 0;
        Action<MauiAppBuilder>? configure = plan.WithConfigure ? _ => configured++ : null;
        var thrown = ThrownException.TypeOf(() => UseApplication(plan, builder, configure));
        if (plan.NullReceiver || plan.NullArgument)
        {
            return thrown == typeof(ArgumentNullException);
        }

        return thrown is null && RecordsApplication(builder!) && configured == (plan.WithConfigure ? 1 : 0);
    }

    /// <summary>Calls the overload the plan selects.</summary>
    /// <param name="plan">Which overload and which arguments to use.</param>
    /// <param name="builder">The builder, or <see langword="null"/>.</param>
    /// <param name="configure">The customization delegate, or <see langword="null"/>.</param>
    private static void UseApplication(ApplicationPlan plan, MauiBuilder? builder, Action<MauiAppBuilder>? configure)
    {
        if (plan.UseInstance)
        {
            _ = builder!.UseMauiApp((PropertyMauiApplication)null!, configure);
            return;
        }

        Func<IServiceProvider, PropertyMauiApplication>? factory = plan.NullArgument ? null : static _ => null!;
        _ = builder!.UseMauiApp(factory!, configure);
    }

    /// <summary>Checks the builder recorded the application type, application and factory.</summary>
    /// <param name="builder">The builder.</param>
    /// <returns><see langword="true"/> when the builder holds what the factory overload records.</returns>
    private static bool RecordsApplication(MauiBuilder builder)
    {
        using var provider = new ServiceCollection().BuildServiceProvider();
        return builder.ApplicationType == typeof(PropertyMauiApplication)
            && builder.ApplicationFactory!(provider) is null
            && builder.Application is null;
    }

    /// <summary>Plans one application overload call.</summary>
    /// <param name="UseInstance">Whether to use the instance overload; it is only called with a missing application, since a real application needs the UI thread.</param>
    /// <param name="WithConfigure">Whether to pass a customization delegate.</param>
    /// <param name="NullArgument">Whether the application or factory argument is missing.</param>
    /// <param name="NullReceiver">Whether the builder is missing.</param>
    private readonly record struct ApplicationPlan(bool UseInstance, bool WithConfigure, bool NullArgument, bool NullReceiver);

    /// <summary>A page type that is never constructed, only recorded.</summary>
    public sealed class PropertyContentPage : ContentPage;

    /// <summary>An application type that is never constructed, only recorded.</summary>
    public sealed class PropertyMauiApplication : Application;
}
