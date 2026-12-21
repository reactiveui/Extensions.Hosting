// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Reflection;
using System.Runtime.CompilerServices;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using ReactiveUI.Hosting.Extensions.GeneratedPlugins.Reactive.Fixture;
using ReactiveUI.Hosting.Extensions.Reactive.Plugins;
using FixtureProvider = ReactiveUI.Hosting.Extensions.Reactive.Plugins.Generated.ReactiveUI.Hosting.Extensions.GeneratedPlugins.Reactive.Fixture.GeneratedPluginProvider;
using LoaderContext = System.Runtime.Loader.AssemblyLoadContext;
using PluginBuilder = ReactiveUI.Hosting.Extensions.Reactive.Plugins.Internals.PluginBuilder;

namespace ReactiveUI.Hosting.Extensions.Tests;

/// <summary>Tests for configuring reactive shim plug-ins from providers made by the plug-in source generator.</summary>
public partial class ReactiveHostBuilderPluginExtensionsTests
{
    /// <summary>The class name of the fixture's internal plug-in, which tests cannot name with nameof.</summary>
    private const string EarlyPluginName = "EarlyGeneratedPlugin";

    /// <summary>The order the provider reports for <see cref="ThirdOrderTestPlugin"/>, after the fixture's plug-ins.</summary>
    private const int ThirdOrder = 3;

    /// <summary>The fixture assembly whose plug-ins are marked with <see cref="RegisterPluginAttribute"/>.</summary>
    private static readonly Assembly FixtureAssembly = typeof(LateGeneratedPlugin).Assembly;

    /// <summary>A test plug-in that knows the order its provider reports.</summary>
    private interface IOrderedTestPlugin : IPlugin
    {
        /// <summary>Gets the order the provider reports.</summary>
        int Order { get; }
    }

    /// <summary>Verifies that the default scan creates providers' plug-ins and sorts them by their generated orders, across providers.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task GetOrderedPlugins_DefaultScanWithGeneratedProviders_SortsByGeneratedOrder()
    {
        // A second copy of the fixture in its own load context is a second assembly with a provider of the same package.
        var copyContext = new LoaderContext(nameof(GetOrderedPlugins_DefaultScanWithGeneratedProviders_SortsByGeneratedOrder), isCollectible: true);
        try
        {
            var copy = copyContext.LoadFromAssemblyPath(FixtureAssembly.Location);
            var plugins = new PluginBuilder().GetOrderedPlugins([FixtureAssembly, copy]);

            await Assert.That(GetTypeNames(plugins)).IsEquivalentTo(
                [EarlyPluginName, EarlyPluginName, nameof(LateGeneratedPlugin), nameof(LateGeneratedPlugin)],
                TUnit.Assertions.Enums.CollectionOrdering.Matching);
        }
        finally
        {
            copyContext.Unload();
        }
    }

    /// <summary>Verifies that the default scan creates the exported plug-ins of an assembly without a provider, sorted with a provider's plug-ins.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task GetOrderedPlugins_DefaultScanOfAssemblyWithoutProvider_CreatesItsExportedPlugins()
    {
        GeneratedTypeSpec[] types = [new("Unprovided.Plugins.Helper", GeneratedPluginKind.NonPlugin), new("Unprovided.Plugins.Scanned", GeneratedPluginKind.Concrete)];
        var unprovided = GeneratedPluginAssembly.Create("Unprovided.Plugins", typeof(IPlugin), types);

        string[] expected = ["Scanned", EarlyPluginName, nameof(LateGeneratedPlugin)];
        var providerFirst = new PluginBuilder().GetOrderedPlugins([FixtureAssembly, unprovided]);
        var providerLast = new PluginBuilder().GetOrderedPlugins([unprovided, FixtureAssembly]);

        await Assert.That(GetTypeNames(providerFirst)).IsEquivalentTo(expected, TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(GetTypeNames(providerLast)).IsEquivalentTo(expected, TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    /// <summary>Verifies that a replaced scan delegate decides for itself how to read an assembly with a provider.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task GetOrderedPlugins_ReplacedScanWithGeneratedProvider_UsesTheReplacedScan()
    {
        var builder = new PluginBuilder { AssemblyScanFunc = static _ => [] };

        var plugins = builder.GetOrderedPlugins([FixtureAssembly]);

        await Assert.That(plugins).IsEmpty();
    }

    /// <summary>Verifies that providers' plug-ins configure an <see cref="IHostBuilder"/> in order, keeping provider order for equal values.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task ConfigurePluginProviders_IHostBuilder_ConfiguresPluginsInMergedOrder()
    {
        using var host = new HostBuilder()
            .ConfigurePluginProviders(new TestPluginProvider(new ThirdOrderTestPlugin(), new ZeroOrderTestPlugin()), GetFixtureProvider())
            .Build();

        await Assert.That(GetConfiguredNames(host.Services.GetServices<ConfiguredGeneratedPlugin>())).IsEquivalentTo(
            [nameof(ZeroOrderTestPlugin), EarlyPluginName, nameof(LateGeneratedPlugin), nameof(ThirdOrderTestPlugin)],
            TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    /// <summary>Verifies that providers' plug-ins configure an <see cref="IHostApplicationBuilder"/> straight away, in order.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task ConfigurePluginProviders_IHostApplicationBuilder_ConfiguresPluginsInMergedOrder()
    {
        var builder = Host.CreateEmptyApplicationBuilder(new());

        var returned = builder.ConfigurePluginProviders(GetFixtureProvider(), new TestPluginProvider(new ZeroOrderTestPlugin()));

        await Assert.That(returned).IsSameReferenceAs(builder);
        await Assert.That(GetConfiguredNames(builder.Services)).IsEquivalentTo(
            [nameof(ZeroOrderTestPlugin), EarlyPluginName, nameof(LateGeneratedPlugin)],
            TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    /// <summary>Verifies that each provider's order applies to its own plug-in, even when two providers create the same plug-in type.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task ConfigurePluginProviders_SamePluginTypeWithDifferentOrders_UsesEachProvidersOrder()
    {
        const string late = "late";
        const string early = "early";

        var builder = Host.CreateEmptyApplicationBuilder(new()).ConfigurePluginProviders(
            new TestPluginProvider(new NamedTestPlugin(late, ThirdOrder)),
            new TestPluginProvider(new NamedTestPlugin(early, 0)));

        await Assert.That(GetConfiguredNames(builder.Services)).IsEquivalentTo([early, late], TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    /// <summary>Verifies that a single provided plug-in is configured without sorting, and no provider configures nothing.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task ConfigurePluginProviders_OneOrNoPlugins_ConfiguresWhatTheProvidersCreate()
    {
        var single = Host.CreateEmptyApplicationBuilder(new()).ConfigurePluginProviders(new TestPluginProvider(new ThirdOrderTestPlugin()));
        var none = Host.CreateEmptyApplicationBuilder(new()).ConfigurePluginProviders();

        await Assert.That(GetConfiguredNames(single.Services)).IsEquivalentTo([nameof(ThirdOrderTestPlugin)]);
        await Assert.That(GetConfiguredNames(none.Services)).IsEmpty();
    }

    /// <summary>Verifies that the provider overloads reject a null builder, a null provider array and a null provider.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task ConfigurePluginProviders_NullArguments_ThrowArgumentNullException()
    {
        await Assert.That(static () => ((IHostBuilder)null!).ConfigurePluginProviders()).Throws<ArgumentNullException>();
        await Assert.That(static () => ((IHostApplicationBuilder)null!).ConfigurePluginProviders()).Throws<ArgumentNullException>();
        await Assert.That(static () => new HostBuilder().ConfigurePluginProviders(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => Host.CreateEmptyApplicationBuilder(new()).ConfigurePluginProviders([null!])).Throws<ArgumentNullException>();
    }

    /// <summary>Creates the fixture assembly's generated provider, as generated host extensions do.</summary>
    /// <returns>The provider.</returns>
    private static FixtureProvider GetFixtureProvider() => new();

    /// <summary>Gets the class names of plug-ins, in order.</summary>
    /// <param name="plugins">The plug-ins.</param>
    /// <returns>The class names.</returns>
    private static List<string> GetTypeNames(List<IPlugin> plugins)
    {
        var names = new List<string>(plugins.Count);
        foreach (var plugin in plugins)
        {
            names.Add(plugin.GetType().Name);
        }

        return names;
    }

    /// <summary>Gets the names the configured plug-ins recorded, in configuration order.</summary>
    /// <param name="services">The services the plug-ins configured.</param>
    /// <returns>The recorded names.</returns>
    private static List<string> GetConfiguredNames(IServiceCollection services)
    {
        var names = new List<string>();
        foreach (var descriptor in services)
        {
            if (descriptor.ImplementationInstance is ConfiguredGeneratedPlugin configured)
            {
                names.Add(configured.Name);
            }
        }

        return names;
    }

    /// <summary>Gets the names the configured plug-ins recorded, in configuration order.</summary>
    /// <param name="configured">The recorded plug-ins.</param>
    /// <returns>The recorded names.</returns>
    private static List<string> GetConfiguredNames(IEnumerable<ConfiguredGeneratedPlugin> configured)
    {
        var names = new List<string>();
        foreach (var plugin in configured)
        {
            names.Add(plugin.Name);
        }

        return names;
    }

    /// <summary>A provider written by hand, as a project built without the source generator could.</summary>
    /// <param name="plugins">The plug-ins, which report their own orders.</param>
    private sealed class TestPluginProvider(params IOrderedTestPlugin[] plugins) : IPluginProvider
    {
        /// <inheritdoc/>
        public int Count => plugins.Length;

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IPlugin CreatePlugin(int index) => plugins[index];

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int GetOrder(int index) => plugins[index].Order;
    }

    /// <summary>A plug-in ordered before the fixture's plug-ins.</summary>
    private sealed class ZeroOrderTestPlugin : IOrderedTestPlugin
    {
        /// <inheritdoc/>
        public int Order => 0;

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void ConfigureHost(object hostBuilderContext, IServiceCollection serviceCollection) =>
            serviceCollection.AddSingleton(new ConfiguredGeneratedPlugin(nameof(ZeroOrderTestPlugin)));
    }

    /// <summary>A plug-in ordered after the fixture's plug-ins.</summary>
    private sealed class ThirdOrderTestPlugin : IOrderedTestPlugin
    {
        /// <inheritdoc/>
        public int Order => ThirdOrder;

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void ConfigureHost(object hostBuilderContext, IServiceCollection serviceCollection) =>
            serviceCollection.AddSingleton(new ConfiguredGeneratedPlugin(nameof(ThirdOrderTestPlugin)));
    }

    /// <summary>A plug-in whose name and order are chosen by the test.</summary>
    /// <param name="Name">The name it records.</param>
    /// <param name="Order">The order its provider reports.</param>
    private sealed record NamedTestPlugin(string Name, int Order) : IOrderedTestPlugin
    {
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void ConfigureHost(object hostBuilderContext, IServiceCollection serviceCollection) =>
            serviceCollection.AddSingleton(new ConfiguredGeneratedPlugin(Name));
    }
}
