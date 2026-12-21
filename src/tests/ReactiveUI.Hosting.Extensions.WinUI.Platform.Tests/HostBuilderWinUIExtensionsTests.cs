// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.UI.Xaml;
using ReactiveUI.Hosting.Extensions.PropertyChecks;
using ReactiveUI.Hosting.Extensions.WinUI.Internals;

namespace ReactiveUI.Hosting.Extensions.WinUI.Platform.Tests;

/// <summary>Property checks for <see cref="HostBuilderWinUIExtensions"/> and <see cref="WinUIContext"/>.</summary>
public sealed class HostBuilderWinUIExtensionsTests
{
    /// <summary>The most calls in a generated order.</summary>
    private const int MaxCalls = 5;

    /// <summary>Gets application types that derive from <see cref="Application"/>, plus types that do not, and a missing type.</summary>
    private static Gen<Type?> ApplicationCandidates { get; } = Gen.OneOf(
        typeof(Application),
        typeof(WinUIHostingRegistrationTests.TestWinUIApplication),
        typeof(Window),
        typeof(string),
        typeof(object),
        typeof(Application[]),
        null);

    /// <summary>Gets window types that derive from <see cref="Window"/>, plus types that do not, and a missing type.</summary>
    private static Gen<Type?> WindowCandidates { get; } = Gen.OneOf(
        typeof(Window),
        typeof(WinUIHostingRegistrationTests.TestWinUIWindow),
        typeof(Application),
        typeof(string),
        typeof(object),
        typeof(Window[]),
        null);

    /// <summary>Gets orders of application and window type pairs.</summary>
    private static Gen<List<(Type? Application, Type? Window)>> CallOrders { get; } = Gen.Select(ApplicationCandidates, WindowCandidates).List[0, MaxCalls];

    /// <summary>Verifies any order of calls on an application builder validates its types, registers the services once, and keeps the last window type.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ApplicationBuilder_AnyCallOrder_ValidatesAndRegisters()
    {
        var samples = await PropertyRun.HoldsAsync(CallOrders, static calls => CallOrderFollowsModel(calls, false));

        await Assert.That(samples).IsGreaterThan(0);
    }

    /// <summary>Verifies any order of calls on a host builder validates its types, registers the services once, and keeps the last window type.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task HostBuilder_AnyCallOrder_ValidatesAndRegisters()
    {
        var samples = await PropertyRun.HoldsAsync(CallOrders, static calls => CallOrderFollowsModel(calls, true));

        await Assert.That(samples).IsGreaterThan(0);
    }

    /// <summary>Verifies a missing application builder throws and a missing host builder gives a missing result, whatever the types.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Extensions_NullReceiver_FollowNullReceiverContract()
    {
        var samples = await PropertyRun.HoldsAsync(Gen.Select(ApplicationCandidates, WindowCandidates), static pair => NullReceiversFollowContract(pair.Item1, pair.Item2));

        await Assert.That(samples).IsGreaterThan(0);
    }

    /// <summary>Verifies the context starts empty and keeps every value assigned to it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Context_AnyAssignments_StartEmptyAndRoundTrip()
    {
        var samples = await PropertyRun.HoldsAsync(Gen.Select(WindowCandidates, Gen.Bool, Gen.Bool), static values => ContextRoundTrips(values.Item1, values.Item2, values.Item3));

        await Assert.That(samples).IsGreaterThan(0);
    }

    /// <summary>Runs a call order and compares the result with the rules.</summary>
    /// <param name="calls">The type pairs to configure, in order.</param>
    /// <param name="useHostBuilder"><see langword="true"/> to use <see cref="IHostBuilder"/>; otherwise <see cref="IHostApplicationBuilder"/>.</param>
    /// <returns><see langword="true"/> when the outcome matches the rules.</returns>
    private static bool CallOrderFollowsModel(List<(Type? Application, Type? Window)> calls, bool useHostBuilder)
    {
        var expected = ExpectedOutcome(calls);
        var (thrown, services) = useHostBuilder ? RunHostBuilder(calls) : RunApplicationBuilder(calls);
        return thrown == expected.Thrown && (expected.Thrown is not null || ServicesMatch(services!, expected));
    }

    /// <summary>Applies the calls to an application builder, stopping at the first failure.</summary>
    /// <param name="calls">The type pairs to configure.</param>
    /// <returns>The thrown exception type and the registered services.</returns>
    private static (Type? Thrown, IServiceCollection? Services) RunApplicationBuilder(List<(Type? Application, Type? Window)> calls)
    {
        var builder = Host.CreateEmptyApplicationBuilder(new());
        var thrown = ThrownException.TypeOf(() =>
        {
            foreach (var (application, window) in calls)
            {
                _ = builder.ConfigureWinUI(application!, window!);
            }
        });

        return (thrown, builder.Services);
    }

    /// <summary>Applies the calls to a host builder and builds it.</summary>
    /// <param name="calls">The type pairs to configure.</param>
    /// <returns>The thrown exception type and the registered services.</returns>
    private static (Type? Thrown, IServiceCollection? Services) RunHostBuilder(List<(Type? Application, Type? Window)> calls)
    {
        IServiceCollection? captured = null;
        var builder = new HostBuilder();
        var thrown = ThrownException.TypeOf(() =>
        {
            foreach (var (application, window) in calls)
            {
                _ = builder.ConfigureWinUI(application!, window!);
            }
        });

        if (thrown is not null)
        {
            return (thrown, null);
        }

        _ = builder.ConfigureServices((_, services) => captured = services);
        return (ThrownException.TypeOf(() => builder.Build().Dispose()), captured);
    }

    /// <summary>Works out what the rules say a call order should do.</summary>
    /// <param name="calls">The type pairs, in order.</param>
    /// <returns>The expected outcome.</returns>
    private static ExpectedRegistration ExpectedOutcome(List<(Type? Application, Type? Window)> calls)
    {
        var outcome = new ExpectedRegistration(null, 0, null, 0, 0);
        foreach (var (application, window) in calls)
        {
            var failure = FailureOf(application, typeof(Application)) ?? FailureOf(window, typeof(Window));
            if (failure is not null)
            {
                return outcome with { Thrown = failure };
            }

            outcome = outcome with
            {
                Calls = outcome.Calls + 1,
                LastWindow = window,
                BaseApplications = outcome.BaseApplications + (application == typeof(Application) ? 1 : 0),
                DerivedApplications = outcome.DerivedApplications + (application == typeof(Application) ? 0 : 1),
            };
        }

        return outcome;
    }

    /// <summary>States the exception a type argument must throw.</summary>
    /// <param name="candidate">The type argument.</param>
    /// <param name="requiredBase">The base type it must derive from.</param>
    /// <returns>The exception type, or <see langword="null"/> when the type is accepted.</returns>
    private static Type? FailureOf(Type? candidate, Type requiredBase)
    {
        if (candidate is null)
        {
            return typeof(ArgumentNullException);
        }

        return requiredBase.IsAssignableFrom(candidate) ? null : typeof(ArgumentException);
    }

    /// <summary>Compares the registered services and context with the expected outcome.</summary>
    /// <param name="services">The registered services.</param>
    /// <param name="expected">The expected outcome.</param>
    /// <returns><see langword="true"/> when they agree.</returns>
    private static bool ServicesMatch(IServiceCollection services, ExpectedRegistration expected)
    {
        var contexts = Descriptors(services, typeof(IWinUIContext), null);
        var configured = expected.Calls > 0 ? 1 : 0;
        if (contexts.Count != configured
            || Descriptors(services, typeof(WinUIThread), null).Count != configured
            || Descriptors(services, typeof(IHostedService), null).Count != configured)
        {
            return false;
        }

        if (contexts.Count == 1)
        {
            var context = (IWinUIContext)contexts[0].ImplementationInstance!;
            if (!context.IsLifetimeLinked || context.AppWindowType != expected.LastWindow)
            {
                return false;
            }
        }

        return Descriptors(services, typeof(Application), typeof(Application)).Count == expected.BaseApplications
            && Descriptors(services, typeof(WinUIHostingRegistrationTests.TestWinUIApplication), typeof(WinUIHostingRegistrationTests.TestWinUIApplication)).Count == expected.DerivedApplications
            && Descriptors(services, typeof(Application), null).Count == expected.BaseApplications + expected.DerivedApplications;
    }

    /// <summary>Lists the descriptors for a service type and, optionally, an implementation type.</summary>
    /// <param name="services">The registered services.</param>
    /// <param name="serviceType">The service type to find.</param>
    /// <param name="implementationType">The implementation type to require, or <see langword="null"/> for any.</param>
    /// <returns>The matching descriptors.</returns>
    private static List<ServiceDescriptor> Descriptors(IServiceCollection services, Type serviceType, Type? implementationType)
    {
        var found = new List<ServiceDescriptor>();
        foreach (var descriptor in services)
        {
            if (descriptor.ServiceType == serviceType && (implementationType is null || descriptor.ImplementationType == implementationType))
            {
                found.Add(descriptor);
            }
        }

        return found;
    }

    /// <summary>Checks missing receivers.</summary>
    /// <param name="application">The application type passed to the extension.</param>
    /// <param name="window">The window type passed to the extension.</param>
    /// <returns><see langword="true"/> when the application builder throws and the host builder returns null.</returns>
    private static bool NullReceiversFollowContract(Type? application, Type? window)
    {
        IHostApplicationBuilder? applicationBuilder = null;
        IHostBuilder? hostBuilder = null;
        return ThrownException.IsExactly<ArgumentNullException>(() => applicationBuilder!.ConfigureWinUI(application!, window!))
            && hostBuilder!.ConfigureWinUI(application!, window!) is null;
    }

    /// <summary>Checks the context's defaults and that its properties read back what was written.</summary>
    /// <param name="window">The window type to assign.</param>
    /// <param name="linked">The lifetime-linked value to assign.</param>
    /// <param name="running">The running value to assign.</param>
    /// <returns><see langword="true"/> when everything reads back.</returns>
    private static bool ContextRoundTrips(Type? window, bool linked, bool running)
    {
        var context = new WinUIContext();
        var defaults = context.AppWindowType is null
            && context.AppWindow is null
            && context.Dispatcher is null
            && context.WinUIApplication is null
            && !context.IsLifetimeLinked
            && !context.IsRunning;
        context.AppWindowType = window;
        context.IsLifetimeLinked = linked;
        context.IsRunning = running;
        return defaults && context.AppWindowType == window && context.IsLifetimeLinked == linked && context.IsRunning == running;
    }

    /// <summary>What the rules say a call order should leave.</summary>
    /// <param name="Thrown">The exception type the rules require, if any.</param>
    /// <param name="Calls">How many calls succeeded.</param>
    /// <param name="LastWindow">The window type of the last successful call.</param>
    /// <param name="BaseApplications">How many base application registrations were made.</param>
    /// <param name="DerivedApplications">How many derived application registrations were made.</param>
    private sealed record ExpectedRegistration(Type? Thrown, int Calls, Type? LastWindow, int BaseApplications, int DerivedApplications);
}
