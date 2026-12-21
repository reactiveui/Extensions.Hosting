// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Microsoft.Extensions.Hosting;
using Microsoft.UI.Dispatching;
#if REACTIVE_SHIM
using ReactiveUI.Hosting.Extensions.Reactive.WinUI;
#else
using ReactiveUI.Hosting.Extensions.WinUI;
#endif

namespace ReactiveUI.Hosting.Extensions.WinUI.Platform.Tests;

/// <summary>Tests ReactiveUI WinUI hosting configuration without starting a WinUI application.</summary>
public class ReactiveWinUIHostingTests
{
    /// <summary>Verifies that WinUI ReactiveUI configuration succeeds with an unpackaged dispatcher queue.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    [NotInParallel]
    public async Task ConfigureSplatForMicrosoftDependencyResolver_WithDispatcherQueue_ReturnsApplicationBuilder()
    {
        _ = ThreadDispatcherQueue.Ensure();
        var builder = Host.CreateApplicationBuilder();

        var result = builder.ConfigureSplatForMicrosoftDependencyResolver();

        await Assert.That(DispatcherQueue.GetForCurrentThread()).IsNotNull();
        await Assert.That(ReferenceEquals(result, builder)).IsTrue();
    }

    /// <summary>Verifies that legacy host-builder configuration is applied while the host is built.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    [NotInParallel]
    public async Task ConfigureSplatForMicrosoftDependencyResolver_WithHostBuilder_ReturnsConfiguredBuilder()
    {
        _ = ThreadDispatcherQueue.Ensure();
        var hostBuilder = Host.CreateDefaultBuilder();

        var configuredBuilder = hostBuilder.ConfigureSplatForMicrosoftDependencyResolver();
        using var host = hostBuilder.Build();

        await Assert.That(DispatcherQueue.GetForCurrentThread()).IsNotNull();
        await Assert.That(configuredBuilder).IsSameReferenceAs(hostBuilder);
        await Assert.That(host.Services).IsNotNull();
    }

    /// <summary>Verifies that mapping a null host invokes the supplied factory with a null provider.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task MapSplatLocator_WithNullHost_InvokesFactoryWithNullProvider()
    {
        var factoryProvider = new object() as IServiceProvider;

        var result = ((IHost)null!).MapSplatLocator(provider => factoryProvider = provider);

        await Assert.That(result).IsNull();
        await Assert.That(factoryProvider).IsNull();
    }

    /// <summary>Verifies that mapping a built host invokes the supplied factory with the service provider.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task MapSplatLocator_WithHost_InvokesFactoryWithServices()
    {
        using var host = Host.CreateDefaultBuilder().Build();
        IServiceProvider? factoryProvider = null;

        var result = host.MapSplatLocator(provider => factoryProvider = provider);

        await Assert.That(result).IsSameReferenceAs(host);
        await Assert.That(factoryProvider).IsSameReferenceAs(host.Services);
    }

    /// <summary>Verifies that null application builders are rejected before any ReactiveUI registration occurs.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task ConfigureSplatForMicrosoftDependencyResolver_WithNullApplicationBuilder_ThrowsArgumentNullException()
    {
        IHostApplicationBuilder? builder = null;

        await Assert.That(() => builder!.ConfigureSplatForMicrosoftDependencyResolver()).Throws<ArgumentNullException>();
    }
}
