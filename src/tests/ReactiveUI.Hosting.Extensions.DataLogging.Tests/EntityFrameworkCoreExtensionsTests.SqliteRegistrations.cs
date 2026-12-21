// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

extern alias Sqlite;

using System.Runtime.CompilerServices;
using CsCheck;
using static ReactiveUI.Hosting.Extensions.DataLogging.Tests.EntityFrameworkRegistrationModel;
using SqliteExtensions = Sqlite::ReactiveUI.Hosting.Extensions.Identity.EntityFrameworkCore.HostBuilderEntityFrameworkCoreExtensions;

namespace ReactiveUI.Hosting.Extensions.DataLogging.Tests;

/// <summary>Property checks for the SQLite registration extensions.</summary>
public partial class EntityFrameworkCoreExtensionsTests
{
    /// <summary>The number of generated registrations; each successful one builds a service provider.</summary>
    private const int RegistrationIterations = 60;

    /// <summary>The number of generated host calls; each successful one starts a web host.</summary>
    private const int WebHostIterations = 12;

    /// <summary>Verifies every SQLite registration overload against the documented argument rules, the lifetime it registers, the factory it uses and the connection string it passes on.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AddSqlite_AnyOverloadAndArguments_RegistersContextAsDocumented() =>
        await Assert.That(static () => Cases.Sample(SqliteRegistrationSatisfiesModel, iter: RegistrationIterations)).ThrowsNothing();

    /// <summary>Verifies every <c>UseWebHostServices</c> overload of the SQLite package rejects missing arguments, runs each delegate once, and validates scopes only when asked.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Sqlite_UseWebHostServices_AnyOverload_ConfiguresTheHostAsDocumented() =>
        await Assert.That(static () => WebHostServicesModel.Cases.SampleAsync(SqliteWebHostSatisfiesModel, iter: WebHostIterations, threads: 1)).ThrowsNothing();

    /// <summary>Verifies a missing service delegate is rejected when the SQLite overload is called, not when the host is built.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Sqlite_UseWebHostServices_MissingServicesDelegate_ThrowsWhenCalled() =>
        await Assert.That(static () => SqliteExtensions.UseWebHostServices(CreateWebHostBuilder(), null!)).Throws<ArgumentNullException>();

    /// <summary>Verifies a configured connection string that is present but blank is rejected when the SQLite overload is called, not when the context is first resolved.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Sqlite_AddSqliteDbContext_BlankConfiguredValue_ThrowsWhenCalled() =>
        await Assert.That(static () => SqliteExtensions.AddSqliteDbContext(
            new ServiceCollection(),
            new ConfigurationBuilder().AddInMemoryCollection([new("ConnectionStrings:Default", " ")]).Build(),
            "Default",
            static (IServiceProvider _, DbContextOptions<SqliteIdentityContext> options) => new SqliteIdentityContext(options))).Throws<InvalidOperationException>();

    /// <summary>Checks one registration call.</summary>
    /// <param name="registration">The registration call.</param>
    /// <returns>true when the call matches the model.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool SqliteRegistrationSatisfiesModel(RegistrationCase registration) =>
        Satisfies<SqliteIdentityContext>(
            registration,
            InvokeSqlite,
            SqliteProviderName,
            static options => new SqliteIdentityContext(options),
            _addTestUserIdentity);

    /// <summary>Checks one <c>UseWebHostServices</c> call.</summary>
    /// <param name="webHostCase">The call.</param>
    /// <returns>A task that completes with true when the call matches the model.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static Task<bool> SqliteWebHostSatisfiesModel(WebHostServicesModel.WebHostCase webHostCase) =>
        WebHostServicesModel.SatisfiesAsync(webHostCase, InvokeSqliteWebHost);

    /// <summary>Calls the <c>UseWebHostServices</c> overload of the SQLite package that a family selects.</summary>
    /// <param name="family">The family.</param>
    /// <param name="inputs">The call inputs.</param>
    /// <returns>The host builder the overload returned.</returns>
    private static IHostBuilder InvokeSqliteWebHost(WebHostServicesModel.WebHostFamily family, WebHostServicesModel.WebHostInputs inputs) => family switch
    {
        WebHostServicesModel.WebHostFamily.Services => SqliteExtensions.UseWebHostServices(inputs.Receiver!, inputs.ConfigureServices!),
        WebHostServicesModel.WebHostFamily.ServicesWithValidation => SqliteExtensions.UseWebHostServices(inputs.Receiver!, inputs.ConfigureServices!, inputs.Validate),
        WebHostServicesModel.WebHostFamily.ServicesAndWebHost => SqliteExtensions.UseWebHostServices(inputs.Receiver!, inputs.ConfigureServices!, inputs.ConfigureWebHost!),
        WebHostServicesModel.WebHostFamily.ServicesAndWebHostWithValidation => SqliteExtensions.UseWebHostServices(
            inputs.Receiver!,
            inputs.ConfigureServices!,
            inputs.ConfigureWebHost!,
            inputs.Validate),
        WebHostServicesModel.WebHostFamily.ServicesWebHostAndApp => SqliteExtensions.UseWebHostServices(
            inputs.Receiver!,
            inputs.ConfigureServices!,
            inputs.ConfigureWebHost!,
            inputs.ConfigureApp!),
        _ => SqliteExtensions.UseWebHostServices(
            inputs.Receiver!,
            inputs.ConfigureServices!,
            inputs.ConfigureWebHost!,
            inputs.ConfigureApp!,
            inputs.Validate),
    };

    /// <summary>Calls the SQLite overload a family selects.</summary>
    /// <param name="family">The family.</param>
    /// <param name="inputs">The call inputs.</param>
    /// <returns>What the overload returned.</returns>
    private static object? InvokeSqlite(RegistrationFamily family, RegistrationInputs<SqliteIdentityContext> inputs) => family switch
    {
        RegistrationFamily.ServicesConfiguration => SqliteExtensions.AddSqliteDbContext(inputs.Receivers.Services!, inputs.Receivers.Configuration!, inputs.Name!, inputs.Factory!),
        RegistrationFamily.ServicesConfigurationWithLifetime => SqliteExtensions.AddSqliteDbContext(
            inputs.Receivers.Services!,
            inputs.Receivers.Configuration!,
            inputs.Name!,
            inputs.Factory!,
            inputs.Lifetime),
        RegistrationFamily.ConnectionString => SqliteExtensions.AddSqliteDbContextWithConnectionString(inputs.Receivers.Services!, inputs.Name!, inputs.Factory!),
        RegistrationFamily.ConnectionStringWithLifetime => SqliteExtensions.AddSqliteDbContextWithConnectionString(
            inputs.Receivers.Services!,
            inputs.Name!,
            inputs.Factory!,
            inputs.Lifetime),
        RegistrationFamily.BuilderContext => SqliteExtensions.AddSqliteDbContext(inputs.Receivers.Builder!, inputs.Name!, inputs.Factory!),
        RegistrationFamily.BuilderContextWithLifetime => SqliteExtensions.AddSqliteDbContext(inputs.Receivers.Builder!, inputs.Name!, inputs.Factory!, inputs.Lifetime),
        RegistrationFamily.BuilderIdentity => SqliteExtensions.AddSqliteWithIdentity(inputs.Receivers.Builder!, inputs.Name!, inputs.Factory!, inputs.Identity!),
        RegistrationFamily.BuilderIdentityWithLifetime => SqliteExtensions.AddSqliteWithIdentity(
            inputs.Receivers.Builder!,
            inputs.Name!,
            inputs.Factory!,
            inputs.Identity!,
            inputs.Lifetime),
        RegistrationFamily.ServicesIdentity => SqliteExtensions.UseEntityFrameworkCoreSqlite(
            inputs.Receivers.Services!,
            inputs.Receivers.Context!,
            inputs.Name!,
            inputs.Factory!,
            inputs.Identity!),
        _ => SqliteExtensions.UseEntityFrameworkCoreSqlite(
            inputs.Receivers.Services!,
            inputs.Receivers.Context!,
            inputs.Name!,
            inputs.Factory!,
            inputs.Identity!,
            inputs.Lifetime),
    };
}
