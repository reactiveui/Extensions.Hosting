// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Reflection;
using ReactiveUI.Hosting.Extensions.GeneratedPlugins.Reactive.Fixture;
using ReactiveUI.Hosting.Extensions.Reactive.Plugins;

namespace ReactiveUI.Hosting.Extensions.Tests;

/// <summary>Tests for scanning assemblies that carry a reactive shim provider from the plug-in source generator.</summary>
public partial class ReactivePluginScannerTests
{
    /// <summary>The number of plug-ins the fixture marks.</summary>
    private const int FixturePluginCount = 2;

    /// <summary>The order of the fixture's late plug-in.</summary>
    private const int LatePluginOrder = 2;

    /// <summary>The fixture assembly whose plug-ins are marked with <see cref="RegisterPluginAttribute"/>.</summary>
    private static readonly Assembly FixtureAssembly = typeof(LateGeneratedPlugin).Assembly;

    /// <summary>Verifies that scanning an assembly with a generated provider creates its marked plug-ins, internal ones included, in provider order.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task ScanForPluginInstances_AssemblyWithGeneratedProvider_CreatesMarkedPluginsInProviderOrder()
    {
        var names = new List<string>();
        foreach (var plugin in PluginScanner.ScanForPluginInstances(FixtureAssembly))
        {
            names.Add(plugin.GetType().Name);
        }

        await Assert.That(names).IsEquivalentTo(["EarlyGeneratedPlugin", nameof(LateGeneratedPlugin)], TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    /// <summary>Verifies that the generated provider is found among the exported types, reports its plug-ins' orders and rejects positions outside its plug-ins.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task CreateGeneratedProvider_AssemblyWithGeneratedProvider_ReturnsProviderWithGeneratedOrders()
    {
        var provider = PluginScanner.CreateGeneratedProvider(PluginScanner.GetExportedTypeArray(FixtureAssembly));

        await Assert.That(provider).IsNotNull();
        await Assert.That(provider!.Count).IsEqualTo(FixturePluginCount);
        await Assert.That(provider.GetOrder(0)).IsEqualTo(1);
        await Assert.That(provider.GetOrder(1)).IsEqualTo(LatePluginOrder);
        await Assert.That(() => provider.CreatePlugin(FixturePluginCount)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => provider.GetOrder(-1)).Throws<ArgumentOutOfRangeException>();
    }

    /// <summary>Verifies that only a class with the generated name that implements <see cref="IPluginProvider"/> counts as the generated provider.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task CreateGeneratedProvider_LookAlikeTypes_ReturnsNull()
    {
        Type[] lookAlikes = [typeof(string), typeof(OtherNameProvider), typeof(NotAProvider.GeneratedPluginProvider)];

        await Assert.That(PluginScanner.CreateGeneratedProvider(lookAlikes)).IsNull();
        await Assert.That(PluginScanner.CreateGeneratedProvider([])).IsNull();
    }

    /// <summary>Verifies that the marker attribute can be created, as reflection over a marked class does.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task RegisterPluginAttribute_MarkedClass_IsReadable()
    {
        var attribute = typeof(LateGeneratedPlugin).GetCustomAttribute<RegisterPluginAttribute>();

        await Assert.That(attribute).IsNotNull();
    }

    /// <summary>Holds a class with the generated provider's name that is not a provider.</summary>
    public static class NotAProvider
    {
        /// <summary>A class with the generated provider's name that does not implement <see cref="IPluginProvider"/>.</summary>
        /// <param name="Count">A count, as a provider has.</param>
        [DebuggerDisplay("Count = {Count}")]
        public sealed record GeneratedPluginProvider(int Count);
    }

    /// <summary>A provider with no plug-ins whose name is not the generated one.</summary>
    [DebuggerDisplay("Count = {Count}")]
    public sealed class OtherNameProvider : IPluginProvider
    {
        /// <inheritdoc/>
        public int Count => 0;

        /// <inheritdoc/>
        public IPlugin CreatePlugin(int index) => throw new ArgumentOutOfRangeException(nameof(index));

        /// <inheritdoc/>
        public int GetOrder(int index) => throw new ArgumentOutOfRangeException(nameof(index));
    }
}
