// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Threading;
using CsCheck;
using HyperPresentation.Controls.Hosting;
using HyperPresentation.Windowing.Windows;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using ReactiveUI.Hosting.Extensions.HyperPresentation.Internals;
using ReactiveUI.Hosting.Extensions.PropertyChecks;

namespace ReactiveUI.Hosting.Extensions.HyperPresentation.Tests;

/// <summary>Property checks for <see cref="HostBuilderHyperPresentationExtensions"/>.</summary>
public sealed partial class HostBuilderHyperPresentationExtensionsTests
{
    /// <summary>The most calls in a generated order.</summary>
    private const int MaxCalls = 6;

    /// <summary>The most window services in a generated run.</summary>
    private const int MaxServices = 4;

    /// <summary>The largest window width or height.</summary>
    private const int MaxSide = 4000;

    /// <summary>The argument index for a missing window opener.</summary>
    private const int MissingOpener = 1;

    /// <summary>The argument index for a missing options delegate.</summary>
    private const int MissingOptions = 2;

    /// <summary>The number of hosts started by the running property.</summary>
    private const int RunIterations = 40;

    /// <summary>A call order of configure (<see langword="true"/>) and lifetime (<see langword="false"/>) calls.</summary>
    private static readonly Gen<List<bool>> CallOrders = Gen.Bool.List[0, MaxCalls];

    /// <summary>Verifies any call order on an application builder configures once, links the lifetime only after a configure, and otherwise throws.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ApplicationBuilder_AnyCallOrder_FollowsRegistrationRules()
    {
        var samples = await PropertyRun.HoldsAsync(CallOrders, static calls => CallOrderFollowsRules(calls, false));

        await Assert.That(samples).IsGreaterThan(0);
    }

    /// <summary>Verifies any call order on a host builder configures once, links the lifetime only after a configure, and otherwise throws when built.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task HostBuilder_AnyCallOrder_FollowsRegistrationRules()
    {
        var samples = await PropertyRun.HoldsAsync(CallOrders, static calls => CallOrderFollowsRules(calls, true));

        await Assert.That(samples).IsGreaterThan(0);
    }

    /// <summary>Verifies every extension rejects a missing receiver, opener or options delegate.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Extensions_AnyMissingArgument_ThrowArgumentNullException()
    {
        var samples = await PropertyRun.HoldsAsync(Gen.Int[0, MissingOptions], MissingArgumentThrows);

        await Assert.That(samples).IsGreaterThan(0);
    }

    /// <summary>Verifies a started host runs every window service once, in order, on the starting thread, shows a titled window, and ends with the window disposed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Host_AnyServicesAndTitle_RunsWindowOncePerService()
    {
        var samples = await PropertyRun.HoldsAsync(
            Gen.Select(Gen.Int[0, MaxServices], Gen.String, Gen.Int[1, MaxSide], Gen.Int[1, MaxSide], Gen.Bool, Gen.Bool),
            static values => HostRunsWindowAsync(new(values.Item1, values.Item2, values.Item3, values.Item4, values.Item5, values.Item6)),
            threads: 2,
            iterations: RunIterations);

        await Assert.That(samples).IsGreaterThan(0);
    }

    /// <summary>Applies the calls to a builder and compares the outcome with the rules.</summary>
    /// <param name="calls">The calls in order: <see langword="true"/> configures, <see langword="false"/> links the lifetime.</param>
    /// <param name="useHostBuilder"><see langword="true"/> to use <see cref="IHostBuilder"/>; otherwise <see cref="IHostApplicationBuilder"/>.</param>
    /// <returns><see langword="true"/> when the outcome matches the rules.</returns>
    private static bool CallOrderFollowsRules(List<bool> calls, bool useHostBuilder)
    {
        var expectedThrown = ExpectedFailure(calls);
        var (thrown, services) = useHostBuilder ? RunHostBuilder(calls) : RunApplicationBuilder(calls);
        if (thrown != expectedThrown)
        {
            return false;
        }

        return expectedThrown is not null || RegistrationMatches(services!, calls);
    }

    /// <summary>States the exception the rules require for a call order.</summary>
    /// <param name="calls">The calls in order.</param>
    /// <returns>The first failure's exception type, or <see langword="null"/> when every call is allowed.</returns>
    private static Type? ExpectedFailure(List<bool> calls)
    {
        var configured = false;
        foreach (var configure in calls)
        {
            if (configure && configured)
            {
                return typeof(InvalidOperationException);
            }

            if (!configure && !configured)
            {
                return typeof(NotSupportedException);
            }

            configured |= configure;
        }

        return null;
    }

    /// <summary>Applies the calls to an application builder, stopping at the first failure.</summary>
    /// <param name="calls">The calls in order.</param>
    /// <returns>The thrown exception type and the registered services.</returns>
    private static (Type? Thrown, IServiceCollection? Services) RunApplicationBuilder(List<bool> calls)
    {
        var builder = Host.CreateEmptyApplicationBuilder(new());
        var thrown = ThrownException.TypeOf(() =>
        {
            foreach (var configure in calls)
            {
                _ = configure
                    ? builder.ConfigureHyperPresentation(OpenNothing, WindowOptions)
                    : builder.UseHyperPresentationLifetime();
            }
        });

        return (thrown, builder.Services);
    }

    /// <summary>Applies the calls to a host builder and builds it.</summary>
    /// <param name="calls">The calls in order.</param>
    /// <returns>The thrown exception type and the registered services.</returns>
    private static (Type? Thrown, IServiceCollection? Services) RunHostBuilder(List<bool> calls)
    {
        IServiceCollection? captured = null;
        var builder = new HostBuilder();
        foreach (var configure in calls)
        {
            _ = configure
                ? builder.ConfigureHyperPresentation(OpenNothing, WindowOptions)
                : builder.UseHyperPresentationLifetime();
        }

        _ = builder.ConfigureServices((_, services) => captured = services);
        var thrown = ThrownException.TypeOf(() => builder.Build().Dispose());
        return (thrown, captured);
    }

    /// <summary>Compares the registered services with what a successful call order must leave.</summary>
    /// <param name="services">The registered services.</param>
    /// <param name="calls">The calls that were made.</param>
    /// <returns><see langword="true"/> when the registrations match.</returns>
    private static bool RegistrationMatches(IServiceCollection services, List<bool> calls)
    {
        var configured = calls.Count > 0;
        var expected = configured ? 1 : 0;
        var linked = calls.Count > 1;
        var contexts = Count(services, typeof(IHyperPresentationContext));
        if (contexts != expected
            || Count(services, typeof(HyperPresentationContext)) != expected
            || Count(services, typeof(HyperPresentationWindowSetup)) != expected
            || Count(services, typeof(HyperPresentationThread)) != expected
            || Count(services, typeof(IHostedService)) != expected)
        {
            return false;
        }

        return !configured || ((HyperPresentationContext)FindInstance(services, typeof(HyperPresentationContext))).IsLifetimeLinked == linked;
    }

    /// <summary>Counts the descriptors for a service type.</summary>
    /// <param name="services">The registered services.</param>
    /// <param name="serviceType">The service type.</param>
    /// <returns>The number of descriptors.</returns>
    private static int Count(IServiceCollection services, Type serviceType)
    {
        var count = 0;
        foreach (var descriptor in services)
        {
            count += descriptor.ServiceType == serviceType ? 1 : 0;
        }

        return count;
    }

    /// <summary>Finds the instance registered for a service type.</summary>
    /// <param name="services">The registered services.</param>
    /// <param name="serviceType">The service type.</param>
    /// <returns>The registered instance.</returns>
    /// <exception cref="InvalidOperationException">The service is not registered.</exception>
    private static object FindInstance(IServiceCollection services, Type serviceType)
    {
        foreach (var descriptor in services)
        {
            if (descriptor.ServiceType == serviceType)
            {
                return descriptor.ImplementationInstance!;
            }
        }

        throw new InvalidOperationException("The service is not registered.");
    }

    /// <summary>Checks that every extension rejects the one missing argument.</summary>
    /// <param name="missing">Zero for a missing receiver, one for a missing opener, two for missing options.</param>
    /// <returns><see langword="true"/> when all four configure and lifetime extensions behave.</returns>
    private static bool MissingArgumentThrows(int missing)
    {
        IHostBuilder? hostBuilder = missing == 0 ? null : new HostBuilder();
        IHostApplicationBuilder? applicationBuilder = missing == 0 ? null : Host.CreateEmptyApplicationBuilder(new());
        Func<IServiceProvider, AccessibleWindow>? opener = missing == MissingOpener ? null : OpenNothing;
        Func<IServiceProvider, UiWindowOptions>? options = missing == MissingOptions ? null : WindowOptions;
        var configureThrows = ThrownException.IsExactly<ArgumentNullException>(() => hostBuilder!.ConfigureHyperPresentation(opener!, options!))
            && ThrownException.IsExactly<ArgumentNullException>(() => applicationBuilder!.ConfigureHyperPresentation(opener!, options!));
        var lifetimeThrows = missing != 0
            || (ThrownException.IsExactly<ArgumentNullException>(() => hostBuilder!.UseHyperPresentationLifetime())
                && ThrownException.IsExactly<ArgumentNullException>(() => applicationBuilder!.UseHyperPresentationLifetime()));
        return configureThrows && lifetimeThrows;
    }

    /// <summary>Starts a host with the generated services and checks what the window and services saw.</summary>
    /// <param name="plan">What to generate.</param>
    /// <returns><see langword="true"/> when the run matches the rules.</returns>
    private static async Task<bool> HostRunsWindowAsync(RunPlan plan)
    {
        var platform = new TestPlatformWindow();
        var order = new List<int>();
        var threads = new List<int>();
        var services = new ServiceCollection();
        _ = services.AddSingleton<IHyperPresentationShell, TestShell>();
        for (var i = 0; i < plan.ServiceCount; i++)
        {
            var index = i;
            _ = services.AddSingleton<IHyperPresentationService>(new RecordingWindowService(_ =>
            {
                order.Add(index);
                threads.Add(Environment.CurrentManagedThreadId);
            }));
        }

        _ = services.AddSingleton<IHyperPresentationService>(new RecordingWindowService(static window => window.Close()));
        var options = new UiWindowOptions(plan.Title, plan.Width, plan.Height);
        using var host = BuildHost(plan.UseHostBuilder, services, platform, options, plan.Linked);
        var context = host.Services.GetRequiredService<IHyperPresentationContext>();
        var lifetime = host.Services.GetRequiredService<IHostApplicationLifetime>();
        using var timeout = new CancellationTokenSource(Timeout);
        var startingThread = Environment.CurrentManagedThreadId;

        await host.StartAsync(timeout.Token);

        return InOrderOnThread(order, threads, plan.ServiceCount, startingThread)
            && platform.Title == plan.Title
            && platform.IsShown
            && platform.IsDisposed
            && context.Window is null
            && !context.IsRunning
            && lifetime.ApplicationStopping.IsCancellationRequested == plan.Linked;
    }

    /// <summary>Builds a host with the window opener, options and optional linked lifetime.</summary>
    /// <param name="useHostBuilder"><see langword="true"/> to use <see cref="IHostBuilder"/>.</param>
    /// <param name="services">The services to add.</param>
    /// <param name="platform">The window the opener returns.</param>
    /// <param name="options">The window options.</param>
    /// <param name="linked">Whether to link the lifetime.</param>
    /// <returns>The built host.</returns>
    private static IHost BuildHost(bool useHostBuilder, IServiceCollection services, TestPlatformWindow platform, UiWindowOptions options, bool linked)
    {
        if (useHostBuilder)
        {
            var hostBuilder = new HostBuilder()
                .ConfigureServices(configured => Copy(services, configured))
                .ConfigureHyperPresentation(_ => new AccessibleWindow(platform, platform), _ => options);
            return (linked ? hostBuilder.UseHyperPresentationLifetime() : hostBuilder).Build();
        }

        var builder = Host.CreateEmptyApplicationBuilder(new());
        Copy(services, builder.Services);
        _ = builder.ConfigureHyperPresentation(_ => new AccessibleWindow(platform, platform), _ => options);
        _ = linked ? builder.UseHyperPresentationLifetime() : builder;
        return builder.Build();
    }

    /// <summary>Copies service descriptors from one collection to another.</summary>
    /// <param name="source">The descriptors to copy.</param>
    /// <param name="destination">The collection to add them to.</param>
    private static void Copy(IServiceCollection source, IServiceCollection destination)
    {
        foreach (var descriptor in source)
        {
            destination.Add(descriptor);
        }
    }

    /// <summary>Checks the recorded services ran in registration order on the starting thread.</summary>
    /// <param name="order">The indexes in the order the services ran.</param>
    /// <param name="threads">The thread of each recorded service.</param>
    /// <param name="count">How many recording services were registered.</param>
    /// <param name="startingThread">The thread that started the host.</param>
    /// <returns><see langword="true"/> when each ran once, in order, on that thread.</returns>
    private static bool InOrderOnThread(List<int> order, List<int> threads, int count, int startingThread)
    {
        if (order.Count != count || threads.Count != count)
        {
            return false;
        }

        for (var i = 0; i < count; i++)
        {
            if (order[i] != i || threads[i] != startingThread)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Gives window options for tests that never open a window.</summary>
    /// <param name="services">The host's services.</param>
    /// <returns>Plain options.</returns>
    private static UiWindowOptions WindowOptions(IServiceProvider services) => new("title", 1, 1);

    /// <summary>Plans one run of a started host.</summary>
    /// <param name="ServiceCount">How many recording services to register before the closing one.</param>
    /// <param name="Title">The window title.</param>
    /// <param name="Width">The window width.</param>
    /// <param name="Height">The window height.</param>
    /// <param name="Linked">Whether the lifetime is linked.</param>
    /// <param name="UseHostBuilder">Whether to use <see cref="IHostBuilder"/> rather than <see cref="IHostApplicationBuilder"/>.</param>
    private readonly record struct RunPlan(int ServiceCount, string Title, int Width, int Height, bool Linked, bool UseHostBuilder);
}
