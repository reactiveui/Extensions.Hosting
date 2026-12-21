// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Threading;
using CsCheck;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Hosting.Internal;
using ReactiveUI.Hosting.Extensions.PropertyChecks;
#if REACTIVE_SHIM
using ReactiveUI.Hosting.Extensions.Reactive.PluginService;
#else
using ReactiveUI.Hosting.Extensions.PluginService;
#endif

namespace ReactiveUI.Hosting.Extensions.PluginService.Platform.Tests;

/// <summary>Property checks for <see cref="ServiceBaseLifetimeHostExtensions"/>.</summary>
[NotInParallel]
public sealed class ServiceBaseLifetimeHostExtensionsTests
{
    /// <summary>The most lifetime calls in one sample.</summary>
    private const int MaxCalls = 5;

    /// <summary>Verifies any order of service and console lifetime calls on an application builder registers one lifetime per call, in order.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ApplicationBuilder_AnyLifetimeCalls_RegisterOneLifetimeEachInOrder()
    {
        var samples = await PropertyRun.HoldsAsync(Gen.Bool.List[0, MaxCalls], LifetimeCallsRegisterInOrder);

        await Assert.That(samples).IsGreaterThan(0);
    }

    /// <summary>Verifies the service lifetime on a host builder is registered once per call and the last call wins.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task HostBuilder_AnyNumberOfServiceLifetimeCalls_RegisterThatManyAndBuildAServiceLifetime()
    {
        var samples = await PropertyRun.HoldsAsync(Gen.Int[0, MaxCalls], HostBuilderRegistersServiceLifetime, threads: 1);

        await Assert.That(samples).IsGreaterThan(0);
    }

    /// <summary>Verifies missing builders are rejected or give a missing result, whatever the call.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Extensions_NullReceiver_FollowNullReceiverContract()
    {
        var samples = await PropertyRun.HoldsAsync(Gen.Bool, NullReceiversFollowContract);

        await Assert.That(samples).IsGreaterThan(0);
    }

    /// <summary>Verifies every run overload builds the host with the service lifetime and runs it once through the runtime with the given token.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RunAsServiceAsync_AnyOverload_RunsHostWithServiceLifetimeOnce()
    {
        var samples = await PropertyRun.HoldsAsync(
            Gen.Select(Gen.Bool, Gen.Bool, Gen.Bool),
            static values => RunOverloadRunsHostOnceAsync(values.Item1, values.Item2, values.Item3),
            threads: 1,
            iterations: 30);

        await Assert.That(samples).IsGreaterThan(0);
    }

    /// <summary>Applies lifetime calls to an application builder and compares the descriptors with the calls.</summary>
    /// <param name="useService">For each call, <see langword="true"/> for the service lifetime or <see langword="false"/> for the console lifetime.</param>
    /// <returns><see langword="true"/> when the registrations match the calls in order.</returns>
    private static bool LifetimeCallsRegisterInOrder(List<bool> useService)
    {
        var builder = Host.CreateEmptyApplicationBuilder(new());
        var baseline = builder.Services.Count;
        var returned = true;
        foreach (var service in useService)
        {
            returned &= ReferenceEquals(service ? builder.UseServiceBaseLifetime() : builder.UseConsoleLifetime(), builder);
        }

        if (builder.Services.Count - baseline != useService.Count)
        {
            return false;
        }

        for (var i = 0; i < useService.Count; i++)
        {
            var descriptor = builder.Services[baseline + i];
            var expected = useService[i] ? typeof(ServiceBaseLifetime) : typeof(ConsoleLifetime);
            if (descriptor.ServiceType != typeof(IHostLifetime) || descriptor.ImplementationType != expected)
            {
                return false;
            }
        }

        return returned;
    }

    /// <summary>Applies the service lifetime to a host builder several times and builds it.</summary>
    /// <param name="calls">How many times to call the extension.</param>
    /// <returns><see langword="true"/> when each call registers one lifetime and the built host uses the service lifetime.</returns>
    private static bool HostBuilderRegistersServiceLifetime(int calls)
    {
        IServiceCollection? captured = null;
        var builder = new HostBuilder();
        var returned = true;
        for (var i = 0; i < calls; i++)
        {
            returned &= ReferenceEquals(builder.UseServiceBaseLifetime(), builder);
        }

        _ = builder.ConfigureServices((_, services) => captured = services);
        using var host = builder.Build();
        var registered = 0;
        foreach (var descriptor in captured!)
        {
            registered += descriptor.ServiceType == typeof(IHostLifetime) && descriptor.ImplementationType == typeof(ServiceBaseLifetime) ? 1 : 0;
        }

        var lifetime = host.Services.GetService<IHostLifetime>();
        return returned && registered == calls && (calls == 0 ? lifetime is not ServiceBaseLifetime : lifetime is ServiceBaseLifetime);
    }

    /// <summary>Checks every extension on missing builders.</summary>
    /// <param name="cancellationRequested">Whether the token passed to the run overloads is cancelled.</param>
    /// <returns><see langword="true"/> when every extension follows its contract.</returns>
    private static bool NullReceiversFollowContract(bool cancellationRequested)
    {
        IHostApplicationBuilder? applicationBuilder = null;
        IHostBuilder? hostBuilder = null;
        HostApplicationBuilder? concreteBuilder = null;
        using var cancellation = new CancellationTokenSource();
        if (cancellationRequested)
        {
            cancellation.Cancel();
        }

        var token = cancellation.Token;
        return ThrownException.IsExactly<ArgumentNullException>(() => applicationBuilder!.UseServiceBaseLifetime())
            && ThrownException.IsExactly<ArgumentNullException>(() => applicationBuilder!.UseConsoleLifetime())
            && hostBuilder!.UseServiceBaseLifetime() is null
            && ThrownException.IsExactly<ArgumentNullException>(() => concreteBuilder!.RunAsServiceAsync())
            && ThrownException.IsExactly<ArgumentNullException>(() => concreteBuilder!.RunAsServiceAsync(token))
            && ThrownException.IsExactly<ArgumentNullException>(() => hostBuilder!.RunAsServiceAsync())
            && ThrownException.IsExactly<ArgumentNullException>(() => hostBuilder!.RunAsServiceAsync(token));
    }

    /// <summary>Runs one overload against a recorded runtime and checks what the runtime was given.</summary>
    /// <param name="useHostBuilder">Whether to use the generic host builder instead of the host application builder.</param>
    /// <param name="withToken">Whether to use the overload with a cancellation token.</param>
    /// <param name="cancellationRequested">Whether the token is already cancelled.</param>
    /// <returns><see langword="true"/> when the runtime ran one host with the service lifetime and the given token.</returns>
    private static async Task<bool> RunOverloadRunsHostOnceAsync(bool useHostBuilder, bool withToken, bool cancellationRequested)
    {
        using var runtime = new RecordingServiceHostRuntime();
        using var cancellation = new CancellationTokenSource();
        if (cancellationRequested)
        {
            await cancellation.CancelAsync();
        }

        var token = withToken ? cancellation.Token : CancellationToken.None;
        using (ServiceHost.UseRuntime(runtime))
        {
            await RunAsync(useHostBuilder, withToken, token);
        }

        return runtime.Hosts.Count == 1
            && runtime.Tokens[0] == token
            && runtime.Hosts[0].Services.GetRequiredService<IHostLifetime>() is ServiceBaseLifetime;
    }

    /// <summary>Calls the overload selected by the arguments.</summary>
    /// <param name="useHostBuilder">Whether to use the generic host builder.</param>
    /// <param name="withToken">Whether to pass the token.</param>
    /// <param name="token">The token to pass.</param>
    /// <returns>A task that completes when the run call completes.</returns>
    private static Task RunAsync(bool useHostBuilder, bool withToken, CancellationToken token) =>
        withToken ? RunWithToken(useHostBuilder, token) : RunWithoutToken(useHostBuilder);

    /// <summary>Calls the overload that takes a token.</summary>
    /// <param name="useHostBuilder">Whether to use the generic host builder.</param>
    /// <param name="cancellationToken">The token to pass.</param>
    /// <returns>A task that completes when the run call completes.</returns>
    private static Task RunWithToken(bool useHostBuilder, CancellationToken cancellationToken) =>
        useHostBuilder
            ? new HostBuilder().RunAsServiceAsync(cancellationToken)
            : Host.CreateEmptyApplicationBuilder(new()).RunAsServiceAsync(cancellationToken);

    /// <summary>Calls the overload that takes no token.</summary>
    /// <param name="useHostBuilder">Whether to use the generic host builder.</param>
    /// <returns>A task that completes when the run call completes.</returns>
    private static Task RunWithoutToken(bool useHostBuilder) =>
        useHostBuilder
            ? new HostBuilder().RunAsServiceAsync()
            : Host.CreateEmptyApplicationBuilder(new()).RunAsServiceAsync();
}
