// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ReactiveUI.Hosting.Extensions.Shared;

/// <summary>Registers an Entity Framework Core context and its Identity stores for one database provider.</summary>
internal static class DbContextRegistration
{
    /// <summary>Registers the provider's options and a typed context factory without replacing an existing context registration.</summary>
    /// <typeparam name="TContext">The Entity Framework Core DbContext type.</typeparam>
    /// <param name="services">The services to configure.</param>
    /// <param name="connectionString">The provider connection string.</param>
    /// <param name="useProvider">Points the options at the database provider with the connection string.</param>
    /// <param name="contextFactory">Creates the context instance from the service provider and typed context options.</param>
    /// <param name="serviceLifetime">The lifetime with which to register the DbContext service.</param>
    internal static void AddContext<TContext>(
        IServiceCollection services,
        string connectionString,
        Action<DbContextOptionsBuilder, string> useProvider,
        Func<IServiceProvider, DbContextOptions<TContext>, TContext> contextFactory,
        ServiceLifetime serviceLifetime)
        where TContext : DbContext
    {
        services.TryAdd(ServiceDescriptor.Describe(
            typeof(TContext),
            serviceProvider => contextFactory(serviceProvider, serviceProvider.GetRequiredService<DbContextOptions<TContext>>()),
            serviceLifetime));
        _ = services.AddDbContext<TContext>(options => useProvider(options, connectionString), serviceLifetime);
    }

    /// <summary>Checks the arguments, then registers the context with a connection string the caller supplies directly.</summary>
    /// <typeparam name="TContext">The Entity Framework Core DbContext type.</typeparam>
    /// <param name="services">The services to configure.</param>
    /// <param name="connectionString">The provider connection string.</param>
    /// <param name="useProvider">Points the options at the database provider with the connection string.</param>
    /// <param name="contextFactory">Creates the context instance from the service provider and typed context options.</param>
    /// <param name="serviceLifetime">The lifetime with which to register the DbContext service.</param>
    /// <returns>The same service collection.</returns>
    /// <exception cref="ArgumentException">Thrown if <paramref name="connectionString"/> is null or consists only of white-space characters.</exception>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="services"/> or <paramref name="contextFactory"/> is null.</exception>
    internal static IServiceCollection AddContextWithConnectionString<TContext>(
        IServiceCollection services,
        string connectionString,
        Action<DbContextOptionsBuilder, string> useProvider,
        Func<IServiceProvider, DbContextOptions<TContext>, TContext> contextFactory,
        ServiceLifetime serviceLifetime)
        where TContext : DbContext
    {
        ArgumentExceptionHelper.ThrowIfNull(services);
        ArgumentExceptionHelper.ThrowIfNull(contextFactory);

        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

        AddContext(services, connectionString, useProvider, contextFactory, serviceLifetime);
        return services;
    }

    /// <summary>Runs the caller's Identity set-up and stores its users and roles in the context.</summary>
    /// <typeparam name="TContext">The Entity Framework Core DbContext type.</typeparam>
    /// <param name="services">The services to configure.</param>
    /// <param name="configureIdentity">Configures Identity services and returns the Identity builder.</param>
    /// <exception cref="InvalidOperationException">Thrown when <paramref name="configureIdentity"/> returns <see langword="null"/>.</exception>
    internal static void AddIdentityStores<TContext>(IServiceCollection services, Func<IServiceCollection, IdentityBuilder> configureIdentity)
        where TContext : DbContext =>
        _ = (configureIdentity(services) ?? throw new InvalidOperationException("The identity configuration delegate must return an IdentityBuilder."))
            .AddEntityFrameworkStores<TContext>();
}
