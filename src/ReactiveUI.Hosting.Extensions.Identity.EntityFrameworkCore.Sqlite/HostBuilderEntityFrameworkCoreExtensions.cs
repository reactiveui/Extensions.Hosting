// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Data.Common;
using System.Runtime.CompilerServices;
using System.Text;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace ReactiveUI.Hosting.Extensions.Identity.EntityFrameworkCore;

/// <summary>Provides extension methods for configuring Entity Framework Core with SQLite and web host services on host and service builders.</summary>
/// <remarks>These extensions simplify the setup of Entity Framework Core with SQLite and ASP.NET Core Identity in
/// .NET host-based applications. They also provide utilities for configuring web host services and customizing the web
/// host and application pipeline during host building. All methods are intended to be used during application startup
/// configuration.</remarks>
public static partial class HostBuilderEntityFrameworkCoreExtensions
{
    /// <summary>Points context options at Sqlite with a connection string.</summary>
    private static readonly Action<DbContextOptionsBuilder, string> _useSqlite =
        static (options, connectionString) => options.UseSqlite(connectionString);

    /// <summary>Creates a SQLite connection string for an in-memory database.</summary>
    /// <returns>A SQLite connection string for an in-memory database.</returns>
    /// <remarks>In-memory SQLite databases are useful for testing scenarios where you need a fast,
    /// isolated database that doesn't persist to disk. Note that in-memory databases only persist
    /// as long as the connection remains open.</remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string CreateInMemoryConnectionString() =>
        CreateInMemoryConnectionString(null);

    /// <summary>Provides extension members for this receiver.</summary>
    /// <param name="builder">The receiver instance.</param>
    extension(IHostApplicationBuilder builder)
    {

        /// <summary>Configures Entity Framework Core with SQLite using the IHostApplicationBuilder pattern.</summary>
        /// <typeparam name="TContext">The type of the Entity Framework Core DbContext to use for data access.</typeparam>
        /// <param name="connectionStringName">The name of the connection string in the configuration. Cannot be null or whitespace.</param>
        /// <param name="contextFactory">Creates the context instance from the service provider and typed context options.</param>
        /// <returns>The same IHostApplicationBuilder instance so that additional calls can be chained.</returns>
        /// <remarks>This method provides integration with the modern IHostApplicationBuilder pattern
        /// introduced in .NET 7+. It registers the DbContext with SQLite using the connection string
        /// from configuration.</remarks>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IHostApplicationBuilder AddSqliteDbContext<TContext>(
            string connectionStringName,
            Func<IServiceProvider, DbContextOptions<TContext>, TContext> contextFactory)
            where TContext : DbContext =>
            builder.AddSqliteDbContext(connectionStringName, contextFactory, ServiceLifetime.Scoped);

        /// <summary>Configures Entity Framework Core with SQLite and an explicit service lifetime.</summary>
        /// <typeparam name="TContext">The Entity Framework Core DbContext type.</typeparam>
        /// <param name="connectionStringName">The configured connection string name.</param>
        /// <param name="contextFactory">Creates the context instance from the service provider and typed context options.</param>
        /// <param name="serviceLifetime">The lifetime with which to register the DbContext service.</param>
        /// <returns>The same IHostApplicationBuilder instance so that additional calls can be chained.</returns>
        /// <exception cref="ArgumentException">Thrown if connectionStringName is null or consists only of white-space characters.</exception>
        /// <exception cref="InvalidOperationException">Thrown if the specified connection string is missing from the configuration or is blank.</exception>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="builder"/> or <paramref name="contextFactory"/> is null.</exception>
        public IHostApplicationBuilder AddSqliteDbContext<TContext>(
            string connectionStringName,
            Func<IServiceProvider, DbContextOptions<TContext>, TContext> contextFactory,
            ServiceLifetime serviceLifetime)
            where TContext : DbContext
        {
            ArgumentExceptionHelper.ThrowIfNull(builder);
            ArgumentExceptionHelper.ThrowIfNull(contextFactory);

            ArgumentException.ThrowIfNullOrWhiteSpace(connectionStringName);

            var conString = RequireConnectionString(builder.Configuration, connectionStringName);
            DbContextRegistration.AddContext(builder.Services, conString, _useSqlite, contextFactory, serviceLifetime);
            return builder;
        }

        /// <summary>Configures Entity Framework Core with SQLite and ASP.NET Core Identity using IHostApplicationBuilder.</summary>
        /// <typeparam name="TContext">The type of the Entity Framework Core DbContext to use for data access.</typeparam>
        /// <param name="connectionStringName">The name of the connection string in the configuration. Cannot be null or whitespace.</param>
        /// <param name="contextFactory">Creates the context instance from the service provider and typed context options.</param>
        /// <param name="configureIdentity">Configures Identity services and returns the Identity builder to attach Entity Framework stores to.</param>
        /// <returns>The same IHostApplicationBuilder instance so that additional calls can be chained.</returns>
        /// <remarks>This method provides integration with the modern IHostApplicationBuilder pattern and
        /// sets up both Entity Framework Core and ASP.NET Core Identity with caller-provided identity configuration.</remarks>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IHostApplicationBuilder AddSqliteWithIdentity<TContext>(
            string connectionStringName,
            Func<IServiceProvider, DbContextOptions<TContext>, TContext> contextFactory,
            Func<IServiceCollection, IdentityBuilder> configureIdentity)
            where TContext : DbContext =>
            builder.AddSqliteWithIdentity(connectionStringName, contextFactory, configureIdentity, ServiceLifetime.Scoped);

        /// <summary>Configures SQLite and Identity with an explicit service lifetime.</summary>
        /// <typeparam name="TContext">The Entity Framework Core DbContext type.</typeparam>
        /// <param name="connectionStringName">The configured connection string name.</param>
        /// <param name="contextFactory">Creates the context instance from the service provider and typed context options.</param>
        /// <param name="configureIdentity">Configures Identity services and returns the Identity builder to attach Entity Framework stores to.</param>
        /// <param name="serviceLifetime">The lifetime with which to register the DbContext service.</param>
        /// <returns>The same IHostApplicationBuilder instance so that additional calls can be chained.</returns>
        /// <exception cref="ArgumentException">Thrown if connectionStringName is null or consists only of white-space characters.</exception>
        /// <exception cref="InvalidOperationException">Thrown if the specified connection string is missing from the configuration or is blank.</exception>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="builder"/> or <paramref name="contextFactory"/> or <paramref name="configureIdentity"/> is null.</exception>
        public IHostApplicationBuilder AddSqliteWithIdentity<TContext>(
            string connectionStringName,
            Func<IServiceProvider, DbContextOptions<TContext>, TContext> contextFactory,
            Func<IServiceCollection, IdentityBuilder> configureIdentity,
            ServiceLifetime serviceLifetime)
            where TContext : DbContext
        {
            ArgumentExceptionHelper.ThrowIfNull(builder);
            ArgumentExceptionHelper.ThrowIfNull(contextFactory);
            ArgumentExceptionHelper.ThrowIfNull(configureIdentity);

            ArgumentException.ThrowIfNullOrWhiteSpace(connectionStringName);

            var conString = RequireConnectionString(builder.Configuration, connectionStringName);
            DbContextRegistration.AddContext(builder.Services, conString, _useSqlite, contextFactory, serviceLifetime);
            DbContextRegistration.AddIdentityStores<TContext>(builder.Services, configureIdentity);
            return builder;
        }
    }

    /// <summary>Provides extension members for this receiver.</summary>
    /// <param name="services">The receiver instance.</param>
    extension(IServiceCollection services)
    {

        /// <summary>Configures Entity Framework Core with a SQLite provider and caller-provided Identity services.</summary>
        /// <typeparam name="TContext">The type of the Entity Framework Core DbContext to use for data access.</typeparam>
        /// <param name="context">The web host builder context containing configuration and environment information. Cannot be null.</param>
        /// <param name="connectionStringName">The name of the connection string in the configuration to use for the SQLite database. Cannot be null or
        /// whitespace.</param>
        /// <param name="contextFactory">Creates the context instance from the service provider and typed context options.</param>
        /// <param name="configureIdentity">Configures Identity services and returns the Identity builder to attach Entity Framework stores to.</param>
        /// <returns>The same IServiceCollection instance so that additional calls can be chained.</returns>
        /// <remarks>This method registers the DbContext with the SQLite provider and configures ASP.NET Core
        /// Identity using the supplied callback. It is typically called during application startup to enable
        /// authentication and authorization using SQLite as the backing store.</remarks>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IServiceCollection UseEntityFrameworkCoreSqlite<TContext>(
            WebHostBuilderContext context,
            string connectionStringName,
            Func<IServiceProvider, DbContextOptions<TContext>, TContext> contextFactory,
            Func<IServiceCollection, IdentityBuilder> configureIdentity)
            where TContext : DbContext =>
            services.UseEntityFrameworkCoreSqlite(
                context,
                connectionStringName,
                contextFactory,
                configureIdentity,
                ServiceLifetime.Scoped);

        /// <summary>Configures SQLite and Identity with an explicit service lifetime.</summary>
        /// <typeparam name="TContext">The Entity Framework Core DbContext type.</typeparam>
        /// <param name="context">The web host builder context.</param>
        /// <param name="connectionStringName">The configured connection string name.</param>
        /// <param name="contextFactory">Creates the context instance from the service provider and typed context options.</param>
        /// <param name="configureIdentity">Configures Identity services and returns the Identity builder to attach Entity Framework stores to.</param>
        /// <param name="serviceLifetime">The lifetime with which to register the DbContext service.</param>
        /// <returns>The same IServiceCollection instance so that additional calls can be chained.</returns>
        /// <exception cref="ArgumentException">Thrown if connectionStringName is null or consists only of white-space characters.</exception>
        /// <exception cref="InvalidOperationException">Thrown if the specified connection string is missing from the configuration or is blank.</exception>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="services"/> or <paramref name="context"/> or <paramref name="contextFactory"/>
        /// or <paramref name="configureIdentity"/> is null.</exception>
        public IServiceCollection UseEntityFrameworkCoreSqlite<TContext>(
            WebHostBuilderContext context,
            string connectionStringName,
            Func<IServiceProvider, DbContextOptions<TContext>, TContext> contextFactory,
            Func<IServiceCollection, IdentityBuilder> configureIdentity,
            ServiceLifetime serviceLifetime)
            where TContext : DbContext
        {
            ArgumentExceptionHelper.ThrowIfNull(services);
            ArgumentExceptionHelper.ThrowIfNull(context);
            ArgumentExceptionHelper.ThrowIfNull(contextFactory);
            ArgumentExceptionHelper.ThrowIfNull(configureIdentity);

            ArgumentException.ThrowIfNullOrWhiteSpace(connectionStringName);

            var conString = RequireConnectionString(context.Configuration, connectionStringName);
            DbContextRegistration.AddContext(services, conString, _useSqlite, contextFactory, serviceLifetime);
            DbContextRegistration.AddIdentityStores<TContext>(services, configureIdentity);
            return services;
        }

        /// <summary>Configures Entity Framework Core with SQLite for the specified DbContext without ASP.NET Core Identity.</summary>
        /// <typeparam name="TContext">The type of the Entity Framework Core DbContext to use for data access.</typeparam>
        /// <param name="configuration">The configuration instance containing the connection string. Cannot be null.</param>
        /// <param name="connectionStringName">The name of the connection string in the configuration. Cannot be null or whitespace.</param>
        /// <param name="contextFactory">Creates the context instance from the service provider and typed context options.</param>
        /// <returns>The same IServiceCollection instance so that additional calls can be chained.</returns>
        /// <remarks>Use this method when you need Entity Framework Core with SQLite but do not require
        /// ASP.NET Core Identity services. This is useful for applications that handle authentication externally or
        /// do not need user management.</remarks>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IServiceCollection AddSqliteDbContext<TContext>(
            IConfiguration configuration,
            string connectionStringName,
            Func<IServiceProvider, DbContextOptions<TContext>, TContext> contextFactory)
            where TContext : DbContext =>
            services.AddSqliteDbContext(
                configuration,
                connectionStringName,
                contextFactory,
                ServiceLifetime.Scoped);

        /// <summary>Configures a SQLite DbContext with an explicit service lifetime.</summary>
        /// <typeparam name="TContext">The Entity Framework Core DbContext type.</typeparam>
        /// <param name="configuration">The application configuration.</param>
        /// <param name="connectionStringName">The configured connection string name.</param>
        /// <param name="contextFactory">Creates the context instance from the service provider and typed context options.</param>
        /// <param name="serviceLifetime">The lifetime with which to register the DbContext service.</param>
        /// <returns>The same IServiceCollection instance so that additional calls can be chained.</returns>
        /// <exception cref="ArgumentException">Thrown if connectionStringName is null or consists only of white-space characters.</exception>
        /// <exception cref="InvalidOperationException">Thrown if the specified connection string is missing from the configuration or is blank.</exception>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="services"/> or <paramref name="configuration"/> or <paramref name="contextFactory"/> is null.</exception>
        public IServiceCollection AddSqliteDbContext<TContext>(
            IConfiguration configuration,
            string connectionStringName,
            Func<IServiceProvider, DbContextOptions<TContext>, TContext> contextFactory,
            ServiceLifetime serviceLifetime)
            where TContext : DbContext
        {
            ArgumentExceptionHelper.ThrowIfNull(services);
            ArgumentExceptionHelper.ThrowIfNull(configuration);
            ArgumentExceptionHelper.ThrowIfNull(contextFactory);

            ArgumentException.ThrowIfNullOrWhiteSpace(connectionStringName);

            var conString = RequireConnectionString(configuration, connectionStringName);
            DbContextRegistration.AddContext(services, conString, _useSqlite, contextFactory, serviceLifetime);
            return services;
        }

        /// <summary>Configures Entity Framework Core with SQLite for the specified DbContext using a direct connection string.</summary>
        /// <typeparam name="TContext">The type of the Entity Framework Core DbContext to use for data access.</typeparam>
        /// <param name="connectionString">The SQLite connection string. Cannot be null or whitespace.</param>
        /// <param name="contextFactory">Creates the context instance from the service provider and typed context options.</param>
        /// <returns>The same IServiceCollection instance so that additional calls can be chained.</returns>
        /// <remarks>Use this overload when you have a connection string available directly rather than from
        /// configuration. This is useful for testing scenarios or when connection strings are obtained from
        /// other sources such as environment variables or secret managers.</remarks>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IServiceCollection AddSqliteDbContextWithConnectionString<TContext>(
            string connectionString,
            Func<IServiceProvider, DbContextOptions<TContext>, TContext> contextFactory)
            where TContext : DbContext =>
            services.AddSqliteDbContextWithConnectionString(
                connectionString,
                contextFactory,
                ServiceLifetime.Scoped);

        /// <summary>Configures a SQLite DbContext from a connection string with an explicit lifetime.</summary>
        /// <typeparam name="TContext">The Entity Framework Core DbContext type.</typeparam>
        /// <param name="connectionString">The SQLite connection string.</param>
        /// <param name="contextFactory">Creates the context instance from the service provider and typed context options.</param>
        /// <param name="serviceLifetime">The lifetime with which to register the DbContext service.</param>
        /// <returns>The same IServiceCollection instance so that additional calls can be chained.</returns>
        /// <exception cref="ArgumentException">Thrown if connectionString is null or consists only of white-space characters.</exception>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="services"/> or <paramref name="contextFactory"/> is null.</exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IServiceCollection AddSqliteDbContextWithConnectionString<TContext>(
            string connectionString,
            Func<IServiceProvider, DbContextOptions<TContext>, TContext> contextFactory,
            ServiceLifetime serviceLifetime)
            where TContext : DbContext =>
            DbContextRegistration.AddContextWithConnectionString(services, connectionString, _useSqlite, contextFactory, serviceLifetime);
    }

    /// <summary>Provides a connection string factory for a SQLite database file path.</summary>
    /// <param name="filePath">The absolute or relative database path.</param>
    extension(string filePath)
    {
        /// <summary>Creates a SQLite connection string for a file-based database.</summary>
        /// <returns>A SQLite connection string for the specified file.</returns>
        /// <exception cref="ArgumentException">Thrown when the path is null or whitespace.</exception>
        public string CreateFileConnectionString()
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(filePath);

            return CreateDataSourceConnectionString(filePath, false);
        }
    }

    /// <summary>Provides a connection string factory for a SQLite in-memory database name.</summary>
    /// <param name="databaseName">The in-memory database name, or null to use an isolated in-memory database.</param>
    extension(string? databaseName)
    {
        /// <summary>Creates a SQLite connection string for an in-memory database.</summary>
        /// <returns>A SQLite connection string for an in-memory database.</returns>
        public string CreateInMemoryConnectionString() =>
            string.IsNullOrWhiteSpace(databaseName)
                ? "DataSource=:memory:"
                : CreateDataSourceConnectionString(databaseName, true);
    }

    /// <summary>Reads a configured connection string and rejects one that is missing or blank.</summary>
    /// <param name="configuration">The configuration to read.</param>
    /// <param name="connectionStringName">The connection string name, already checked as not blank.</param>
    /// <returns>The connection string.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the connection string is missing or blank.</exception>
    private static string RequireConnectionString(IConfiguration configuration, string connectionStringName)
    {
        // A blank value would only fail when Entity Framework Core first builds the options, long after registration.
        var connectionString = configuration.GetConnectionString(connectionStringName);
        return string.IsNullOrWhiteSpace(connectionString)
            ? throw new InvalidOperationException($"Connection string '{connectionStringName}' is missing or blank.")
            : connectionString;
    }

    /// <summary>Builds a data source connection string, quoting the value when it holds connection string syntax.</summary>
    /// <param name="dataSource">The file path or in-memory database name.</param>
    /// <param name="sharedMemory">true to select a shared in-memory database.</param>
    /// <returns>The connection string.</returns>
    private static string CreateDataSourceConnectionString(string dataSource, bool sharedMemory)
    {
        var builder = new StringBuilder();
        DbConnectionStringBuilder.AppendKeyValuePair(builder, "DataSource", dataSource);
        return sharedMemory ? builder.Append(";Mode=Memory;Cache=Shared").ToString() : builder.ToString();
    }
}
