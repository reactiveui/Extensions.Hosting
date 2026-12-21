// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using CsCheck;

namespace ReactiveUI.Hosting.Extensions.DataLogging.Tests;

/// <summary>Provides generators, models and checks shared by the SQLite and SQL Server registration properties.</summary>
internal static class EntityFrameworkRegistrationModel
{
    /// <summary>The configuration section that holds connection strings.</summary>
    private const string ConnectionStringsSection = "ConnectionStrings";

    /// <summary>The prefix of a configured name that the lookup never asks for.</summary>
    private const string OtherNamePrefix = "other";

    /// <summary>The weight of the common choices of a generated argument.</summary>
    private const int CommonWeight = 5;

    /// <summary>The weight of the less common choices of a generated argument.</summary>
    private const int UncommonWeight = 2;

    /// <summary>The number of resolutions of a singleton, from two scopes.</summary>
    private const int SingletonCreations = 1;

    /// <summary>The number of resolutions of a scoped service, from two scopes.</summary>
    private const int ScopedCreations = 2;

    /// <summary>The number of resolutions of a transient service, from three requests.</summary>
    private const int TransientCreations = 3;

    /// <summary>The number of generated cases in which one argument is faulty.</summary>
    private const int RareFaultOdds = 10;

    /// <summary>Selects an overload of the registration extensions.</summary>
    internal enum RegistrationFamily
    {
        /// <summary>The service collection overload that reads a connection string from configuration.</summary>
        ServicesConfiguration = 0,

        /// <summary>The same overload with an explicit lifetime.</summary>
        ServicesConfigurationWithLifetime = 1,

        /// <summary>The service collection overload that takes a connection string.</summary>
        ConnectionString = 2,

        /// <summary>The same overload with an explicit lifetime.</summary>
        ConnectionStringWithLifetime = 3,

        /// <summary>The application builder overload that registers a context.</summary>
        BuilderContext = 4,

        /// <summary>The same overload with an explicit lifetime.</summary>
        BuilderContextWithLifetime = 5,

        /// <summary>The application builder overload that registers a context and Identity.</summary>
        BuilderIdentity = 6,

        /// <summary>The same overload with an explicit lifetime.</summary>
        BuilderIdentityWithLifetime = 7,

        /// <summary>The service collection overload that registers a context and Identity from a web host context.</summary>
        ServicesIdentity = 8,

        /// <summary>The same overload with an explicit lifetime.</summary>
        ServicesIdentityWithLifetime = 9,
    }

    /// <summary>Selects what the connection string name argument holds.</summary>
    internal enum NameKind
    {
        /// <summary>No name.</summary>
        Null = 0,

        /// <summary>A blank name.</summary>
        Blank = 1,

        /// <summary>A name that is not in the configuration.</summary>
        Missing = 2,

        /// <summary>A name that is in the configuration.</summary>
        Present = 3,

        /// <summary>A configured name written in different letter case.</summary>
        PresentOtherCase = 4,

        /// <summary>A name that is in the configuration with a blank value; the connection string families receive that blank value.</summary>
        PresentBlankValue = 5,
    }

    /// <summary>Selects what the Identity delegate does.</summary>
    internal enum IdentityKind
    {
        /// <summary>No delegate.</summary>
        Missing = 0,

        /// <summary>A delegate that returns no builder.</summary>
        ReturnsNull = 1,

        /// <summary>A delegate that adds Identity services.</summary>
        Valid = 2,
    }

    /// <summary>Gets the generator of registration calls.</summary>
    internal static Gen<RegistrationCase> Cases { get; } = Gen.Select(
        Gen.Enum<RegistrationFamily>(),
        Gen.Select(
            CreateRareFlag(),
            CreateRareFlag(),
            CreateRareFlag(),
            Gen.Frequency(
                (1, Gen.Const(NameKind.Null)),
                (1, Gen.Const(NameKind.Blank)),
                (1, Gen.Const(NameKind.Missing)),
                (1, Gen.Const(NameKind.PresentBlankValue)),
                (CommonWeight, Gen.Const(NameKind.Present)),
                (UncommonWeight, Gen.Const(NameKind.PresentOtherCase))),
            Gen.Frequency(
                (1, Gen.Const(IdentityKind.Missing)),
                (1, Gen.Const(IdentityKind.ReturnsNull)),
                (CommonWeight + 1, Gen.Const(IdentityKind.Valid))),
            static (receiver, configuration, factory, name, identity) => new RegistrationArguments(receiver, configuration, factory, name, identity)),
        Gen.Select(
            Gen.Enum<ServiceLifetime>(),
            Gen.Int[0, 3].Select(static value => value == 0),
            Gen.Enum<ServiceLifetime>(),
            Gen.String[Gen.Char["abcxyz"], 1, 5],
            Gen.String[Gen.Char.AlphaNumeric, 1, 8],
            Gen.String[Gen.Char[" \t"], 0, 3],
            static (lifetime, preRegistered, preRegisteredLifetime, name, value, blankValue) => new RegistrationEnvironment(lifetime, preRegistered, preRegisteredLifetime, name, value, blankValue)),
        static (family, arguments, environment) => new RegistrationCase(family, arguments, environment));

    /// <summary>Lists the exception types the case may throw, from the documented argument rules.</summary>
    /// <param name="registration">The registration call.</param>
    /// <returns>The exception types, which is empty when the call must succeed.</returns>
    internal static List<Type> ExpectedFaults(RegistrationCase registration)
    {
        var faults = new List<Type>();
        var arguments = registration.Arguments;
        if (arguments.ReceiverNull)
        {
            faults.Add(typeof(ArgumentNullException));
        }

        if (arguments.ConfigurationNull && UsesConfigurationArgument(registration.Family))
        {
            faults.Add(typeof(ArgumentNullException));
        }

        if (arguments.FactoryNull)
        {
            faults.Add(typeof(ArgumentNullException));
        }

        if (IsIdentity(registration.Family) && arguments.Identity == IdentityKind.Missing)
        {
            faults.Add(typeof(ArgumentNullException));
        }

        AddNameFault(faults, registration);
        if (faults.Count == 0 && IsIdentity(registration.Family) && arguments.Identity == IdentityKind.ReturnsNull)
        {
            faults.Add(typeof(InvalidOperationException));
        }

        return faults;
    }

    /// <summary>Checks one registration call against the model.</summary>
    /// <typeparam name="TContext">The context type.</typeparam>
    /// <param name="registration">The registration call.</param>
    /// <param name="invoke">Calls the overload the family selects.</param>
    /// <param name="providerName">The Entity Framework Core provider name the registration must select.</param>
    /// <param name="create">Creates a context from options.</param>
    /// <param name="identity">Adds Identity services for the context.</param>
    /// <returns>true when the outcome and the registered services match the model.</returns>
    internal static bool Satisfies<TContext>(
        RegistrationCase registration,
        Func<RegistrationFamily, RegistrationInputs<TContext>, object?> invoke,
        string providerName,
        Func<DbContextOptions<TContext>, TContext> create,
        Func<IServiceCollection, IdentityBuilder> identity)
        where TContext : DbContext
    {
        var probe = new RegistrationProbe<TContext>(create, identity, registration.Arguments.Identity);
        var setup = CreateSetup(registration, probe);
        object? result = null;
        var thrown = Record(() => result = invoke(registration.Family, setup.Inputs));

        var faults = ExpectedFaults(registration);
        return faults.Count > 0
            ? thrown is not null && faults.Contains(thrown.GetType())
            : thrown is null
                && ReferenceEquals(result, setup.Receiver)
                && RegisteredAsExpected(registration, setup.Services, probe)
                && ContextsBehave(registration, setup.Services, probe, providerName);
    }

    /// <summary>Creates the generator of a flag that is rarely true.</summary>
    /// <returns>The generator.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static Gen<bool> CreateRareFlag() => Gen.Int[0, RareFaultOdds - 1].Select(static value => value == 0);

    /// <summary>Gets the lifetime the call registers the context with when nothing was registered before.</summary>
    /// <param name="registration">The registration call.</param>
    /// <returns>The lifetime.</returns>
    private static ServiceLifetime EffectiveLifetime(RegistrationCase registration) =>
        ((int)registration.Family & 1) == 1 ? registration.Environment.Lifetime : ServiceLifetime.Scoped;

    /// <summary>Gets the lifetime the context ends up with.</summary>
    /// <param name="registration">The registration call.</param>
    /// <returns>The lifetime of the earlier registration when there is one; otherwise, the one the call registers.</returns>
    private static ServiceLifetime ResultingLifetime(RegistrationCase registration) =>
        registration.Environment.PreRegistered ? registration.Environment.PreRegisteredLifetime : EffectiveLifetime(registration);

    /// <summary>Gets whether the family registers Identity stores.</summary>
    /// <param name="family">The family.</param>
    /// <returns>true for the families that take an Identity delegate.</returns>
    private static bool IsIdentity(RegistrationFamily family) =>
        family is RegistrationFamily.BuilderIdentity or RegistrationFamily.BuilderIdentityWithLifetime
            or RegistrationFamily.ServicesIdentity or RegistrationFamily.ServicesIdentityWithLifetime;

    /// <summary>Gets whether the family is called on an application builder.</summary>
    /// <param name="family">The family.</param>
    /// <returns>true for the application builder families.</returns>
    private static bool IsBuilder(RegistrationFamily family) =>
        family is >= RegistrationFamily.BuilderContext and <= RegistrationFamily.BuilderIdentityWithLifetime;

    /// <summary>Gets whether the family takes a configuration or web host context argument.</summary>
    /// <param name="family">The family.</param>
    /// <returns>true when that argument exists.</returns>
    private static bool UsesConfigurationArgument(RegistrationFamily family) =>
        family is RegistrationFamily.ServicesConfiguration or RegistrationFamily.ServicesConfigurationWithLifetime
            or RegistrationFamily.ServicesIdentity or RegistrationFamily.ServicesIdentityWithLifetime;

    /// <summary>Gets whether the family takes a connection string instead of a name.</summary>
    /// <param name="family">The family.</param>
    /// <returns>true for the connection string families.</returns>
    private static bool TakesConnectionString(RegistrationFamily family) =>
        family is RegistrationFamily.ConnectionString or RegistrationFamily.ConnectionStringWithLifetime;

    /// <summary>Adds the fault the name argument causes.</summary>
    /// <param name="faults">The list to add to.</param>
    /// <param name="registration">The registration call.</param>
    private static void AddNameFault(List<Type> faults, RegistrationCase registration)
    {
        switch (registration.Arguments.Name)
        {
            case NameKind.Null:
            {
                faults.Add(typeof(ArgumentNullException));
                break;
            }

            case NameKind.Blank:
            {
                faults.Add(typeof(ArgumentException));
                break;
            }

            case NameKind.Missing when !TakesConnectionString(registration.Family):
            {
                faults.Add(typeof(InvalidOperationException));
                break;
            }

            case NameKind.PresentBlankValue:
            {
                // A blank configured value is rejected like a missing one; a blank direct connection string is an argument error.
                faults.Add(TakesConnectionString(registration.Family) ? typeof(ArgumentException) : typeof(InvalidOperationException));
                break;
            }

            default:
            {
                break;
            }
        }
    }

    /// <summary>Builds the receivers and arguments of a call.</summary>
    /// <typeparam name="TContext">The context type.</typeparam>
    /// <param name="registration">The registration call.</param>
    /// <param name="probe">The counting delegates.</param>
    /// <returns>The inputs, the services they register into and the object the call must return.</returns>
    private static RegistrationSetup<TContext> CreateSetup<TContext>(RegistrationCase registration, RegistrationProbe<TContext> probe)
        where TContext : DbContext
    {
        var environment = registration.Environment;
        var configuredName = registration.Arguments.Name == NameKind.Missing ? OtherNamePrefix + environment.Name : environment.Name;
        KeyValuePair<string, string?>[] values = [new($"{ConnectionStringsSection}:{configuredName}", ConnectionValue(registration))];
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(values).Build();

        var builder = new HostApplicationBuilder(new HostApplicationBuilderSettings { DisableDefaults = true });
        _ = builder.Configuration.AddInMemoryCollection(values);
        var services = IsBuilder(registration.Family) ? builder.Services : new ServiceCollection();
        if (environment.PreRegistered)
        {
            services.Add(ServiceDescriptor.Describe(typeof(TContext), probe.CreatePreRegistered, environment.PreRegisteredLifetime));
        }

        var arguments = registration.Arguments;
        var inputs = new RegistrationInputs<TContext>(
            CreateReceivers(registration, services, builder, configuration),
            LookupName(registration),
            arguments.FactoryNull ? null : probe.CreateContext,
            arguments.Identity == IdentityKind.Missing ? null : probe.ConfigureIdentity,
            environment.Lifetime);
        return new(inputs, services, IsBuilder(registration.Family) ? builder : services);
    }

    /// <summary>Selects the receivers and configuration arguments of a call.</summary>
    /// <param name="registration">The registration call.</param>
    /// <param name="services">The service collection.</param>
    /// <param name="builder">The application builder.</param>
    /// <param name="configuration">The configuration.</param>
    /// <returns>The receivers, with missing ones where the case asks for them.</returns>
    private static RegistrationReceivers CreateReceivers(RegistrationCase registration, IServiceCollection services, IHostApplicationBuilder builder, IConfiguration configuration)
    {
        var arguments = registration.Arguments;
        var builderFamily = IsBuilder(registration.Family);
        return new(
            arguments.ReceiverNull || builderFamily ? null : services,
            arguments.ReceiverNull || !builderFamily ? null : builder,
            arguments.ConfigurationNull ? null : configuration,
            arguments.ConfigurationNull ? null : new WebHostBuilderContext { Configuration = configuration });
    }

    /// <summary>Gets the name or connection string the call receives.</summary>
    /// <param name="registration">The registration call.</param>
    /// <returns>The value for the name argument.</returns>
    private static string? LookupName(RegistrationCase registration)
    {
        var environment = registration.Environment;
        if (registration.Arguments.Name == NameKind.Null)
        {
            return null;
        }

        if (registration.Arguments.Name == NameKind.Blank)
        {
            return " ";
        }

        if (TakesConnectionString(registration.Family))
        {
            return ConnectionValue(registration);
        }

        return registration.Arguments.Name == NameKind.PresentOtherCase ? environment.Name.ToUpperInvariant() : environment.Name;
    }

    /// <summary>Gets the connection string value the case configures or passes directly.</summary>
    /// <param name="registration">The registration call.</param>
    /// <returns>A blank value for <see cref="NameKind.PresentBlankValue"/>; otherwise, the generated value.</returns>
    private static string ConnectionValue(RegistrationCase registration) =>
        registration.Arguments.Name == NameKind.PresentBlankValue ? registration.Environment.BlankValue : registration.Environment.Value;

    /// <summary>Checks the descriptors a successful call left behind.</summary>
    /// <typeparam name="TContext">The context type.</typeparam>
    /// <param name="registration">The registration call.</param>
    /// <param name="services">The services the call registered into.</param>
    /// <param name="probe">The counting delegates.</param>
    /// <returns>true when exactly one context descriptor with the expected lifetime exists, and Identity stores exist when requested.</returns>
    private static bool RegisteredAsExpected<TContext>(RegistrationCase registration, IServiceCollection services, RegistrationProbe<TContext> probe)
        where TContext : DbContext
    {
        var contexts = 0;
        var lifetime = ServiceLifetime.Scoped;
        var userStores = 0;
        foreach (var descriptor in services)
        {
            if (descriptor.ServiceType == typeof(TContext))
            {
                contexts++;
                lifetime = descriptor.Lifetime;
            }
            else if (descriptor.ServiceType == typeof(IUserStore<EntityFrameworkCoreExtensionsTests.TestUser>))
            {
                userStores++;
            }
        }

        var identityExpected = IsIdentity(registration.Family);
        return contexts == 1
            && lifetime == ResultingLifetime(registration)
            && probe.IdentityCalls == (identityExpected ? 1 : 0)
            && (userStores > 0) == identityExpected;
    }

    /// <summary>Resolves the context from several scopes and checks its provider, connection string, lifetime and factory use.</summary>
    /// <typeparam name="TContext">The context type.</typeparam>
    /// <param name="registration">The registration call.</param>
    /// <param name="services">The services the call registered into.</param>
    /// <param name="probe">The counting delegates.</param>
    /// <param name="providerName">The expected provider name.</param>
    /// <returns>true when the resolved contexts behave as the lifetime and the factory choice require.</returns>
    private static bool ContextsBehave<TContext>(RegistrationCase registration, IServiceCollection services, RegistrationProbe<TContext> probe, string providerName)
        where TContext : DbContext
    {
        using var provider = services.BuildServiceProvider();
        string? connection;
        string? name;
        TContext first;
        TContext second;
        using (var scope = provider.CreateScope())
        {
            first = scope.ServiceProvider.GetRequiredService<TContext>();
            second = scope.ServiceProvider.GetRequiredService<TContext>();
            connection = first.Database.GetConnectionString();
            name = first.Database.ProviderName;
        }

        TContext other;
        using (var scope = provider.CreateScope())
        {
            other = scope.ServiceProvider.GetRequiredService<TContext>();
        }

        var lifetime = ResultingLifetime(registration);
        var creations = lifetime switch
        {
            ServiceLifetime.Singleton => SingletonCreations,
            ServiceLifetime.Scoped => ScopedCreations,
            _ => TransientCreations,
        };
        var preRegistered = registration.Environment.PreRegistered;
        return connection == registration.Environment.Value
            && name == providerName
            && SharedAsLifetimeRequires(lifetime, first, second, other)
            && probe.Created == (preRegistered ? 0 : creations)
            && probe.PreRegisteredCreated == (preRegistered ? creations : 0);
    }

    /// <summary>Checks which of three resolved contexts are the same instance.</summary>
    /// <typeparam name="TContext">The context type.</typeparam>
    /// <param name="lifetime">The registered lifetime.</param>
    /// <param name="first">The first context of a scope.</param>
    /// <param name="second">The second context of the same scope.</param>
    /// <param name="other">The context of another scope.</param>
    /// <returns>true when the sharing matches the lifetime.</returns>
    private static bool SharedAsLifetimeRequires<TContext>(ServiceLifetime lifetime, TContext first, TContext second, TContext other)
        where TContext : DbContext => lifetime switch
        {
            ServiceLifetime.Singleton => ReferenceEquals(first, second) && ReferenceEquals(first, other),
            ServiceLifetime.Scoped => ReferenceEquals(first, second) && !ReferenceEquals(first, other),
            _ => !ReferenceEquals(first, second) && !ReferenceEquals(first, other),
        };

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

    /// <summary>Counts how often the delegates of a registration were used.</summary>
    /// <typeparam name="TContext">The context type.</typeparam>
    /// <param name="create">Creates a context from options.</param>
    /// <param name="identity">Adds Identity services.</param>
    /// <param name="identityKind">What the Identity delegate does.</param>
    internal sealed class RegistrationProbe<TContext>(Func<DbContextOptions<TContext>, TContext> create, Func<IServiceCollection, IdentityBuilder> identity, IdentityKind identityKind)
        where TContext : DbContext
    {
        /// <summary>Gets how often the delegate under test created a context.</summary>
        internal int Created { get; private set; }

        /// <summary>Gets how often the delegate registered before the call created a context.</summary>
        internal int PreRegisteredCreated { get; private set; }

        /// <summary>Gets how often the Identity delegate ran.</summary>
        internal int IdentityCalls { get; private set; }

        /// <summary>Creates a context for the delegate under test.</summary>
        /// <param name="provider">The service provider.</param>
        /// <param name="options">The context options.</param>
        /// <returns>The context.</returns>
        internal TContext CreateContext(IServiceProvider provider, DbContextOptions<TContext> options)
        {
            ArgumentNullException.ThrowIfNull(provider);
            Created++;
            return create(options);
        }

        /// <summary>Creates a context for the delegate registered before the call.</summary>
        /// <param name="provider">The service provider.</param>
        /// <returns>The context.</returns>
        internal object CreatePreRegistered(IServiceProvider provider)
        {
            PreRegisteredCreated++;
            return create(provider.GetRequiredService<DbContextOptions<TContext>>());
        }

        /// <summary>Adds Identity services, or returns no builder.</summary>
        /// <param name="services">The services to add to.</param>
        /// <returns>The Identity builder, or null.</returns>
        internal IdentityBuilder ConfigureIdentity(IServiceCollection services)
        {
            IdentityCalls++;
            return identityKind == IdentityKind.ReturnsNull ? null! : identity(services);
        }
    }

    /// <summary>Describes which arguments of a call are faulty.</summary>
    /// <param name="ReceiverNull">Whether the receiver is missing.</param>
    /// <param name="ConfigurationNull">Whether the configuration or web host context is missing.</param>
    /// <param name="FactoryNull">Whether the context factory is missing.</param>
    /// <param name="Name">What the name or connection string holds.</param>
    /// <param name="Identity">What the Identity delegate does.</param>
    internal sealed record RegistrationArguments(bool ReceiverNull, bool ConfigurationNull, bool FactoryNull, NameKind Name, IdentityKind Identity);

    /// <summary>Describes the configuration and earlier registrations of a call.</summary>
    /// <param name="Lifetime">The lifetime argument.</param>
    /// <param name="PreRegistered">Whether the context was registered before the call.</param>
    /// <param name="PreRegisteredLifetime">The lifetime of the earlier registration.</param>
    /// <param name="Name">The configured connection string name.</param>
    /// <param name="Value">The configured connection string.</param>
    /// <param name="BlankValue">The empty or white-space connection string used by <see cref="NameKind.PresentBlankValue"/>.</param>
    internal sealed record RegistrationEnvironment(ServiceLifetime Lifetime, bool PreRegistered, ServiceLifetime PreRegisteredLifetime, string Name, string Value, string BlankValue);

    /// <summary>Describes one registration call.</summary>
    /// <param name="Family">The overload.</param>
    /// <param name="Arguments">The arguments.</param>
    /// <param name="Environment">The configuration and earlier registrations.</param>
    internal sealed record RegistrationCase(RegistrationFamily Family, RegistrationArguments Arguments, RegistrationEnvironment Environment);

    /// <summary>Holds the receivers of a call.</summary>
    /// <param name="Services">The service collection receiver.</param>
    /// <param name="Builder">The application builder receiver.</param>
    /// <param name="Configuration">The configuration argument.</param>
    /// <param name="Context">The web host context argument.</param>
    internal sealed record RegistrationReceivers(IServiceCollection? Services, IHostApplicationBuilder? Builder, IConfiguration? Configuration, WebHostBuilderContext? Context);

    /// <summary>Holds everything a call receives.</summary>
    /// <typeparam name="TContext">The context type.</typeparam>
    /// <param name="Receivers">The receivers and configuration.</param>
    /// <param name="Name">The name or connection string.</param>
    /// <param name="Factory">The context factory.</param>
    /// <param name="Identity">The Identity delegate.</param>
    /// <param name="Lifetime">The lifetime argument.</param>
    internal sealed record RegistrationInputs<TContext>(
        RegistrationReceivers Receivers,
        string? Name,
        Func<IServiceProvider, DbContextOptions<TContext>, TContext>? Factory,
        Func<IServiceCollection, IdentityBuilder>? Identity,
        ServiceLifetime Lifetime)
        where TContext : DbContext;

    /// <summary>Holds the inputs of a call and what it registers into.</summary>
    /// <typeparam name="TContext">The context type.</typeparam>
    /// <param name="Inputs">The call inputs.</param>
    /// <param name="Services">The services the call registers into.</param>
    /// <param name="Receiver">The object the call must return.</param>
    internal sealed record RegistrationSetup<TContext>(RegistrationInputs<TContext> Inputs, IServiceCollection Services, object Receiver)
        where TContext : DbContext;
}
