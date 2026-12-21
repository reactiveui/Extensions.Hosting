// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using ReactiveUI.Hosting.Extensions.Plugins.Generated.ReactiveUI.Hosting.Extensions.Plugins.SourceGenerators.Tests;
using CoreConfigured = ReactiveUI.Hosting.Extensions.GeneratedPlugins.Fixture.ConfiguredGeneratedPlugin;
using ReactiveConfigured = ReactiveUI.Hosting.Extensions.GeneratedPlugins.Reactive.Fixture.ConfiguredGeneratedPlugin;
using ReactiveGenerated = ReactiveUI.Hosting.Extensions.Reactive.Plugins.Generated.ReactiveUI.Hosting.Extensions.Plugins.SourceGenerators.Tests.GeneratedPluginHostExtensions;

namespace ReactiveUI.Hosting.Extensions.Plugins.SourceGenerators.Tests;

/// <summary>Tests the <c>ConfigureGeneratedPlugins</c> methods the generator wrote for this project, from the fixtures' providers.</summary>
public class GeneratedPluginHostExtensionsTests
{
    /// <summary>The fixture plug-ins, in the order their providers give them.</summary>
    private static readonly string[] FixtureOrder = ["EarlyGeneratedPlugin", "LateGeneratedPlugin"];

    /// <summary>Verifies that the generated method configures an <see cref="IHostApplicationBuilder"/> with the referenced core plug-ins, in order.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ConfigureGeneratedPlugins_CoreApplicationBuilder_ConfiguresFixturePluginsInOrder()
    {
        var builder = Host.CreateEmptyApplicationBuilder(new());

        var returned = builder.ConfigureGeneratedPlugins();

        await Assert.That(returned).IsSameReferenceAs(builder);
        await Assert.That(GetNames<CoreConfigured>(builder.Services, static plugin => plugin.Name)).IsEquivalentTo(FixtureOrder, TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    /// <summary>Verifies that the generated method configures an <see cref="IHostBuilder"/> with the referenced reactive shim plug-ins, in order.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ConfigureGeneratedPlugins_ReactiveHostBuilder_ConfiguresFixturePluginsInOrder()
    {
        using var host = ReactiveGenerated.ConfigureGeneratedPlugins(new HostBuilder()).Build();

        var names = new List<string>();
        foreach (var plugin in host.Services.GetServices<ReactiveConfigured>())
        {
            names.Add(plugin.Name);
        }

        await Assert.That(names).IsEquivalentTo(FixtureOrder, TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    /// <summary>Gets the names a plug-in record type holds, in registration order.</summary>
    /// <typeparam name="T">The record type.</typeparam>
    /// <param name="services">The services.</param>
    /// <param name="name">Reads a record's name.</param>
    /// <returns>The names.</returns>
    private static List<string> GetNames<T>(IServiceCollection services, Func<T, string> name)
    {
        var names = new List<string>();
        foreach (var descriptor in services)
        {
            if (descriptor.ImplementationInstance is T instance)
            {
                names.Add(name(instance));
            }
        }

        return names;
    }
}
