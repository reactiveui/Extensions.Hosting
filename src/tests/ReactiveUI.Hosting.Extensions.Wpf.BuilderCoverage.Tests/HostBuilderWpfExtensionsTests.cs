// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows;
using CsCheck;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using ReactiveUI.Hosting.Extensions.PropertyChecks;

namespace ReactiveUI.Hosting.Extensions.Wpf.BuilderCoverage.Tests;

/// <summary>Property checks for <see cref="HostBuilderWpfExtensions"/>.</summary>
public sealed class HostBuilderWpfExtensionsTests
{
    /// <summary>The most steps in a generated call order.</summary>
    private const int MaxSteps = 6;

    /// <summary>The most window types one configure call registers.</summary>
    private const int MaxWindows = 3;

    /// <summary>The window types a configure step may register.</summary>
    private static readonly Gen<Type> WindowTypePool = Gen.OneOf(typeof(Window), typeof(PropertyShellWindow));

    /// <summary>The application type a configure step may register, with <see langword="null"/> for none.</summary>
    private static readonly Gen<Type?> ApplicationTypePool = Gen.OneOf(typeof(Application), typeof(PropertyApplication), null);

    /// <summary>One configure call, with whatever it registers.</summary>
    private static readonly Gen<HostStep> ConfigureStep = Gen.Select(
        WindowTypePool.List[0, MaxWindows],
        ApplicationTypePool,
        static (windows, application) => new HostStep(StepKind.Configure, ShutdownMode.OnLastWindowClose, windows, application));

    /// <summary>One lifetime call with a shutdown mode.</summary>
    private static readonly Gen<HostStep> LifetimeStep = Gen.Enum<ShutdownMode>().Select(static mode => new HostStep(StepKind.Lifetime, mode, [], null));

    /// <summary>One application factory call, for the base or a derived application type.</summary>
    private static readonly Gen<HostStep> FactoryStep = Gen.OneOf(typeof(Application), typeof(PropertyApplication))
        .Select(static application => new HostStep(StepKind.Factory, ShutdownMode.OnLastWindowClose, [], application));

    /// <summary>A call order mixing all three kinds of call, so lifetime calls land before, between and after configures.</summary>
    private static readonly Gen<List<HostStep>> CallOrders = Gen.Frequency((3, ConfigureStep), (2, LifetimeStep), (1, FactoryStep)).List[0, MaxSteps];

    /// <summary>The kind of call in a generated order.</summary>
    private enum StepKind
    {
        /// <summary>A configure call with window and application types.</summary>
        Configure = 0,

        /// <summary>A lifetime call with a shutdown mode.</summary>
        Lifetime = 1,

        /// <summary>A configure-application call with a factory.</summary>
        Factory = 2,
    }

    /// <summary>Verifies any call order on an application builder registers what was configured and links the lifetime only after a configure.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ApplicationBuilder_AnyCallOrder_RegistersWhatWasConfigured()
    {
        var samples = await PropertyRun.HoldsAsync(CallOrders, static steps => CallOrderFollowsModel(steps, false));

        await Assert.That(samples).IsGreaterThan(0);
    }

    /// <summary>Verifies any call order on a host builder registers what was configured and links the lifetime only after a configure.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task HostBuilder_AnyCallOrder_RegistersWhatWasConfigured()
    {
        var samples = await PropertyRun.HoldsAsync(CallOrders, static steps => CallOrderFollowsModel(steps, true));

        await Assert.That(samples).IsGreaterThan(0);
    }

    /// <summary>Verifies every host builder extension throws <see cref="ArgumentNullException"/> for a missing receiver or factory.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Extensions_NullArguments_ThrowArgumentNullException()
    {
        var samples = await PropertyRun.HoldsAsync(Gen.Enum<ShutdownMode>(), NullArgumentsThrow);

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
                    StepKind.Lifetime => builder.UseWpfLifetime(step.Mode),
                    StepKind.Factory => ConfigureFactory(builder, step.Application!),
                    _ => builder.ConfigureWpf(wpf => Apply(step, wpf)),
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
        foreach (var step in steps)
        {
            _ = step.Kind switch
            {
                StepKind.Lifetime => builder.UseWpfLifetime(step.Mode),
                StepKind.Factory => ConfigureFactory(builder, step.Application!),
                _ => builder.ConfigureWpf(wpf => Apply(step, wpf)),
            };
        }

        _ = builder.ConfigureServices((_, services) => captured = services);
        var thrown = ThrownException.TypeOf(() => builder.Build().Dispose());
        return (thrown, captured);
    }

    /// <summary>Registers an application factory for the base or derived application type.</summary>
    /// <param name="builder">The builder to configure.</param>
    /// <param name="application">The application type the factory produces.</param>
    /// <returns>The builder.</returns>
    private static IHostApplicationBuilder ConfigureFactory(IHostApplicationBuilder builder, Type application) =>
        application == typeof(Application)
            ? builder.ConfigureWpfApplication(static _ => (Application)null!)
            : builder.ConfigureWpfApplication(static _ => (PropertyApplication)null!);

    /// <summary>Registers an application factory for the base or derived application type.</summary>
    /// <param name="builder">The builder to configure.</param>
    /// <param name="application">The application type the factory produces.</param>
    /// <returns>The builder.</returns>
    private static IHostBuilder ConfigureFactory(IHostBuilder builder, Type application) =>
        application == typeof(Application)
            ? builder.ConfigureWpfApplication(static _ => (Application)null!)
            : builder.ConfigureWpfApplication(static _ => (PropertyApplication)null!);

    /// <summary>Applies a configure step to the WPF builder it is given.</summary>
    /// <param name="step">The configure step.</param>
    /// <param name="wpf">The builder to configure.</param>
    private static void Apply(HostStep step, IWpfBuilder wpf)
    {
        foreach (var window in step.Windows)
        {
            _ = wpf.UseWindow(window);
        }

        if (step.Application is not null)
        {
            _ = wpf.UseApplication(step.Application);
        }
    }

    /// <summary>Compares the registered services and context with the model.</summary>
    /// <param name="services">The registered services.</param>
    /// <param name="expected">What the model says they should hold.</param>
    /// <returns><see langword="true"/> when they agree.</returns>
    private static bool ServicesMatch(IServiceCollection services, HostModel expected)
    {
        var contexts = Descriptors(services, typeof(IWpfContext), null);
        var configured = expected.Configured ? 1 : 0;
        if (contexts.Count != configured
            || Descriptors(services, typeof(IHostedService), typeof(WpfHostedService)).Count != configured
            || Descriptors(services, typeof(Internals.WpfThread), null).Count != configured)
        {
            return false;
        }

        if (contexts.Count == 1)
        {
            var context = (IWpfContext)contexts[0].ImplementationInstance!;
            if (context.IsLifetimeLinked != expected.LifetimeLinked || context.ShutdownMode != expected.ShutdownMode)
            {
                return false;
            }
        }

        return RegistrationsMatch(services, expected);
    }

    /// <summary>Compares the window, shell and application registrations with the model.</summary>
    /// <param name="services">The registered services.</param>
    /// <param name="expected">The model.</param>
    /// <returns><see langword="true"/> when every count agrees.</returns>
    private static bool RegistrationsMatch(IServiceCollection services, HostModel expected) =>
        Descriptors(services, typeof(Window), typeof(Window)).Count == expected.Windows
        && Descriptors(services, typeof(PropertyShellWindow), typeof(PropertyShellWindow)).Count == expected.ShellWindows
        && Descriptors(services, typeof(IWpfShell), null).Count == expected.ShellWindows
        && Descriptors(services, typeof(Application), typeof(Application)).Count == expected.BaseTypes
        && Descriptors(services, typeof(PropertyApplication), typeof(PropertyApplication)).Count == expected.DerivedTypes
        && Descriptors(services, typeof(PropertyApplication), null).Count == expected.DerivedRegistrations
        && Descriptors(services, typeof(Application), null).Count == expected.ApplicationRegistrations;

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

    /// <summary>Checks every extension rejects a missing receiver, and the factory overloads reject a missing factory.</summary>
    /// <param name="mode">The shutdown mode passed to the lifetime overloads.</param>
    /// <returns><see langword="true"/> when every overload throws <see cref="ArgumentNullException"/>.</returns>
    private static bool NullArgumentsThrow(ShutdownMode mode) =>
        NullHostBuilderThrows(mode) && NullApplicationBuilderThrows(mode) && NullFactoryThrows();

    /// <summary>Checks the <see cref="IHostBuilder"/> overloads reject a missing receiver.</summary>
    /// <param name="mode">The shutdown mode passed to the lifetime overloads.</param>
    /// <returns><see langword="true"/> when every overload throws.</returns>
    private static bool NullHostBuilderThrows(ShutdownMode mode)
    {
        IHostBuilder? builder = null;
        return ThrownException.IsExactly<ArgumentNullException>(() => builder!.ConfigureWpf())
            && ThrownException.IsExactly<ArgumentNullException>(() => builder!.ConfigureWpf(static _ => { }))
            && ThrownException.IsExactly<ArgumentNullException>(() => builder!.ConfigureWpfApplication(static _ => (Application)null!))
            && ThrownException.IsExactly<ArgumentNullException>(() => builder!.UseWpfLifetime())
            && ThrownException.IsExactly<ArgumentNullException>(() => builder!.UseWpfLifetime(mode));
    }

    /// <summary>Checks the <see cref="IHostApplicationBuilder"/> overloads reject a missing receiver.</summary>
    /// <param name="mode">The shutdown mode passed to the lifetime overloads.</param>
    /// <returns><see langword="true"/> when every overload throws.</returns>
    private static bool NullApplicationBuilderThrows(ShutdownMode mode)
    {
        IHostApplicationBuilder? builder = null;
        return ThrownException.IsExactly<ArgumentNullException>(() => builder!.ConfigureWpf())
            && ThrownException.IsExactly<ArgumentNullException>(() => builder!.ConfigureWpf(static _ => { }))
            && ThrownException.IsExactly<ArgumentNullException>(() => builder!.ConfigureWpfApplication(static _ => (Application)null!))
            && ThrownException.IsExactly<ArgumentNullException>(() => builder!.UseWpfLifetime())
            && ThrownException.IsExactly<ArgumentNullException>(() => builder!.UseWpfLifetime(mode));
    }

    /// <summary>Checks the factory overloads reject a missing factory.</summary>
    /// <returns><see langword="true"/> when both overloads throw.</returns>
    private static bool NullFactoryThrows()
    {
        var applicationBuilder = Host.CreateEmptyApplicationBuilder(new());
        var hostBuilder = new HostBuilder();
        return ThrownException.IsExactly<ArgumentNullException>(() => applicationBuilder.ConfigureWpfApplication((Func<IServiceProvider, Application>)null!))
            && ThrownException.IsExactly<ArgumentNullException>(() => hostBuilder.ConfigureWpfApplication((Func<IServiceProvider, Application>)null!));
    }

    /// <summary>One call in a generated order.</summary>
    /// <param name="Kind">The kind of call.</param>
    /// <param name="Mode">The shutdown mode of a lifetime call.</param>
    /// <param name="Windows">The window types a configure call registers.</param>
    /// <param name="Application">The application type a configure or factory call registers, if any.</param>
    private readonly record struct HostStep(StepKind Kind, ShutdownMode Mode, List<Type> Windows, Type? Application);

    /// <summary>What the rules say a call order should do.</summary>
    /// <param name="Thrown">The exception type the rules require, if any.</param>
    /// <param name="Configured">Whether any configure or factory call ran.</param>
    /// <param name="LifetimeLinked">Whether a lifetime call ran.</param>
    /// <param name="ShutdownMode">The shutdown mode of the last lifetime call.</param>
    /// <param name="Windows">How many plain windows were registered.</param>
    /// <param name="ShellWindows">How many shell windows were registered.</param>
    /// <param name="BaseTypes">How many base application type registrations were made.</param>
    /// <param name="DerivedTypes">How many derived application type registrations were made.</param>
    /// <param name="BaseFactories">How many base application factories were registered.</param>
    /// <param name="DerivedFactories">How many derived application factories were registered.</param>
    private sealed record HostModel(
        Type? Thrown,
        bool Configured,
        bool LifetimeLinked,
        ShutdownMode ShutdownMode,
        int Windows,
        int ShellWindows,
        int BaseTypes,
        int DerivedTypes,
        int BaseFactories,
        int DerivedFactories)
    {
        /// <summary>Gets how many descriptors have the derived application as their service type.</summary>
        internal int DerivedRegistrations => DerivedTypes + DerivedFactories;

        /// <summary>Gets how many descriptors have the base application as their service type.</summary>
        internal int ApplicationRegistrations => BaseTypes + DerivedTypes + BaseFactories + DerivedFactories;

        /// <summary>Works out the rules' outcome for a call order.</summary>
        /// <param name="steps">The calls in order.</param>
        /// <returns>The expected outcome.</returns>
        internal static HostModel Of(List<HostStep> steps)
        {
            var model = new HostModel(null, false, false, ShutdownMode.OnLastWindowClose, 0, 0, 0, 0, 0, 0);
            foreach (var step in steps)
            {
                if (step.Kind == StepKind.Lifetime && !model.Configured)
                {
                    return model with { Thrown = typeof(NotSupportedException) };
                }

                model = step.Kind switch
                {
                    StepKind.Lifetime => model with { LifetimeLinked = true, ShutdownMode = step.Mode },
                    StepKind.Factory => model.WithFactory(step),
                    _ => model.WithConfigure(step),
                };
            }

            return model;
        }

        /// <summary>Adds what a configure call registers.</summary>
        /// <param name="step">The configure call.</param>
        /// <returns>The updated model.</returns>
        private HostModel WithConfigure(HostStep step)
        {
            var shells = 0;
            foreach (var window in step.Windows)
            {
                shells += window == typeof(PropertyShellWindow) ? 1 : 0;
            }

            return this with
            {
                Configured = true,
                Windows = Windows + step.Windows.Count - shells,
                ShellWindows = ShellWindows + shells,
                BaseTypes = BaseTypes + (step.Application == typeof(Application) ? 1 : 0),
                DerivedTypes = DerivedTypes + (step.Application == typeof(PropertyApplication) ? 1 : 0),
            };
        }

        /// <summary>Adds what an application factory call registers.</summary>
        /// <param name="step">The factory call.</param>
        /// <returns>The updated model.</returns>
        private HostModel WithFactory(HostStep step) => this with
        {
            Configured = true,
            BaseFactories = BaseFactories + (step.Application == typeof(Application) ? 1 : 0),
            DerivedFactories = DerivedFactories + (step.Application == typeof(PropertyApplication) ? 1 : 0),
        };
    }
}
