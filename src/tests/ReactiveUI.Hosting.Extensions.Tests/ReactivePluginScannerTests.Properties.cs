// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Reflection;
using ReactiveUI.Hosting.Extensions.Reactive.Plugins;

namespace ReactiveUI.Hosting.Extensions.Tests;

/// <summary>Property tests for <see cref="PluginScanner"/>.</summary>
public partial class ReactivePluginScannerTests
{
    /// <summary>The convention shape with no conventional type.</summary>
    private const int NoConventionType = 0;

    /// <summary>The convention shape with a plugin type in the wrong namespace.</summary>
    private const int WrongNamespaceType = 1;

    /// <summary>The convention shape with a plugin type that differs in case.</summary>
    private const int WrongCaseType = 2;

    /// <summary>The number of convention shapes that are not a generated kind.</summary>
    private const int NonKindConventions = 3;

    /// <summary>The convention outcome where enumeration fails.</summary>
    private const int ConventionFails = 0;

    /// <summary>The convention outcome where one plugin is produced.</summary>
    private const int ConventionYieldsInstance = 1;

    /// <summary>The convention outcome where nothing is produced.</summary>
    private const int ConventionYieldsNothing = 2;

    /// <summary>The number of generated plugin kinds.</summary>
    private const int GeneratedKindCount = 9;

    /// <summary>The largest number of extra types in a generated assembly.</summary>
    private const int MaxExtraTypes = 5;

    /// <summary>The shortest generated assembly name.</summary>
    private const int MinNameLength = 3;

    /// <summary>The longest generated assembly name.</summary>
    private const int MaxNameLength = 8;

    /// <summary>The iteration count for checks over the few real assemblies.</summary>
    private const int RealAssemblyIterations = 12;

    /// <summary>The iteration count for checks that emit and load an assembly each time.</summary>
    private const int GeneratedAssemblyIterations = 40;

    /// <summary>The suffix the nested plugin type has.</summary>
    private const string NestedSuffix = "+Inner";

    /// <summary>Generates assembly shapes: a conventional type of any shape plus extra types.</summary>
    private static readonly Gen<ScannerSpec> _scannerSpecs = Gen.Select(
        Gen.String[Gen.Char["abcdefgh"], MinNameLength, MaxNameLength],
        Gen.Int[0, NonKindConventions + GeneratedKindCount - 1],
        Gen.Int[0, GeneratedKindCount - 1].Array[0, MaxExtraTypes],
        static (name, convention, extras) => new ScannerSpec(name, convention, extras));

    /// <summary>Real assemblies and the number of conventional plugins each holds.</summary>
    private static readonly (Assembly Assembly, int ConventionalPlugins)[] _realAssemblies =
    [
        (typeof(object).Assembly, 0),
        (typeof(IPlugin).Assembly, 0),
        (typeof(ReactivePluginScannerTests).Assembly, 1),
    ];

    /// <summary>Verifies that scanning a generated assembly yields exactly one instance of each public concrete plugin class, or fails on a class without a parameterless constructor.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task ScanForPluginInstances_GeneratedAssembly_YieldsEachPublicConcretePlugin() =>
        await Assert.That(static () => _scannerSpecs.Sample(static spec => WithGeneratedAssembly(spec, ScanMatchesModel), iter: GeneratedAssemblyIterations)).ThrowsNothing();

    /// <summary>Verifies that the naming convention yields the plugin named Plugin in the root namespace, or fails when it cannot be created.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task ByNamingConvention_GeneratedAssembly_YieldsConventionalPluginOnly() =>
        await Assert.That(static () => _scannerSpecs.Sample(static spec => WithGeneratedAssembly(spec, ConventionMatchesModel), iter: GeneratedAssemblyIterations)).ThrowsNothing();

    /// <summary>Verifies that real assemblies scan to the plugin classes reflection finds, with fresh instances on every scan.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task ScanForPluginInstances_RealAssembly_MatchesReflectionModelWithFreshInstances() =>
        await Assert.That(static () => Gen.Int[0, _realAssemblies.Length - 1].Sample(RealScanMatchesReflection, iter: RealAssemblyIterations)).ThrowsNothing();

    /// <summary>Verifies that scanning the plugin library itself skips its open generic plugin base classes instead of failing to create them.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task ScanForPluginInstances_AssemblyWithOpenGenericPlugins_SkipsThem()
    {
        List<IPlugin> plugins = new(PluginScanner.ScanForPluginInstances(typeof(IPlugin).Assembly));

        await Assert.That(plugins.Count).IsEqualTo(0);
    }

    /// <summary>Verifies that real assemblies hold the conventional plugin count the naming convention reports.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task ByNamingConvention_RealAssembly_FindsOnlyTheRootNamespacePlugin() =>
        await Assert.That(static () => Gen.Int[0, _realAssemblies.Length - 1].Sample(RealConventionMatchesCount, iter: RealAssemblyIterations)).ThrowsNothing();

    /// <summary>Verifies that both scanners reject a null assembly when called, before any enumeration.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task Scanners_NullAssembly_ThrowEagerlyForEveryCall() =>
        await Assert.That(static () => Gen.Bool.Sample(static useConvention =>
        {
            try
            {
                _ = useConvention ? PluginScanner.ByNamingConvention(null!) : PluginScanner.ScanForPluginInstances(null!);
            }
            catch (ArgumentNullException)
            {
                return true;
            }

            return false;
        })).ThrowsNothing();

    /// <summary>Builds the assembly for a spec and runs a check on it.</summary>
    /// <param name="spec">The assembly shape.</param>
    /// <param name="check">The check to run on the loaded assembly.</param>
    /// <returns>The check result.</returns>
    private static bool WithGeneratedAssembly(ScannerSpec spec, Func<ScannerSpec, Assembly, bool> check)
    {
        List<GeneratedTypeSpec> types = new();
        var conventionName = ConventionTypeName(spec);
        if (conventionName is not null)
        {
            types.Add(new(conventionName, ConventionKind(spec)));
        }

        for (var index = 0; index < spec.Extras.Length; index++)
        {
            types.Add(new($"{spec.AssemblyName}.T{index}", (GeneratedPluginKind)spec.Extras[index]));
        }

        return check(spec, GeneratedPluginAssembly.Create(spec.AssemblyName, typeof(IPlugin), [.. types]));
    }

    /// <summary>Compares a real assembly's scan with the plugin classes reflection finds.</summary>
    /// <param name="index">The index of the real assembly.</param>
    /// <returns>True when the scan yields those classes, as fresh instances on every call.</returns>
    private static bool RealScanMatchesReflection(int index)
    {
        var assembly = _realAssemblies[index].Assembly;
        var expected = ConcretePluginClassNames(assembly);
        List<IPlugin> first = new(PluginScanner.ScanForPluginInstances(assembly));
        List<IPlugin> second = new(PluginScanner.ScanForPluginInstances(assembly));
        if (first.Count != expected.Count || second.Count != expected.Count)
        {
            return false;
        }

        for (var position = 0; position < expected.Count; position++)
        {
            if (first[position].GetType().FullName != expected[position]
                || second[position].GetType().FullName != expected[position]
                || ReferenceEquals(first[position], second[position]))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Lists the full names of the public concrete plugin classes an assembly exports, found by reflection.</summary>
    /// <param name="assembly">The assembly to inspect.</param>
    /// <returns>The class full names in export order.</returns>
    private static List<string> ConcretePluginClassNames(Assembly assembly)
    {
        List<string> names = new();
        foreach (var type in assembly.GetExportedTypes())
        {
            if (typeof(IPlugin).IsAssignableFrom(type) && type.IsClass && !type.IsAbstract && !type.IsGenericTypeDefinition)
            {
                names.Add(type.FullName!);
            }
        }

        return names;
    }

    /// <summary>Compares a real assembly's naming convention result with the known plugin count.</summary>
    /// <param name="index">The index of the real assembly.</param>
    /// <returns>True when the result has the expected count and type name.</returns>
    private static bool RealConventionMatchesCount(int index)
    {
        var (assembly, conventionalPlugins) = _realAssemblies[index];
        List<IPlugin> found = new(PluginScanner.ByNamingConvention(assembly));
        return found.Count == conventionalPlugins
            && (conventionalPlugins == 0 || found[0].GetType().FullName == $"{assembly.GetName().Name}.Plugin");
    }

    /// <summary>Gets the full name of the conventional type a spec defines, or null when it defines none.</summary>
    /// <param name="spec">The assembly shape.</param>
    /// <returns>The type full name, or null.</returns>
    private static string? ConventionTypeName(ScannerSpec spec) => spec.Convention switch
    {
        NoConventionType => null,
        WrongNamespaceType => "Other.Plugin",
        WrongCaseType => $"{spec.AssemblyName}.plugin",
        _ => $"{spec.AssemblyName}.Plugin",
    };

    /// <summary>Gets the kind of the conventional type a spec defines.</summary>
    /// <param name="spec">The assembly shape.</param>
    /// <returns>The kind of the type.</returns>
    private static GeneratedPluginKind ConventionKind(ScannerSpec spec) =>
        spec.Convention < NonKindConventions ? GeneratedPluginKind.Concrete : (GeneratedPluginKind)(spec.Convention - NonKindConventions);

    /// <summary>Enumerates a scan, reporting whether a type without a usable constructor stopped it.</summary>
    /// <param name="scan">The lazy scan result.</param>
    /// <param name="names">Receives the full names of the instances produced before any failure.</param>
    /// <returns>True when enumeration threw <see cref="MissingMethodException"/>.</returns>
    private static bool EnumerateNames(IEnumerable<IPlugin> scan, List<string> names)
    {
        try
        {
            foreach (var plugin in scan)
            {
                names.Add(plugin.GetType().FullName!);
            }
        }
        catch (MissingMethodException)
        {
            return true;
        }

        return false;
    }

    /// <summary>Compares the scan of a generated assembly with the model.</summary>
    /// <param name="spec">The assembly shape.</param>
    /// <param name="assembly">The loaded assembly.</param>
    /// <returns>True when the scan matches.</returns>
    private static bool ScanMatchesModel(ScannerSpec spec, Assembly assembly)
    {
        List<string> expected = new();
        var expectFailure = false;
        var conventionName = ConventionTypeName(spec);
        if (conventionName is not null)
        {
            AddExpectedScan(expected, conventionName, ConventionKind(spec), ref expectFailure);
        }

        for (var index = 0; index < spec.Extras.Length; index++)
        {
            AddExpectedScan(expected, $"{spec.AssemblyName}.T{index}", (GeneratedPluginKind)spec.Extras[index], ref expectFailure);
        }

        List<string> actual = new();
        var scan = PluginScanner.ScanForPluginInstances(assembly);
        var failed = EnumerateNames(scan, actual);
        if (expectFailure || failed)
        {
            return expectFailure && failed;
        }

        expected.Sort(StringComparer.Ordinal);
        actual.Sort(StringComparer.Ordinal);
        return SameNames(expected, actual);
    }

    /// <summary>Adds what scanning is expected to produce for one type.</summary>
    /// <param name="expected">The expected instance type names.</param>
    /// <param name="fullName">The type full name.</param>
    /// <param name="kind">The type shape.</param>
    /// <param name="expectFailure">Set when scanning is expected to fail on this type.</param>
    private static void AddExpectedScan(List<string> expected, string fullName, GeneratedPluginKind kind, ref bool expectFailure)
    {
        if (kind == GeneratedPluginKind.Concrete)
        {
            expected.Add(fullName);
        }
        else if (kind == GeneratedPluginKind.NestedConcrete)
        {
            expected.Add($"{fullName}{NestedSuffix}");
        }
        else if (kind == GeneratedPluginKind.NoDefaultConstructor)
        {
            expectFailure = true;
        }
    }

    /// <summary>Compares the naming convention result of a generated assembly with the model.</summary>
    /// <param name="spec">The assembly shape.</param>
    /// <param name="assembly">The loaded assembly.</param>
    /// <returns>True when the result matches.</returns>
    private static bool ConventionMatchesModel(ScannerSpec spec, Assembly assembly)
    {
        var outcome = ExpectedConventionOutcome(spec);
        List<string> actual = new();
        var failed = EnumerateNames(PluginScanner.ByNamingConvention(assembly), actual);
        return outcome switch
        {
            ConventionFails => failed,
            ConventionYieldsInstance => !failed && actual.Count == 1 && actual[0] == $"{spec.AssemblyName}.Plugin",
            _ => !failed && actual.Count == 0,
        };
    }

    /// <summary>Works out what the naming convention should do for a spec.</summary>
    /// <param name="spec">The assembly shape.</param>
    /// <returns>One of the convention outcome constants.</returns>
    private static int ExpectedConventionOutcome(ScannerSpec spec) =>
        spec.Convention < NonKindConventions
            ? ConventionYieldsNothing
            : ConventionKind(spec) switch
            {
                GeneratedPluginKind.Abstract or GeneratedPluginKind.InterfaceDerived or GeneratedPluginKind.NoDefaultConstructor => ConventionFails,
                GeneratedPluginKind.Concrete or GeneratedPluginKind.InternalConcrete or GeneratedPluginKind.StructPlugin => ConventionYieldsInstance,
                _ => ConventionYieldsNothing,
            };

    /// <summary>Compares two sorted name lists.</summary>
    /// <param name="expected">The expected names.</param>
    /// <param name="actual">The actual names.</param>
    /// <returns>True when both lists are equal.</returns>
    private static bool SameNames(List<string> expected, List<string> actual)
    {
        if (expected.Count != actual.Count)
        {
            return false;
        }

        for (var index = 0; index < expected.Count; index++)
        {
            if (expected[index] != actual[index])
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Describes a generated assembly: its conventional type shape and extra types.</summary>
    /// <param name="AssemblyName">The assembly simple name.</param>
    /// <param name="Convention">The conventional type shape: none, wrong namespace, wrong case, or a generated kind offset by the non-kind count.</param>
    /// <param name="Extras">The generated kind of each extra type.</param>
    private readonly record struct ScannerSpec(string AssemblyName, int Convention, int[] Extras)
    {
        /// <inheritdoc />
        public override string ToString() => $"{AssemblyName} convention {Convention} extras [{string.Join(", ", Extras)}]";
    }
}
