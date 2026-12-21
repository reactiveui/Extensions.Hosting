// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Avalonia;
using Avalonia.Controls;
using CsCheck;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using ReactiveUI.Hosting.Extensions.PropertyChecks;

namespace ReactiveUI.Hosting.Extensions.Avalonia.Tests;

/// <summary>Property checks for the Avalonia host builder extensions.</summary>
public sealed partial class AvaloniaHostingExtensionsTests
{
    /// <summary>The most steps in a generated call order.</summary>
    private const int MaxSteps = 6;

    /// <summary>The window types a configure step may register.</summary>
    private static readonly Gen<Type> WindowTypePool = Gen.OneOf(typeof(Window), typeof(TestShellWindow));

    /// <summary>The application type a configure step may register, with <see langword="null"/> for none.</summary>
    private static readonly Gen<Type?> ApplicationTypePool = Gen.OneOf(typeof(Application), typeof(TestApplication), null);

    /// <summary>One configure call, with whatever it registers.</summary>
    private static readonly Gen<HostStep> ConfigureStep = Gen.Select(
        WindowTypePool.List[0, 3],
        ApplicationTypePool,
        static (windows, application) => new HostStep(false, ShutdownMode.OnLastWindowClose, windows, application));

    /// <summary>One lifetime call with a shutdown mode.</summary>
    private static readonly Gen<HostStep> LifetimeStep = Gen.Enum<ShutdownMode>().Select(static mode => new HostStep(true, mode, [], null));

    /// <summary>A call order mixing configure and lifetime calls, so lifetime calls land before, between and after configures.</summary>
    private static readonly Gen<List<HostStep>> CallOrders = Gen.Frequency((3, ConfigureStep), (2, LifetimeStep)).List[0, MaxSteps];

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

    /// <summary>Verifies every host builder extension throws <see cref="ArgumentNullException"/> for a missing receiver.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Extensions_NullReceiver_ThrowArgumentNullException()
    {
        var samples = await PropertyRun.HoldsAsync(Gen.Enum<ShutdownMode>(), NullReceiversThrow, threads: 1);

        await Assert.That(samples).IsGreaterThan(0);
    }

    /// <summary>Runs a call order and compares the result with what the rules say should happen.</summary>
    /// <param name="steps">The calls to make, in order.</param>
    /// <param name="useHostBuilder"><see langword="true"/> to use <see cref="IHostBuilder"/>; otherwise <see cref="IHostApplicationBuilder"/>.</param>
    /// <returns><see langword="true"/> when the outcome matches the model.</returns>
    private static bool CallOrderFollowsModel(List<HostStep> steps, bool useHostBuilder)
    {
        var expected = HostModel.Of(steps);
        var observed = useHostBuilder ? RunHostBuilder(steps) : RunApplicationBuilder(steps);
        if (observed.Thrown != expected.Thrown)
        {
            return false;
        }

        return expected.Thrown is not null || ServicesMatch(observed, expected);
    }

    /// <summary>Applies the steps to a <see cref="IHostApplicationBuilder"/>.</summary>
    /// <param name="steps">The calls to make.</param>
    /// <returns>What the builder ended up with.</returns>
    private static HostOutcome RunApplicationBuilder(List<HostStep> steps)
    {
        var builder = Host.CreateEmptyApplicationBuilder(new());
        var thrown = ThrownException.TypeOf(() =>
        {
            foreach (var step in steps)
            {
                _ = step.IsLifetime
                    ? builder.UseAvaloniaLifetime(step.Mode)
                    : builder.ConfigureAvalonia(avalonia => Apply(step, avalonia));
            }
        });

        return new(thrown, builder.Services);
    }

    /// <summary>Applies the steps to a <see cref="IHostBuilder"/> and builds it.</summary>
    /// <param name="steps">The calls to make.</param>
    /// <returns>What the builder ended up with.</returns>
    private static HostOutcome RunHostBuilder(List<HostStep> steps)
    {
        IServiceCollection? captured = null;
        var builder = new HostBuilder();
        foreach (var step in steps)
        {
            _ = step.IsLifetime
                ? builder.UseAvaloniaLifetime(step.Mode)
                : builder.ConfigureAvalonia(avalonia => Apply(step, avalonia));
        }

        _ = builder.ConfigureServices((_, services) => captured = services);
        var thrown = ThrownException.TypeOf(() => builder.Build().Dispose());
        return new(thrown, captured);
    }

    /// <summary>Applies a configure step to the Avalonia builder it is given.</summary>
    /// <param name="step">The configure step.</param>
    /// <param name="avalonia">The builder to configure.</param>
    private static void Apply(HostStep step, IAvaloniaBuilder avalonia)
    {
        foreach (var window in step.Windows)
        {
            _ = avalonia.UseWindow(window);
        }

        if (step.Application is not null)
        {
            _ = avalonia.UseApplication(step.Application);
        }
    }

    /// <summary>Compares the registered services and context with the model.</summary>
    /// <param name="observed">What the builder ended up with.</param>
    /// <param name="expected">What the model says it should hold.</param>
    /// <returns><see langword="true"/> when they agree.</returns>
    private static bool ServicesMatch(HostOutcome observed, HostModel expected)
    {
        var services = observed.Services!;
        var contexts = Descriptors(services, typeof(IAvaloniaContext), null);
        if (contexts.Count != (expected.Configured ? 1 : 0))
        {
            return false;
        }

        if (Descriptors(services, typeof(IHostedService), typeof(AvaloniaHostedService)).Count != contexts.Count)
        {
            return false;
        }

        if (contexts.Count == 1 && !ContextMatches((IAvaloniaContext)contexts[0].ImplementationInstance!, expected))
        {
            return false;
        }

        return RegistrationsMatch(services, expected);
    }

    /// <summary>Compares the lifetime state of a context with the model.</summary>
    /// <param name="context">The registered context.</param>
    /// <param name="expected">The model.</param>
    /// <returns><see langword="true"/> when the lifetime link and shutdown mode agree.</returns>
    private static bool ContextMatches(IAvaloniaContext context, HostModel expected) =>
        context.IsLifetimeLinked == expected.LifetimeLinked && context.ShutdownMode == expected.ShutdownMode;

    /// <summary>Compares the window, shell and application registrations with the model.</summary>
    /// <param name="services">The registered services.</param>
    /// <param name="expected">The model.</param>
    /// <returns><see langword="true"/> when every count agrees.</returns>
    private static bool RegistrationsMatch(IServiceCollection services, HostModel expected) =>
        Descriptors(services, typeof(Window), typeof(Window)).Count == expected.Windows
        && Descriptors(services, typeof(TestShellWindow), typeof(TestShellWindow)).Count == expected.ShellWindows
        && Descriptors(services, typeof(IAvaloniaShell), null).Count == expected.ShellWindows
        && Descriptors(services, typeof(TestApplication), typeof(TestApplication)).Count == expected.DerivedApplications
        && Descriptors(services, typeof(Application), typeof(Application)).Count == expected.BaseApplications
        && Descriptors(services, typeof(Application), null).Count == expected.BaseApplications + expected.DerivedApplications;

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

    /// <summary>Checks all eight host builder extensions reject a missing receiver.</summary>
    /// <param name="mode">The shutdown mode passed to the lifetime overloads.</param>
    /// <returns><see langword="true"/> when every overload throws <see cref="ArgumentNullException"/>.</returns>
    private static bool NullReceiversThrow(ShutdownMode mode)
    {
        IHostBuilder? hostBuilder = null;
        IHostApplicationBuilder? applicationBuilder = null;
        return ThrownException.IsExactly<ArgumentNullException>(() => hostBuilder!.ConfigureAvalonia())
            && ThrownException.IsExactly<ArgumentNullException>(() => hostBuilder!.ConfigureAvalonia(static _ => { }))
            && ThrownException.IsExactly<ArgumentNullException>(() => hostBuilder!.UseAvaloniaLifetime())
            && ThrownException.IsExactly<ArgumentNullException>(() => hostBuilder!.UseAvaloniaLifetime(mode))
            && ThrownException.IsExactly<ArgumentNullException>(() => applicationBuilder!.ConfigureAvalonia())
            && ThrownException.IsExactly<ArgumentNullException>(() => applicationBuilder!.ConfigureAvalonia(static _ => { }))
            && ThrownException.IsExactly<ArgumentNullException>(() => applicationBuilder!.UseAvaloniaLifetime())
            && ThrownException.IsExactly<ArgumentNullException>(() => applicationBuilder!.UseAvaloniaLifetime(mode));
    }

    /// <summary>One call in a generated order.</summary>
    /// <param name="IsLifetime"><see langword="true"/> for a lifetime call; otherwise a configure call.</param>
    /// <param name="Mode">The shutdown mode of a lifetime call.</param>
    /// <param name="Windows">The window types a configure call registers.</param>
    /// <param name="Application">The application type a configure call registers, if any.</param>
    private readonly record struct HostStep(bool IsLifetime, ShutdownMode Mode, List<Type> Windows, Type? Application);

    /// <summary>What a builder ended up with after the calls.</summary>
    /// <param name="Thrown">The exception type thrown, if any.</param>
    /// <param name="Services">The registered services.</param>
    private readonly record struct HostOutcome(Type? Thrown, IServiceCollection? Services);

    /// <summary>What the rules say a call order should do.</summary>
    /// <param name="Thrown">The exception type the rules require, if any.</param>
    /// <param name="Configured">Whether any configure call ran.</param>
    /// <param name="LifetimeLinked">Whether a lifetime call ran.</param>
    /// <param name="ShutdownMode">The shutdown mode of the last lifetime call.</param>
    /// <param name="Windows">How many plain windows were registered.</param>
    /// <param name="ShellWindows">How many shell windows were registered.</param>
    /// <param name="BaseApplications">How many plain application registrations were made.</param>
    /// <param name="DerivedApplications">How many derived application registrations were made.</param>
    private sealed record HostModel(Type? Thrown, bool Configured, bool LifetimeLinked, ShutdownMode ShutdownMode, int Windows, int ShellWindows, int BaseApplications, int DerivedApplications)
    {
        /// <summary>Works out the rules' outcome for a call order.</summary>
        /// <param name="steps">The calls in order.</param>
        /// <returns>The expected outcome.</returns>
        internal static HostModel Of(List<HostStep> steps)
        {
            var model = new HostModel(null, false, false, ShutdownMode.OnLastWindowClose, 0, 0, 0, 0);
            foreach (var step in steps)
            {
                if (step.IsLifetime && !model.Configured)
                {
                    return model with { Thrown = typeof(NotSupportedException) };
                }

                model = step.IsLifetime ? model with { LifetimeLinked = true, ShutdownMode = step.Mode } : model.WithConfigure(step);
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
                shells += window == typeof(TestShellWindow) ? 1 : 0;
            }

            return this with
            {
                Configured = true,
                Windows = Windows + step.Windows.Count - shells,
                ShellWindows = ShellWindows + shells,
                BaseApplications = BaseApplications + (step.Application == typeof(Application) ? 1 : 0),
                DerivedApplications = DerivedApplications + (step.Application == typeof(TestApplication) ? 1 : 0),
            };
        }
    }
}
