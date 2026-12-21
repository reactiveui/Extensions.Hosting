// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

extern alias SqlServer;

using System.Runtime.CompilerServices;
using CsCheck;
using static ReactiveUI.Hosting.Extensions.DataLogging.Tests.EntityFrameworkRegistrationModel;
using SqlServerExtensions = SqlServer::ReactiveUI.Hosting.Extensions.Identity.EntityFrameworkCore.HostBuilderEntityFrameworkCoreExtensions;

namespace ReactiveUI.Hosting.Extensions.DataLogging.Tests;

/// <summary>Property checks for the SQL Server registration and configuration extensions.</summary>
public partial class EntityFrameworkCoreExtensionsTests
{
    /// <summary>The configuration section that holds connection strings.</summary>
    private const string ConnectionStringsKeyPrefix = "ConnectionStrings:";

    /// <summary>Generates connection string names that differ only by letter case, and blank and missing names.</summary>
    private static readonly Gen<string?> _lookupNames = Gen.OneOf(
        Gen.String[Gen.Char["aAbB"], 1, 2].Select(static name => (string?)name),
        Gen.String[Gen.Char[" \t"], 0, 2].Select(static name => (string?)name),
        Gen.Bool.Select(static ignored => (string?)null));

    /// <summary>Generates the values a layered configuration may hold for a connection string.</summary>
    private static readonly Gen<string?> _configuredValues = Gen.OneOf(
        Gen.String[Gen.Char.AlphaNumeric, 1, 5].Select(static value => (string?)value),
        Gen.String[Gen.Char[" \t"], 0, 2].Select(static value => (string?)value),
        Gen.Bool.Select(static ignored => (string?)null));

    /// <summary>Generates the layers of a configuration, each one writing a connection string under a name that may differ in letter case.</summary>
    private static readonly Gen<List<(string Name, string? Value)>> _configurationLayers = Gen.Select(
        Gen.String[Gen.Char["aAbB"], 1, 2],
        _configuredValues).List[0, 4];

    /// <summary>Verifies every SQL Server registration overload against the documented argument rules, the lifetime it registers, the factory it uses and the connection string it passes on.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AddSqlServer_AnyOverloadAndArguments_RegistersContextAsDocumented() =>
        await Assert.That(static () => Cases.Sample(SqlServerRegistrationSatisfiesModel, iter: RegistrationIterations)).ThrowsNothing();

    /// <summary>Verifies <c>HasConnectionString</c> finds the last layer that writes the name in any letter case, treats a blank value as missing, and rejects a missing configuration.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task HasConnectionString_AnyLayersAndName_FollowsTheLastLayerThatWritesTheName() =>
        await Assert.That(static () => Gen.Select(_configurationLayers, _lookupNames)
            .Sample(static pair => HasConnectionStringMatchesModel(pair.Item1, pair.Item2))).ThrowsNothing();

    /// <summary>Verifies <c>GetRequiredConnectionString</c> returns the last layer that writes the name, rejects a blank value, a blank name and a missing configuration.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetRequiredConnectionString_AnyLayersAndName_FollowsTheLastLayerThatWritesTheName() =>
        await Assert.That(static () => Gen.Select(_configurationLayers, _lookupNames)
            .Sample(static pair => GetRequiredConnectionStringMatchesModel(pair.Item1, pair.Item2))).ThrowsNothing();

    /// <summary>Verifies a missing configuration is rejected by both configuration extensions.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ConfigurationExtensions_MissingConfiguration_ThrowArgumentNull() =>
        await Assert.That(static () => _lookupNames.Sample(MissingConfigurationIsRejected)).ThrowsNothing();

    /// <summary>Verifies every <c>UseWebHostServices</c> overload of the SQL Server package rejects missing arguments, runs each delegate once, and validates scopes only when asked.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SqlServer_UseWebHostServices_AnyOverload_ConfiguresTheHostAsDocumented() =>
        await Assert.That(static () => WebHostServicesModel.Cases.SampleAsync(SqlServerWebHostSatisfiesModel, iter: WebHostIterations, threads: 1)).ThrowsNothing();

    /// <summary>Verifies a missing service delegate is rejected when the SQL Server overload is called, not when the host is built.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SqlServer_UseWebHostServices_MissingServicesDelegate_ThrowsWhenCalled() =>
        await Assert.That(static () => SqlServerExtensions.UseWebHostServices(CreateWebHostBuilder(), null!)).Throws<ArgumentNullException>();

    /// <summary>Verifies a configured connection string that is present but blank is rejected when the SQL Server overload is called, not when the context is first resolved.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SqlServer_AddSqlServerDbContext_BlankConfiguredValue_ThrowsWhenCalled() =>
        await Assert.That(static () => SqlServerExtensions.AddSqlServerDbContext(
            new ServiceCollection(),
            new ConfigurationBuilder().AddInMemoryCollection([new("ConnectionStrings:Default", " ")]).Build(),
            "Default",
            static (IServiceProvider _, DbContextOptions<SqlServerIdentityContext> options) => new SqlServerIdentityContext(options))).Throws<InvalidOperationException>();

    /// <summary>Checks one SQL Server registration call.</summary>
    /// <param name="registration">The registration call.</param>
    /// <returns>true when the call matches the model.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool SqlServerRegistrationSatisfiesModel(RegistrationCase registration) =>
        Satisfies<SqlServerIdentityContext>(
            registration,
            InvokeSqlServer,
            SqlServerProviderName,
            static options => new SqlServerIdentityContext(options),
            _addTestUserIdentity);

    /// <summary>Checks <c>HasConnectionString</c> against the last layer that writes the name.</summary>
    /// <param name="layers">The configuration layers.</param>
    /// <param name="name">The name to look up.</param>
    /// <returns>true when the result matches the model.</returns>
    private static bool HasConnectionStringMatchesModel(List<(string Name, string? Value)> layers, string? name) =>
        SqlServerExtensions.HasConnectionString(CreateLayeredConfiguration(layers), name!) == !string.IsNullOrWhiteSpace(LastWrittenValue(layers, name));

    /// <summary>Checks <c>GetRequiredConnectionString</c> against the last layer that writes the name.</summary>
    /// <param name="layers">The configuration layers.</param>
    /// <param name="name">The name to look up.</param>
    /// <returns>true when the result or the exception matches the model.</returns>
    private static bool GetRequiredConnectionStringMatchesModel(List<(string Name, string? Value)> layers, string? name)
    {
        var configuration = CreateLayeredConfiguration(layers);
        string? value = null;
        var thrown = Record(() => value = SqlServerExtensions.GetRequiredConnectionString(configuration, name!));

        var expected = LastWrittenValue(layers, name);
        if (name is null)
        {
            return thrown is ArgumentNullException;
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            return thrown is ArgumentException && thrown is not ArgumentNullException;
        }

        return string.IsNullOrWhiteSpace(expected)
            ? thrown is InvalidOperationException
            : thrown is null && value == expected;
    }

    /// <summary>Checks the extensions reject a missing configuration.</summary>
    /// <param name="name">The name to look up.</param>
    /// <returns>true when both extensions throw an argument null exception.</returns>
    private static bool MissingConfigurationIsRejected(string? name) =>
        Record(() => SqlServerExtensions.HasConnectionString(null!, name!)) is ArgumentNullException
            && Record(() => SqlServerExtensions.GetRequiredConnectionString(null!, name!)) is ArgumentNullException;

    /// <summary>Builds a configuration from layers, later layers overriding earlier ones.</summary>
    /// <param name="layers">The layers, each writing one connection string.</param>
    /// <returns>The configuration.</returns>
    private static IConfiguration CreateLayeredConfiguration(List<(string Name, string? Value)> layers)
    {
        var builder = new ConfigurationBuilder();
        foreach (var (name, value) in layers)
        {
            _ = builder.AddInMemoryCollection([new KeyValuePair<string, string?>(ConnectionStringsKeyPrefix + name, value)]);
        }

        return builder.Build();
    }

    /// <summary>Finds the value the last layer writing the name sets, ignoring letter case.</summary>
    /// <param name="layers">The layers.</param>
    /// <param name="name">The name to look up.</param>
    /// <returns>The value, or null when no layer writes the name.</returns>
    private static string? LastWrittenValue(List<(string Name, string? Value)> layers, string? name)
    {
        string? value = null;
        foreach (var layer in layers)
        {
            if (string.Equals(layer.Name, name, StringComparison.OrdinalIgnoreCase))
            {
                value = layer.Value;
            }
        }

        return value;
    }

    /// <summary>Checks one <c>UseWebHostServices</c> call.</summary>
    /// <param name="webHostCase">The call.</param>
    /// <returns>A task that completes with true when the call matches the model.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static Task<bool> SqlServerWebHostSatisfiesModel(WebHostServicesModel.WebHostCase webHostCase) =>
        WebHostServicesModel.SatisfiesAsync(webHostCase, InvokeSqlServerWebHost);

    /// <summary>Calls the <c>UseWebHostServices</c> overload of the SQL Server package that a family selects.</summary>
    /// <param name="family">The family.</param>
    /// <param name="inputs">The call inputs.</param>
    /// <returns>The host builder the overload returned.</returns>
    private static IHostBuilder InvokeSqlServerWebHost(WebHostServicesModel.WebHostFamily family, WebHostServicesModel.WebHostInputs inputs) => family switch
    {
        WebHostServicesModel.WebHostFamily.Services => SqlServerExtensions.UseWebHostServices(inputs.Receiver!, inputs.ConfigureServices!),
        WebHostServicesModel.WebHostFamily.ServicesWithValidation => SqlServerExtensions.UseWebHostServices(inputs.Receiver!, inputs.ConfigureServices!, inputs.Validate),
        WebHostServicesModel.WebHostFamily.ServicesAndWebHost => SqlServerExtensions.UseWebHostServices(inputs.Receiver!, inputs.ConfigureServices!, inputs.ConfigureWebHost!),
        WebHostServicesModel.WebHostFamily.ServicesAndWebHostWithValidation => SqlServerExtensions.UseWebHostServices(
            inputs.Receiver!,
            inputs.ConfigureServices!,
            inputs.ConfigureWebHost!,
            inputs.Validate),
        WebHostServicesModel.WebHostFamily.ServicesWebHostAndApp => SqlServerExtensions.UseWebHostServices(
            inputs.Receiver!,
            inputs.ConfigureServices!,
            inputs.ConfigureWebHost!,
            inputs.ConfigureApp!),
        _ => SqlServerExtensions.UseWebHostServices(
            inputs.Receiver!,
            inputs.ConfigureServices!,
            inputs.ConfigureWebHost!,
            inputs.ConfigureApp!,
            inputs.Validate),
    };

    /// <summary>Calls the SQL Server overload a family selects.</summary>
    /// <param name="family">The family.</param>
    /// <param name="inputs">The call inputs.</param>
    /// <returns>What the overload returned.</returns>
    private static object? InvokeSqlServer(RegistrationFamily family, RegistrationInputs<SqlServerIdentityContext> inputs) => family switch
    {
        RegistrationFamily.ServicesConfiguration => SqlServerExtensions.AddSqlServerDbContext(inputs.Receivers.Services!, inputs.Receivers.Configuration!, inputs.Name!, inputs.Factory!),
        RegistrationFamily.ServicesConfigurationWithLifetime => SqlServerExtensions.AddSqlServerDbContext(
            inputs.Receivers.Services!,
            inputs.Receivers.Configuration!,
            inputs.Name!,
            inputs.Factory!,
            inputs.Lifetime),
        RegistrationFamily.ConnectionString => SqlServerExtensions.AddSqlServerDbContextWithConnectionString(inputs.Receivers.Services!, inputs.Name!, inputs.Factory!),
        RegistrationFamily.ConnectionStringWithLifetime => SqlServerExtensions.AddSqlServerDbContextWithConnectionString(
            inputs.Receivers.Services!,
            inputs.Name!,
            inputs.Factory!,
            inputs.Lifetime),
        RegistrationFamily.BuilderContext => SqlServerExtensions.AddSqlServerDbContext(inputs.Receivers.Builder!, inputs.Name!, inputs.Factory!),
        RegistrationFamily.BuilderContextWithLifetime => SqlServerExtensions.AddSqlServerDbContext(inputs.Receivers.Builder!, inputs.Name!, inputs.Factory!, inputs.Lifetime),
        RegistrationFamily.BuilderIdentity => SqlServerExtensions.AddSqlServerWithIdentity(inputs.Receivers.Builder!, inputs.Name!, inputs.Factory!, inputs.Identity!),
        RegistrationFamily.BuilderIdentityWithLifetime => SqlServerExtensions.AddSqlServerWithIdentity(
            inputs.Receivers.Builder!,
            inputs.Name!,
            inputs.Factory!,
            inputs.Identity!,
            inputs.Lifetime),
        RegistrationFamily.ServicesIdentity => SqlServerExtensions.UseEntityFrameworkCoreSqlServer(
            inputs.Receivers.Services!,
            inputs.Receivers.Context!,
            inputs.Name!,
            inputs.Factory!,
            inputs.Identity!),
        _ => SqlServerExtensions.UseEntityFrameworkCoreSqlServer(
            inputs.Receivers.Services!,
            inputs.Receivers.Context!,
            inputs.Name!,
            inputs.Factory!,
            inputs.Identity!,
            inputs.Lifetime),
    };
}
