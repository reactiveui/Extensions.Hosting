// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using CsCheck;
using Microsoft.AspNetCore.Builder;

namespace ReactiveUI.Hosting.Extensions.DataLogging.Tests;

/// <summary>Provides generators, a model and checks shared by the SQLite and SQL Server <c>UseWebHostServices</c> properties.</summary>
internal static class WebHostServicesModel
{
    /// <summary>The longest time a started host may take to start or stop.</summary>
    private static readonly TimeSpan _hostTimeout = TimeSpan.FromSeconds(60);

    /// <summary>Selects an overload of <c>UseWebHostServices</c>.</summary>
    internal enum WebHostFamily
    {
        /// <summary>The overload that takes only the service delegate.</summary>
        Services = 0,

        /// <summary>The overload that takes the service delegate and the scope validation flag.</summary>
        ServicesWithValidation = 1,

        /// <summary>The overload that takes the service and web host delegates.</summary>
        ServicesAndWebHost = 2,

        /// <summary>The overload that takes the service and web host delegates and the scope validation flag.</summary>
        ServicesAndWebHostWithValidation = 3,

        /// <summary>The overload that takes the service, web host and application delegates.</summary>
        ServicesWebHostAndApp = 4,

        /// <summary>The overload that takes the service, web host and application delegates and the scope validation flag.</summary>
        ServicesWebHostAndAppWithValidation = 5,
    }

    /// <summary>Gets the generator of <c>UseWebHostServices</c> calls.</summary>
    internal static Gen<WebHostCase> Cases { get; } = Gen.Select(
        Gen.Enum<WebHostFamily>(),
        Gen.Select(
            Gen.Int[0, 5].Select(static value => value == 0),
            Gen.Int[0, 5].Select(static value => value == 0),
            Gen.Int[0, 5].Select(static value => value == 0),
            Gen.Int[0, 5].Select(static value => value == 0),
            static (receiver, services, webHost, app) => new WebHostArguments(receiver, services, webHost, app)),
        Gen.Bool,
        static (family, arguments, validate) => new WebHostCase(family, arguments, validate));

    /// <summary>Checks one call against the model, building and starting the host when the call must succeed.</summary>
    /// <param name="webHostCase">The call.</param>
    /// <param name="invoke">Calls the overload the family selects.</param>
    /// <returns>A task that completes with true when the outcome and the delegate use match the model.</returns>
    internal static async Task<bool> SatisfiesAsync(WebHostCase webHostCase, Func<WebHostFamily, WebHostInputs, IHostBuilder> invoke)
    {
        var probe = new WebHostProbe();
        var arguments = webHostCase.Arguments;
        var receiver = arguments.ReceiverNull ? null : CreateBaseHostBuilder();
        var inputs = new WebHostInputs(
            receiver,
            arguments.ServicesNull ? null : probe.ConfigureServices,
            arguments.WebHostNull ? null : probe.ConfigureWebHost,
            arguments.AppNull ? null : probe.ConfigureApp,
            webHostCase.Validate);
        IHostBuilder? result = null;
        var thrown = Record(() => result = invoke(webHostCase.Family, inputs));

        return ExpectedFault(webHostCase)
            ? thrown is ArgumentNullException
            : thrown is null && ReferenceEquals(result, receiver) && await HostBehavesAsync(webHostCase, receiver!, probe);
    }

    /// <summary>Builds and starts the host, then checks which delegates ran and whether scopes are validated.</summary>
    /// <param name="webHostCase">The call.</param>
    /// <param name="receiver">The host builder the call configured.</param>
    /// <param name="probe">The counting delegates.</param>
    /// <returns>A task that completes with true when the host matches the model.</returns>
    private static async Task<bool> HostBehavesAsync(WebHostCase webHostCase, IHostBuilder receiver, WebHostProbe probe)
    {
        using var timeout = new CancellationTokenSource(_hostTimeout);
        using var host = receiver.Build();
        var builtAsExpected = probe.ServicesCalls == 1
            && probe.ConfigurationSeen
            && probe.WebHostCalls == (UsesWebHost(webHostCase) ? 1 : 0)
            && probe.AppCalls == 0;

        await host.StartAsync(timeout.Token);
        var startedAsExpected = probe.AppCalls == (UsesApp(webHostCase) ? 1 : 0) && ScopesValidatedAsRequested(webHostCase, host);
        await host.StopAsync(timeout.Token);
        return builtAsExpected && startedAsExpected;
    }

    /// <summary>Checks whether resolving a scoped service from the root provider fails exactly when scope validation was requested.</summary>
    /// <param name="webHostCase">The call.</param>
    /// <param name="host">The started host.</param>
    /// <returns>true when scope validation matches the request.</returns>
    private static bool ScopesValidatedAsRequested(WebHostCase webHostCase, IHost host)
    {
        var thrown = Record(() => host.Services.GetService<EntityFrameworkCoreExtensionsTests.WebHostMarker>());
        var validates = webHostCase.Validate && ((int)webHostCase.Family & 1) == 1;
        return validates ? thrown is InvalidOperationException : thrown is null;
    }

    /// <summary>Gets whether any argument the family uses is faulty.</summary>
    /// <param name="webHostCase">The call.</param>
    /// <returns>true when the call must throw.</returns>
    private static bool ExpectedFault(WebHostCase webHostCase) =>
        webHostCase.Arguments.ReceiverNull
            || webHostCase.Arguments.ServicesNull
            || (webHostCase.Arguments.WebHostNull && UsesWebHost(webHostCase))
            || (webHostCase.Arguments.AppNull && UsesApp(webHostCase));

    /// <summary>Gets whether the overload takes a web host delegate.</summary>
    /// <param name="webHostCase">The call.</param>
    /// <returns>true when it does.</returns>
    private static bool UsesWebHost(WebHostCase webHostCase) => webHostCase.Family >= WebHostFamily.ServicesAndWebHost;

    /// <summary>Gets whether the overload takes an application delegate.</summary>
    /// <param name="webHostCase">The call.</param>
    /// <returns>true when it does.</returns>
    private static bool UsesApp(WebHostCase webHostCase) => webHostCase.Family >= WebHostFamily.ServicesWebHostAndApp;

    /// <summary>Creates a host builder that listens on an ephemeral local port.</summary>
    /// <returns>The host builder.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static IHostBuilder CreateBaseHostBuilder() => Host.CreateDefaultBuilder()
        .ConfigureWebHostDefaults(static builder => builder.UseUrls("http://127.0.0.1:0"));

    /// <summary>Runs an action and returns what it threw.</summary>
    /// <param name="action">The action to run.</param>
    /// <returns>The exception thrown, or null.</returns>
    private static Exception? Record(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }

    /// <summary>Counts how often the delegates of a call were used.</summary>
    internal sealed class WebHostProbe
    {
        /// <summary>Gets how often the service delegate ran.</summary>
        internal int ServicesCalls { get; private set; }

        /// <summary>Gets how often the web host delegate ran.</summary>
        internal int WebHostCalls { get; private set; }

        /// <summary>Gets how often the application delegate ran.</summary>
        internal int AppCalls { get; private set; }

        /// <summary>Gets a value indicating whether the service delegate received a configuration.</summary>
        internal bool ConfigurationSeen { get; private set; }

        /// <summary>Registers a scoped service and records the call.</summary>
        /// <param name="context">The web host context.</param>
        /// <param name="services">The services.</param>
        internal void ConfigureServices(WebHostBuilderContext context, IServiceCollection services)
        {
            ServicesCalls++;
            ConfigurationSeen = context.Configuration is not null;
            _ = services.AddScoped<EntityFrameworkCoreExtensionsTests.WebHostMarker>();
        }

        /// <summary>Records the call.</summary>
        /// <param name="builder">The web host builder.</param>
        /// <returns>The same builder.</returns>
        internal IWebHostBuilder ConfigureWebHost(IWebHostBuilder builder)
        {
            WebHostCalls++;
            return builder;
        }

        /// <summary>Records the call.</summary>
        /// <param name="builder">The application builder.</param>
        /// <returns>The same builder.</returns>
        internal IApplicationBuilder ConfigureApp(IApplicationBuilder builder)
        {
            AppCalls++;
            return builder;
        }
    }

    /// <summary>Describes which arguments of a call are missing.</summary>
    /// <param name="ReceiverNull">Whether the host builder is missing.</param>
    /// <param name="ServicesNull">Whether the service delegate is missing.</param>
    /// <param name="WebHostNull">Whether the web host delegate is missing.</param>
    /// <param name="AppNull">Whether the application delegate is missing.</param>
    internal sealed record WebHostArguments(bool ReceiverNull, bool ServicesNull, bool WebHostNull, bool AppNull);

    /// <summary>Describes one call.</summary>
    /// <param name="Family">The overload.</param>
    /// <param name="Arguments">The missing arguments.</param>
    /// <param name="Validate">The scope validation flag, for the overloads that take one.</param>
    internal sealed record WebHostCase(WebHostFamily Family, WebHostArguments Arguments, bool Validate);

    /// <summary>Holds everything a call receives.</summary>
    /// <param name="Receiver">The host builder.</param>
    /// <param name="ConfigureServices">The service delegate.</param>
    /// <param name="ConfigureWebHost">The web host delegate.</param>
    /// <param name="ConfigureApp">The application delegate.</param>
    /// <param name="Validate">The scope validation flag.</param>
    internal sealed record WebHostInputs(
        IHostBuilder? Receiver,
        Action<WebHostBuilderContext, IServiceCollection>? ConfigureServices,
        Func<IWebHostBuilder, IWebHostBuilder>? ConfigureWebHost,
        Func<IApplicationBuilder, IApplicationBuilder>? ConfigureApp,
        bool Validate);
}
