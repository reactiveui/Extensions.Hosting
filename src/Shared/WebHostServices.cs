// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace ReactiveUI.Hosting.Extensions.Shared;

/// <summary>Adds an ASP.NET Core web host with an empty request pipeline to a generic host.</summary>
internal static class WebHostServices
{
    /// <summary>Gets a web host step that leaves the builder as it is.</summary>
    internal static Func<IWebHostBuilder, IWebHostBuilder> SameWebHost { get; } = static webHost => webHost;

    /// <summary>Gets an application step that leaves the pipeline empty.</summary>
    internal static Func<IApplicationBuilder, IApplicationBuilder> SameApp { get; } = static app => app;

    /// <summary>Gets a request handler that answers every request with an empty response.</summary>
    private static RequestDelegate EmptyResponse { get; } = static _ => Task.CompletedTask;

    /// <summary>Configures the web host defaults, then the caller's web host, application and services.</summary>
    /// <param name="hostBuilder">The host builder to configure.</param>
    /// <param name="configureServices">Registers the web host's services.</param>
    /// <param name="configureWebHost">Configures the web host builder.</param>
    /// <param name="configureApp">Configures the application pipeline.</param>
    /// <param name="validateScopes"><see langword="true"/> to validate service scopes.</param>
    /// <returns>The same host builder.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="hostBuilder"/> or a delegate argument is null.</exception>
    internal static IHostBuilder Use(
        IHostBuilder hostBuilder,
        Action<WebHostBuilderContext, IServiceCollection> configureServices,
        Func<IWebHostBuilder, IWebHostBuilder> configureWebHost,
        Func<IApplicationBuilder, IApplicationBuilder> configureApp,
        bool validateScopes)
    {
        ArgumentExceptionHelper.ThrowIfNull(hostBuilder);
        ArgumentExceptionHelper.ThrowIfNull(configureServices);
        ArgumentExceptionHelper.ThrowIfNull(configureWebHost);
        ArgumentExceptionHelper.ThrowIfNull(configureApp);

        return hostBuilder.ConfigureWebHostDefaults(webBuilder =>
            configureWebHost(webBuilder)
                .UseDefaultServiceProvider(options => options.ValidateScopes = validateScopes)

                // The empty pipeline makes the web host create its application service provider.
                .Configure(app => configureApp(app).Run(EmptyResponse))
                .ConfigureServices(configureServices));
    }
}
