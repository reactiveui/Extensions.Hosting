// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Forms;
using CsCheck;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using ReactiveUI.Hosting.Extensions.PropertyChecks;
using ReactiveUI.Hosting.Extensions.WinForms.Internals;

namespace ReactiveUI.Hosting.Extensions.WinForms.Tests;

/// <summary>Property checks for <see cref="HostBuilderWinFormsExtensions"/>.</summary>
public sealed class HostBuilderWinFormsExtensionsTests
{
    /// <summary>The most steps in a generated call order.</summary>
    private const int MaxSteps = 6;

    /// <summary>The weight of the most common calls in a generated order.</summary>
    private const int CommonWeight = 3;

    /// <summary>The weight of the less common calls in a generated order.</summary>
    private const int RareWeight = 2;

    /// <summary>The kinds of call a generated order may hold.</summary>
    private enum StepKind
    {
        /// <summary>A configure call with an optional context action.</summary>
        Configure = 0,

        /// <summary>A configure call that registers a view type.</summary>
        View = 1,

        /// <summary>A configure call that registers a shell type.</summary>
        Shell = 2,

        /// <summary>A lifetime call.</summary>
        Lifetime = 3,
    }

    /// <summary>Gets types that derive from <see cref="Form"/> or not, with and without the shell interface.</summary>
    private static Gen<Type> ViewTypes { get; } = Gen.OneOf(
        typeof(Form),
        typeof(TestForm),
        typeof(TestShell),
        typeof(string),
        typeof(object),
        typeof(IWinFormsShell),
        typeof(Control),
        typeof(Form[]));

    /// <summary>Gets call orders mixing every kind of call, so lifetime calls land before, between and after configures.</summary>
    private static Gen<List<HostStep>> CallOrders { get; } = Gen.Frequency(
        (CommonWeight, Gen.Bool.Select(static visualStyles => new HostStep(StepKind.Configure, typeof(Form), visualStyles))),
        (CommonWeight, ViewTypes.Select(static type => new HostStep(StepKind.View, type, true))),
        (RareWeight, ViewTypes.Select(static type => new HostStep(StepKind.Shell, type, true))),
        (RareWeight, Gen.Const(new HostStep(StepKind.Lifetime, typeof(Form), true)))).List[0, MaxSteps];

    /// <summary>Verifies any call order on an application builder registers the context, thread and hosted service once, keeps the last settings, and validates view and shell types.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ApplicationBuilder_AnyCallOrder_RegistersWhatWasConfigured()
    {
        var samples = await PropertyRun.HoldsAsync(CallOrders, static steps => CallOrderFollowsModel(steps, false));

        await Assert.That(samples).IsGreaterThan(0);
    }

    /// <summary>Verifies any call order on a host builder registers the context, thread and hosted service once, keeps the last settings, and validates view and shell types.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task HostBuilder_AnyCallOrder_RegistersWhatWasConfigured()
    {
        var samples = await PropertyRun.HoldsAsync(CallOrders, static steps => CallOrderFollowsModel(steps, true));

        await Assert.That(samples).IsGreaterThan(0);
    }

    /// <summary>Verifies a missing application builder throws from every overload and a missing host builder gives a missing result.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Extensions_NullReceiver_FollowNullReceiverContract()
    {
        var samples = await PropertyRun.HoldsAsync(ViewTypes, NullReceiversFollowContract);

        await Assert.That(samples).IsGreaterThan(0);
    }

    /// <summary>Verifies the context starts with its defaults and keeps every value assigned to it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Context_AnyAssignments_StartDefaultAndRoundTrip()
    {
        var samples = await PropertyRun.HoldsAsync(
            Gen.Select(Gen.Bool, Gen.Bool, Gen.Bool),
            static values => ContextRoundTrips(values.Item1, values.Item2, values.Item3));

        await Assert.That(samples).IsGreaterThan(0);
    }

    /// <summary>Runs a call order and compares the result with what the rules say should happen.</summary>
    /// <param name="steps">The calls to make, in order.</param>
    /// <param name="useHostBuilder"><see langword="true"/> to use <see cref="IHostBuilder"/>; otherwise <see cref="IHostApplicationBuilder"/>.</param>
    /// <returns><see langword="true"/> when the outcome matches the model.</returns>
    private static bool CallOrderFollowsModel(List<HostStep> steps, bool useHostBuilder)
    {
        var expected = HostModel.Of(steps);
        var (thrown, services) = useHostBuilder ? RunHostBuilder(steps) : RunApplicationBuilder(steps);
        if (thrown != expected.Thrown)
        {
            return false;
        }

        return expected.Thrown is not null || ServicesMatch(services!, expected);
    }

    /// <summary>Applies the steps to a <see cref="IHostApplicationBuilder"/>, stopping at the first failure.</summary>
    /// <param name="steps">The calls to make.</param>
    /// <returns>The thrown exception type and the registered services.</returns>
    private static (Type? Thrown, IServiceCollection? Services) RunApplicationBuilder(List<HostStep> steps)
    {
        var builder = Host.CreateEmptyApplicationBuilder(new());
        var thrown = ThrownException.TypeOf(() =>
        {
            foreach (var step in steps)
            {
                _ = step.Kind switch
                {
                    StepKind.Lifetime => builder.UseWinFormsLifetime(),
                    StepKind.View => builder.ConfigureWinForms(step.Type),
                    StepKind.Shell => builder.ConfigureWinFormsShell(step.Type),
                    _ => builder.ConfigureWinForms(context => context.EnableVisualStyles = step.VisualStyles),
                };
            }
        });

        return (thrown, builder.Services);
    }

    /// <summary>Applies the steps to a <see cref="IHostBuilder"/> and builds it.</summary>
    /// <param name="steps">The calls to make.</param>
    /// <returns>The thrown exception type and the registered services.</returns>
    private static (Type? Thrown, IServiceCollection? Services) RunHostBuilder(List<HostStep> steps)
    {
        IServiceCollection? captured = null;
        var builder = new HostBuilder();
        var thrown = ThrownException.TypeOf(() =>
        {
            foreach (var step in steps)
            {
                _ = step.Kind switch
                {
                    StepKind.Lifetime => builder.UseWinFormsLifetime(),
                    StepKind.View => builder.ConfigureWinForms(step.Type),
                    StepKind.Shell => builder.ConfigureWinFormsShell(step.Type),
                    _ => builder.ConfigureWinForms(context => context.EnableVisualStyles = step.VisualStyles),
                };
            }
        });

        if (thrown is not null)
        {
            return (thrown, null);
        }

        _ = builder.ConfigureServices((_, services) => captured = services);
        return (ThrownException.TypeOf(() => builder.Build().Dispose()), captured);
    }

    /// <summary>Compares the registered services and context with the model.</summary>
    /// <param name="services">The registered services.</param>
    /// <param name="expected">What the model says they should hold.</param>
    /// <returns><see langword="true"/> when they agree.</returns>
    private static bool ServicesMatch(IServiceCollection services, HostModel expected)
    {
        var contexts = Descriptors(services, typeof(IWinFormsContext), null);
        var configured = expected.Configured ? 1 : 0;
        if (contexts.Count != configured
            || Descriptors(services, typeof(IHostedService), typeof(WinFormsHostedService)).Count != configured
            || Descriptors(services, typeof(WinFormsThread), null).Count != configured)
        {
            return false;
        }

        return (contexts.Count == 0 || ContextMatches((IWinFormsContext)contexts[0].ImplementationInstance!, expected))
            && RegistrationsMatch(services, expected);
    }

    /// <summary>Compares the context's settings with the model.</summary>
    /// <param name="context">The registered context.</param>
    /// <param name="expected">The model.</param>
    /// <returns><see langword="true"/> when the lifetime link and visual styles agree.</returns>
    private static bool ContextMatches(IWinFormsContext context, HostModel expected) =>
        context.IsLifetimeLinked == expected.LifetimeLinked && context.EnableVisualStyles == expected.VisualStyles;

    /// <summary>Compares the view and shell registrations with the model.</summary>
    /// <param name="services">The registered services.</param>
    /// <param name="expected">The model.</param>
    /// <returns><see langword="true"/> when every count agrees.</returns>
    private static bool RegistrationsMatch(IServiceCollection services, HostModel expected) =>
        Descriptors(services, typeof(Form), typeof(Form)).Count == expected.Forms
            && Descriptors(services, typeof(TestForm), typeof(TestForm)).Count == expected.TestForms
            && Descriptors(services, typeof(TestShell), typeof(TestShell)).Count == expected.Shells
            && Descriptors(services, typeof(IWinFormsShell), null).Count == expected.Shells;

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

    /// <summary>Checks missing receivers across every overload.</summary>
    /// <param name="type">The view or shell type passed to the overloads.</param>
    /// <returns><see langword="true"/> when application builders throw and host builders return null.</returns>
    private static bool NullReceiversFollowContract(Type type) =>
        NullApplicationBuilderThrows(type) && NullHostBuilderReturnsNull(type);

    /// <summary>Checks every application builder overload throws for a missing receiver.</summary>
    /// <param name="type">The view or shell type passed to the overloads.</param>
    /// <returns><see langword="true"/> when all overloads throw.</returns>
    private static bool NullApplicationBuilderThrows(Type type)
    {
        IHostApplicationBuilder? applicationBuilder = null;
        return ThrownException.IsExactly<ArgumentNullException>(() => applicationBuilder!.ConfigureWinForms())
            && ThrownException.IsExactly<ArgumentNullException>(() => applicationBuilder!.ConfigureWinForms(static _ => { }))
            && ThrownException.IsExactly<ArgumentNullException>(() => applicationBuilder!.ConfigureWinForms(type))
            && ThrownException.IsExactly<ArgumentNullException>(() => applicationBuilder!.ConfigureWinForms(type, static _ => { }))
            && ThrownException.IsExactly<ArgumentNullException>(() => applicationBuilder!.ConfigureWinFormsShell(type))
            && ThrownException.IsExactly<ArgumentNullException>(() => applicationBuilder!.UseWinFormsLifetime());
    }

    /// <summary>Checks every host builder overload returns nothing for a missing receiver.</summary>
    /// <param name="type">The view or shell type passed to the overloads.</param>
    /// <returns><see langword="true"/> when all overloads return null.</returns>
    private static bool NullHostBuilderReturnsNull(Type type)
    {
        IHostBuilder? hostBuilder = null;
        return hostBuilder!.ConfigureWinForms() is null
            && hostBuilder!.ConfigureWinForms(static _ => { }) is null
            && hostBuilder!.ConfigureWinForms(type) is null
            && hostBuilder!.ConfigureWinForms(type, static _ => { }) is null
            && hostBuilder!.ConfigureWinFormsShell(type) is null
            && hostBuilder!.UseWinFormsLifetime() is null;
    }

    /// <summary>Checks the context's defaults and that its properties read back what was written.</summary>
    /// <param name="visualStyles">The visual styles value to assign.</param>
    /// <param name="linked">The lifetime-linked value to assign.</param>
    /// <param name="running">The running value to assign.</param>
    /// <returns><see langword="true"/> when everything reads back.</returns>
    private static bool ContextRoundTrips(bool visualStyles, bool linked, bool running)
    {
        var context = new WinFormsContext();
        var defaults = context.EnableVisualStyles && !context.IsLifetimeLinked && !context.IsRunning && context.Dispatcher is null;
        context.EnableVisualStyles = visualStyles;
        context.IsLifetimeLinked = linked;
        context.IsRunning = running;
        return defaults
            && context.EnableVisualStyles == visualStyles
            && context.IsLifetimeLinked == linked
            && context.IsRunning == running;
    }

    /// <summary>One call in a generated order.</summary>
    /// <param name="Kind">The kind of call.</param>
    /// <param name="Type">The view or shell type of a view or shell call.</param>
    /// <param name="VisualStyles">The visual styles value a configure call sets.</param>
    private readonly record struct HostStep(StepKind Kind, Type Type, bool VisualStyles);

    /// <summary>What the rules say a call order should do.</summary>
    /// <param name="Thrown">The exception type the rules require, if any.</param>
    /// <param name="Configured">Whether any configure call completed.</param>
    /// <param name="LifetimeLinked">Whether a lifetime call ran.</param>
    /// <param name="VisualStyles">The visual styles value of the last configure call.</param>
    /// <param name="Forms">How many plain form registrations were made.</param>
    /// <param name="TestForms">How many test form registrations were made.</param>
    /// <param name="Shells">How many shell registrations were made.</param>
    private sealed record HostModel(Type? Thrown, bool Configured, bool LifetimeLinked, bool VisualStyles, int Forms, int TestForms, int Shells)
    {
        /// <summary>Works out the rules' outcome for a call order.</summary>
        /// <param name="steps">The calls in order.</param>
        /// <returns>The expected outcome.</returns>
        internal static HostModel Of(List<HostStep> steps)
        {
            var model = new HostModel(null, false, false, true, 0, 0, 0);
            foreach (var step in steps)
            {
                var failure = step.Kind is StepKind.Lifetime or StepKind.Configure ? null : FailureOf(step);
                if (failure is not null)
                {
                    return model with { Thrown = failure };
                }

                model = step.Kind switch
                {
                    StepKind.Lifetime => model with { LifetimeLinked = true },
                    StepKind.Configure => model with { Configured = true, VisualStyles = step.VisualStyles },
                    _ => model.WithType(step.Type),
                };
            }

            return model;
        }

        /// <summary>States the exception a view or shell call must throw.</summary>
        /// <param name="step">The view or shell call.</param>
        /// <returns>The exception type, or <see langword="null"/> when the call is allowed.</returns>
        private static Type? FailureOf(HostStep step)
        {
            if (!typeof(Form).IsAssignableFrom(step.Type))
            {
                return typeof(ArgumentException);
            }

            return step.Kind == StepKind.Shell && !typeof(IWinFormsShell).IsAssignableFrom(step.Type) ? typeof(ArgumentException) : null;
        }

        /// <summary>Adds the registration of a view or shell type.</summary>
        /// <param name="type">The registered type.</param>
        /// <returns>The updated model.</returns>
        private HostModel WithType(Type type) => this with
        {
            Configured = true,
            Forms = Forms + (type == typeof(Form) ? 1 : 0),
            TestForms = TestForms + (type == typeof(TestForm) ? 1 : 0),
            Shells = Shells + (type == typeof(TestShell) ? 1 : 0),
        };
    }
}
