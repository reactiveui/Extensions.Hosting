// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using ReactiveUI.Hosting.Extensions.Reactive.Plugins;

namespace ReactiveUI.Hosting.Extensions.Tests;

/// <summary>Property tests for the <see cref="PluginBase{T}"/> arities.</summary>
public partial class ReactivePluginBaseTests
{
    /// <summary>The arity of a plugin with one hosted service.</summary>
    private const int SingleArity = 1;

    /// <summary>The arity of a plugin with two hosted services.</summary>
    private const int PairArity = 2;

    /// <summary>The number of plugin base arities.</summary>
    private const int ArityCount = 3;

    /// <summary>The largest number of unrelated services registered before the plugin runs.</summary>
    private const int MaxExistingServices = 4;

    /// <summary>The largest number of times one plugin is configured.</summary>
    private const int MaxConfigureCalls = 3;

    /// <summary>The hosted service types in registration order.</summary>
    private static readonly Type[] _hostedServiceTypes = [typeof(FirstReactiveHostedService), typeof(SecondReactiveHostedService), typeof(ThirdReactiveHostedService)];

    /// <summary>Generates the arity, the number of unrelated services, the number of configure calls and a context object.</summary>
    private static readonly Gen<PluginRun> _runs = Gen.Select(
        Gen.Int[1, ArityCount],
        Gen.Int[0, MaxExistingServices],
        Gen.Int[1, MaxConfigureCalls],
        Gen.OneOf(new object(), "context", 0, Type.Missing),
        static (arity, existing, calls, context) => new PluginRun(arity, existing, calls, context));

    /// <summary>Verifies that ConfigureHost registers one hosted service per type argument, once, after the existing services.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task ConfigureHost_AnyArity_RegistersEachHostedServiceOnceAfterExistingServices() =>
        await Assert.That(static () => _runs.Sample(static run =>
        {
            ServiceCollection services = new();
            for (var index = 0; index < run.ExistingServices; index++)
            {
                _ = services.AddSingleton<List<int>>();
            }

            IPlugin plugin = run.Arity switch
            {
                SingleArity => new PluginBase<FirstReactiveHostedService>(),
                PairArity => new PluginBase<FirstReactiveHostedService, SecondReactiveHostedService>(),
                _ => new PluginBase<FirstReactiveHostedService, SecondReactiveHostedService, ThirdReactiveHostedService>(),
            };

            for (var call = 0; call < run.Calls; call++)
            {
                plugin.ConfigureHost(run.Context, services);
            }

            if (services.Count != run.ExistingServices + run.Arity)
            {
                return false;
            }

            for (var index = 0; index < run.ExistingServices; index++)
            {
                if (services[index].ServiceType != typeof(List<int>))
                {
                    return false;
                }
            }

            for (var index = 0; index < run.Arity; index++)
            {
                var descriptor = services[run.ExistingServices + index];
                if (descriptor.ServiceType != typeof(IHostedService)
                    || descriptor.ImplementationType != _hostedServiceTypes[index]
                    || descriptor.Lifetime != ServiceLifetime.Singleton)
                {
                    return false;
                }
            }

            using var provider = services.BuildServiceProvider();
            var position = 0;
            foreach (var hosted in provider.GetServices<IHostedService>())
            {
                if (position >= run.Arity || hosted.GetType() != _hostedServiceTypes[position])
                {
                    return false;
                }

                position++;
            }

            return position == run.Arity;
        })).ThrowsNothing();

    /// <summary>Describes one plugin configuration run.</summary>
    /// <param name="Arity">The number of hosted service type arguments.</param>
    /// <param name="ExistingServices">The number of unrelated services registered first.</param>
    /// <param name="Calls">The number of ConfigureHost calls.</param>
    /// <param name="Context">The host builder context passed to the plugin.</param>
    private readonly record struct PluginRun(int Arity, int ExistingServices, int Calls, object Context);
}
