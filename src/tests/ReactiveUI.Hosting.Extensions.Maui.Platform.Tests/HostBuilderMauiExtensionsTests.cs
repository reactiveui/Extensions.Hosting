// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Maui.Controls;
using ReactiveUI.Hosting.Extensions.Maui.Internals;
using ReactiveUI.Hosting.Extensions.PropertyChecks;

namespace ReactiveUI.Hosting.Extensions.Maui.Platform.Tests;

/// <summary>Property checks for <see cref="HostBuilderMauiExtensions"/>.</summary>
public sealed class HostBuilderMauiExtensionsTests
{
    /// <summary>The most steps in a generated order.</summary>
    private const int MaxSteps = 5;

    /// <summary>The most pages in one configure step.</summary>
    private const int MaxPages = 3;

    /// <summary>The key the builder stores its MAUI context under.</summary>
    private const string ContextKey = "MauiContext";

    /// <summary>How a step changes the builder.</summary>
    private enum StepKind
    {
        /// <summary>Links the MAUI lifetime.</summary>
        Lifetime = 0,

        /// <summary>Configures MAUI with a set of pages.</summary>
        Configure = 1,

        /// <summary>Configures a MAUI shell.</summary>
        Shell = 2,
    }

    /// <summary>Gets page candidates: pages, a shell page, and types that are not pages.</summary>
    private static Gen<Type?> PageCandidates { get; } = Gen.OneOf(
        typeof(ContentPage),
        typeof(PropertyShellPage),
        typeof(Page),
        typeof(Application),
        typeof(string),
        typeof(object),
        null);

    /// <summary>Gets the generated steps.</summary>
    private static Gen<Step> Steps { get; } = Gen.Select(
        Gen.Enum<StepKind>(),
        PageCandidates.List[0, MaxPages],
        PageCandidates,
        static (kind, pages, shell) => new Step(kind, pages, shell));

    /// <summary>Gets the generated orders of steps.</summary>
    private static Gen<List<Step>> StepOrders { get; } = Steps.List[0, MaxSteps];

    /// <summary>Verifies any order of steps on an application builder follows the registration rules.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ApplicationBuilder_AnyCallOrder_RegistersWhatWasConfigured()
    {
        var samples = await PropertyRun.HoldsAsync(StepOrders, static steps => OrderFollowsModel(steps, false), threads: 1);

        await Assert.That(samples).IsGreaterThan(0);
    }

    /// <summary>Verifies any order of steps on a host builder follows the registration rules.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task HostBuilder_AnyCallOrder_RegistersWhatWasConfigured()
    {
        var samples = await PropertyRun.HoldsAsync(StepOrders, static steps => OrderFollowsModel(steps, true), threads: 1);

        await Assert.That(samples).IsGreaterThan(0);
    }

    /// <summary>Verifies every extension rejects a missing application builder, and a missing host builder gives a missing or rejected result.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Extensions_NullReceiver_FollowNullReceiverContract()
    {
        var samples = await PropertyRun.HoldsAsync(Gen.Select(PageCandidates, Gen.Bool), NullReceiversFollowContract, threads: 1);

        await Assert.That(samples).IsGreaterThan(0);
    }

    /// <summary>Verifies a configure delegate is called once per call, and a throwing delegate leaves nothing registered.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ConfigureMaui_ThrowingDelegate_RegistersNothing()
    {
        var samples = await PropertyRun.HoldsAsync(Gen.Int[0, MaxSteps], ThrowingDelegateRegistersNothing, threads: 1);

        await Assert.That(samples).IsGreaterThan(0);
    }

    /// <summary>Verifies linking the lifetime before configuring MAUI still registers the context, thread and hosted service.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task UseMauiLifetime_BeforeConfigure_StillRegistersHostingServices()
    {
        var applicationBuilder = Host.CreateEmptyApplicationBuilder(new());
        _ = applicationBuilder.UseMauiLifetime().ConfigureMaui();

        await Assert.That(Count(applicationBuilder.Services, typeof(IMauiContext), null)).IsEqualTo(1);
        await Assert.That(Count(applicationBuilder.Services, typeof(MauiThread), null)).IsEqualTo(1);
        await Assert.That(Count(applicationBuilder.Services, typeof(IHostedService), null)).IsEqualTo(1);
    }

    /// <summary>Runs an order of steps and compares the result with the rules.</summary>
    /// <param name="steps">The steps, in order.</param>
    /// <param name="useHostBuilder"><see langword="true"/> to use <see cref="IHostBuilder"/>; otherwise <see cref="IHostApplicationBuilder"/>.</param>
    /// <returns><see langword="true"/> when the outcome matches the rules.</returns>
    private static bool OrderFollowsModel(List<Step> steps, bool useHostBuilder)
    {
        var expected = ExpectedOutcome(steps);
        var run = useHostBuilder ? RunHostBuilder(steps) : RunApplicationBuilder(steps);
        return run.Thrown == expected.Thrown && (expected.Thrown is not null || RunMatches(run, expected));
    }

    /// <summary>Applies the steps to an application builder, stopping at the first failure.</summary>
    /// <param name="steps">The steps.</param>
    /// <returns>What happened.</returns>
    private static RunResult RunApplicationBuilder(List<Step> steps)
    {
        IHostApplicationBuilder builder = Host.CreateEmptyApplicationBuilder(new());
        var contextActions = new List<IMauiContext>();
        var thrown = ThrownException.TypeOf(() =>
        {
            foreach (var step in steps)
            {
                _ = Apply(builder, step, contextActions);
            }
        });

        return new(thrown, builder.Services, builder.Properties, contextActions);
    }

    /// <summary>Applies the steps to a host builder and builds it.</summary>
    /// <param name="steps">The steps.</param>
    /// <returns>What happened.</returns>
    private static RunResult RunHostBuilder(List<Step> steps)
    {
        IServiceCollection? captured = null;
        var builder = new HostBuilder();
        var contextActions = new List<IMauiContext>();
        var thrown = ThrownException.TypeOf(() =>
        {
            foreach (var step in steps)
            {
                _ = Apply(builder, step, contextActions);
            }
        });

        if (thrown is not null)
        {
            return new(thrown, null, builder.Properties, contextActions);
        }

        _ = builder.ConfigureServices((_, services) => captured = services);
        thrown = ThrownException.TypeOf(() => builder.Build().Dispose());
        return new(thrown, captured, builder.Properties, contextActions);
    }

    /// <summary>Applies one step to a host application builder.</summary>
    /// <param name="builder">The host application builder to change.</param>
    /// <param name="step">The step to apply to the host application builder.</param>
    /// <param name="contextActions">The list that receives each context a configure action is given by the host application builder.</param>
    /// <returns>The host application builder.</returns>
    private static IHostApplicationBuilder Apply(IHostApplicationBuilder builder, Step step, List<IMauiContext> contextActions) => step.Kind switch
    {
        StepKind.Lifetime => builder.UseMauiLifetime(),
        StepKind.Configure => builder.ConfigureMaui(maui => ConfigurePages(maui, step, contextActions)),
        _ => builder.ConfigureMauiShell(step.Shell!),
    };

    /// <summary>Applies one step to a generic host builder.</summary>
    /// <param name="builder">The generic host builder to change.</param>
    /// <param name="step">The step to apply to the generic host builder.</param>
    /// <param name="contextActions">The list that receives each context a configure action is given by the generic host builder.</param>
    /// <returns>The generic host builder, which is missing only when the builder is missing.</returns>
    private static IHostBuilder? Apply(IHostBuilder builder, Step step, List<IMauiContext> contextActions) => step.Kind switch
    {
        StepKind.Lifetime => builder.UseMauiLifetime(),
        StepKind.Configure => builder.ConfigureMaui(maui => ConfigurePages(maui, step, contextActions)),
        _ => builder.ConfigureMauiShell(step.Shell!),
    };

    /// <summary>Adds a step's pages and records the context the configure action receives.</summary>
    /// <param name="maui">The MAUI builder.</param>
    /// <param name="step">The step.</param>
    /// <param name="contextActions">The list that records contexts.</param>
    private static void ConfigurePages(IMauiBuilder maui, Step step, List<IMauiContext> contextActions)
    {
        _ = maui.ConfigureContext(contextActions.Add);
        foreach (var page in step.Pages)
        {
            _ = maui.AddSingletonPage(page!);
        }
    }

    /// <summary>Works out what the rules say an order of steps should do.</summary>
    /// <param name="steps">The steps, in order.</param>
    /// <returns>The expected outcome.</returns>
    private static ExpectedRegistration ExpectedOutcome(List<Step> steps)
    {
        var outcome = new ExpectedRegistration(null, false, false, 0, []);
        foreach (var step in steps)
        {
            var failure = FailureOf(step);
            if (failure is not null)
            {
                return outcome with { Thrown = failure };
            }

            outcome = Advance(outcome, step);
        }

        return outcome;
    }

    /// <summary>States the exception a step must throw.</summary>
    /// <param name="step">The step.</param>
    /// <returns>The exception type, or <see langword="null"/> when the step is accepted.</returns>
    private static Type? FailureOf(Step step)
    {
        if (step.Kind == StepKind.Lifetime)
        {
            return null;
        }

        if (step.Kind == StepKind.Shell)
        {
            return ShellFailureOf(step.Shell);
        }

        foreach (var page in step.Pages)
        {
            var failure = PageFailureOf(page);
            if (failure is not null)
            {
                return failure;
            }
        }

        return null;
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

    /// <summary>States the exception a shell type must throw.</summary>
    /// <param name="shell">The shell type.</param>
    /// <returns>The exception type, or <see langword="null"/> when the type is accepted.</returns>
    private static Type? ShellFailureOf(Type? shell) =>
        PageFailureOf(shell) ?? (typeof(IMauiShell).IsAssignableFrom(shell) ? null : typeof(ArgumentException));

    /// <summary>Applies one accepted step to the expected outcome.</summary>
    /// <param name="outcome">The outcome so far.</param>
    /// <param name="step">The accepted step.</param>
    /// <returns>The new outcome.</returns>
    private static ExpectedRegistration Advance(ExpectedRegistration outcome, Step step)
    {
        if (step.Kind == StepKind.Lifetime)
        {
            return outcome with { Linked = true };
        }

        var pages = new List<Type>(outcome.Pages);
        if (step.Kind == StepKind.Shell)
        {
            pages.Add(step.Shell!);
            return outcome with { Registered = true, Pages = pages };
        }

        foreach (var page in step.Pages)
        {
            pages.Add(page!);
        }

        return outcome with { Registered = true, ConfigureCalls = outcome.ConfigureCalls + 1, Pages = pages };
    }

    /// <summary>Compares a run's registrations with the expected outcome.</summary>
    /// <param name="run">The run.</param>
    /// <param name="expected">The expected outcome.</param>
    /// <returns><see langword="true"/> when they agree.</returns>
    private static bool RunMatches(RunResult run, ExpectedRegistration expected)
    {
        var services = run.Services!;
        var registered = expected.Registered ? 1 : 0;
        if (Count(services, typeof(IMauiContext), null) != registered
            || Count(services, typeof(MauiThread), null) != registered
            || Count(services, typeof(IHostedService), null) != registered
            || run.ContextActions.Count != expected.ConfigureCalls)
        {
            return false;
        }

        return run.Properties.TryGetValue(ContextKey, out var context)
            ? ((IMauiContext)context).IsLifetimeLinked == expected.Linked && PagesMatch(services, expected.Pages)
            : !expected.Linked && !expected.Registered;
    }

    /// <summary>Compares the page registrations with the expected pages.</summary>
    /// <param name="services">The registered services.</param>
    /// <param name="pages">The expected pages, in order of registration.</param>
    /// <returns><see langword="true"/> when each page type, and each shell, is registered as often as expected.</returns>
    private static bool PagesMatch(IServiceCollection services, List<Type> pages)
    {
        var shells = 0;
        foreach (var page in pages)
        {
            shells += typeof(IMauiShell).IsAssignableFrom(page) ? 1 : 0;
        }

        return Count(services, typeof(IMauiShell), null) == shells
            && Count(services, typeof(ContentPage), typeof(ContentPage)) == Occurrences(pages, typeof(ContentPage))
            && Count(services, typeof(PropertyShellPage), typeof(PropertyShellPage)) == Occurrences(pages, typeof(PropertyShellPage))
            && Count(services, typeof(Page), typeof(Page)) == Occurrences(pages, typeof(Page));
    }

    /// <summary>Counts how often a type appears in a list.</summary>
    /// <param name="types">The list.</param>
    /// <param name="type">The type to count.</param>
    /// <returns>The number of times the type appears.</returns>
    private static int Occurrences(List<Type> types, Type type)
    {
        var count = 0;
        foreach (var candidate in types)
        {
            count += candidate == type ? 1 : 0;
        }

        return count;
    }

    /// <summary>Counts the descriptors for a service type and, optionally, an implementation type.</summary>
    /// <param name="services">The registered services.</param>
    /// <param name="serviceType">The service type to find.</param>
    /// <param name="implementationType">The implementation type to require, or <see langword="null"/> for any.</param>
    /// <returns>The number of matching descriptors.</returns>
    private static int Count(IServiceCollection services, Type serviceType, Type? implementationType)
    {
        var count = 0;
        foreach (var descriptor in services)
        {
            count += descriptor.ServiceType == serviceType && (implementationType is null || descriptor.ImplementationType == implementationType) ? 1 : 0;
        }

        return count;
    }

    /// <summary>Checks missing receivers.</summary>
    /// <param name="values">The shell type passed to the shell extensions, and whether the configure overload with a delegate is used.</param>
    /// <returns><see langword="true"/> when every extension follows the contract.</returns>
    private static bool NullReceiversFollowContract((Type? Shell, bool WithDelegate) values)
    {
        var (shell, withDelegate) = values;
        IHostApplicationBuilder? applicationBuilder = null;
        IHostBuilder? hostBuilder = null;
        var expectedShellFailure = ShellFailureOf(shell) ?? typeof(ArgumentNullException);
        return ThrownException.IsExactly<ArgumentNullException>(() => applicationBuilder!.UseMauiLifetime())
            && hostBuilder!.UseMauiLifetime() is null
            && ThrownException.TypeOf(() => _ = withDelegate ? applicationBuilder!.ConfigureMaui(static _ => { }) : applicationBuilder!.ConfigureMaui()) == typeof(ArgumentNullException)
            && ThrownException.TypeOf(() => _ = withDelegate ? hostBuilder!.ConfigureMaui(static _ => { }) : hostBuilder!.ConfigureMaui()) == typeof(ArgumentNullException)
            && ThrownException.TypeOf(() => _ = applicationBuilder!.ConfigureMauiShell(shell!)) == expectedShellFailure
            && hostBuilder!.ConfigureMauiShell(shell!) is null;
    }

    /// <summary>Checks that a delegate which throws leaves nothing registered.</summary>
    /// <param name="calls">How many times to call configure before the throwing call.</param>
    /// <returns><see langword="true"/> when the failing call adds no services.</returns>
    private static bool ThrowingDelegateRegistersNothing(int calls)
    {
        var builder = Host.CreateEmptyApplicationBuilder(new());
        for (var i = 0; i < calls; i++)
        {
            _ = builder.ConfigureMaui(static maui => maui.AddSingletonPage(typeof(ContentPage)));
        }

        var before = builder.Services.Count;
        var thrown = ThrownException.TypeOf(() => builder.ConfigureMaui(static maui => maui.AddSingletonPage(typeof(string))));
        return thrown == typeof(ArgumentException) && builder.Services.Count == before;
    }

    /// <summary>A shell page used to check shell registration.</summary>
    public sealed class PropertyShellPage : ContentPage, IMauiShell;

    /// <summary>One generated call on a builder.</summary>
    /// <param name="Kind">What the step does.</param>
    /// <param name="Pages">The pages a configure step adds.</param>
    /// <param name="Shell">The type a shell step registers.</param>
    private sealed record Step(StepKind Kind, List<Type?> Pages, Type? Shell);

    /// <summary>What the rules say an order of steps should leave.</summary>
    /// <param name="Thrown">The exception type the rules require, if any.</param>
    /// <param name="Registered">Whether the hosting services should be registered.</param>
    /// <param name="Linked">Whether the lifetime should be linked.</param>
    /// <param name="ConfigureCalls">How many configure steps succeeded.</param>
    /// <param name="Pages">The page types registered, in order.</param>
    private sealed record ExpectedRegistration(Type? Thrown, bool Registered, bool Linked, int ConfigureCalls, List<Type> Pages);

    /// <summary>What running an order of steps did.</summary>
    /// <param name="Thrown">The exception type thrown, if any.</param>
    /// <param name="Services">The registered services, if the run got that far.</param>
    /// <param name="Properties">The builder properties.</param>
    /// <param name="ContextActions">The contexts the configure actions received.</param>
    private sealed record RunResult(Type? Thrown, IServiceCollection? Services, IDictionary<object, object> Properties, List<IMauiContext> ContextActions);
}
