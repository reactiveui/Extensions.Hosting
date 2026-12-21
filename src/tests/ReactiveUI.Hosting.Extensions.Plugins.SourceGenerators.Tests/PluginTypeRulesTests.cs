// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

extern alias analyzers;

using System.Globalization;
using System.Text;

namespace ReactiveUI.Hosting.Extensions.Plugins.SourceGenerators.Tests;

/// <summary>Tests for <see cref="PluginTypeRules"/> and <see cref="PluginLibrarySymbols"/>, which decide what generated code can create.</summary>
public class PluginTypeRulesTests
{
    /// <summary>The draw that picks <see cref="int.MinValue"/>.</summary>
    private const int LowestInt = -3;

    /// <summary>The draw that picks one below <see cref="int.MinValue"/>.</summary>
    private const int BelowInt = -2;

    /// <summary>The draw that picks one above <see cref="int.MaxValue"/>.</summary>
    private const int AboveInt = 2;

    /// <summary>The draw that picks <see cref="int.MaxValue"/>.</summary>
    private const int HighestInt = 3;

    /// <summary>The order the creatable plug-in declares.</summary>
    private const int DeclaredOrder = 7;

    /// <summary>The integral types an attribute argument can have, with their C# keywords.</summary>
    private static readonly string[] IntegralTypes = ["sbyte", "byte", "short", "ushort", "int", "uint", "long", "ulong"];

    /// <summary>The package types a compilation must have for the generator to run.</summary>
    private static readonly string[] PackageTypeNames = ["IPlugin", "RegisterPluginAttribute", "PluginOrderAttribute", "IPluginProvider"];

    /// <summary>An integral value of a random type, with its value as a decimal for the model.</summary>
    private static readonly Gen<(string Type, decimal Value, bool AsEnum)> IntegralValues =
        Gen.Select(Gen.Int[0, IntegralTypes.Length - 1], Gen.Long, Gen.ULong, Gen.Int[LowestInt, HighestInt], Gen.Bool, static (typeIndex, signed, unsigned, small, asEnum) =>
        {
            var type = IntegralTypes[typeIndex];
            var (minimum, maximum) = Range(type);

            // Most draws are any value of the type; the rest sit at or just past the int range's ends, where the conversion must decide.
            var value = small switch
            {
                LowestInt => int.MinValue,
                HighestInt => int.MaxValue,
                BelowInt => int.MinValue - 1M,
                AboveInt => int.MaxValue + 1M,
                _ => type.StartsWith('u') || type == "byte" ? unsigned : (decimal)signed,
            };

            return (type, Math.Clamp(value, minimum, maximum), asEnum);
        });

    /// <summary>Verifies that an integral or enum value converts exactly when it fits in an int, for every integral type.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TryConvertToInt32_IntegralOrEnumValues_ConvertExactlyWhenTheyFit()
    {
        var samples = await PropertyRun.HoldsAsync(IntegralValues.Array[1, 16], static values =>
        {
            var declarations = new StringBuilder("public sealed class HolderAttribute : System.Attribute { public HolderAttribute(object value) { } }\n");
            for (var index = 0; index < values.Length; index++)
            {
                var (type, value, asEnum) = values[index];
                var literal = $"({type})({value.ToString(CultureInfo.InvariantCulture)})";
                _ = asEnum
                    ? declarations.Append($"public enum E{index} : {type} {{ V = {literal} }} [Holder(E{index}.V)] public sealed class C{index} {{ }}\n")
                    : declarations.Append($"[Holder({literal})] public sealed class C{index} {{ }}\n");
            }

            var compilation = TestCompilation.Create(declarations.ToString(), TestCompilation.FrameworkReferences);
            for (var index = 0; index < values.Length; index++)
            {
                var argument = compilation.GetTypeByMetadataName($"C{index}")!.GetAttributes()[0].ConstructorArguments[0];
                var value = values[index].Value;
                var fits = value is >= int.MinValue and <= int.MaxValue;
                if (PluginTypeRules.TryConvertToInt32(argument, out var converted) != fits || (fits && converted != value) || (!fits && converted != 0))
                {
                    return false;
                }
            }

            return true;
        });

        await Assert.That(samples).IsGreaterThan(0);
    }

    /// <summary>Verifies that the generator's and the analyzers' copies of the rules need every package type, so a look-alike package is ignored.</summary>
    /// <param name="missing">The package type the compilation lacks.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("IPlugin")]
    [Arguments("RegisterPluginAttribute")]
    [Arguments("PluginOrderAttribute")]
    [Arguments("IPluginProvider")]
    public async Task Resolve_PackageTypeMissing_ReturnsNothing(string missing)
    {
        var source = new StringBuilder("namespace ReactiveUI.Hosting.Extensions.Plugins {\n");
        foreach (var name in PackageTypeNames)
        {
            if (name != missing)
            {
                _ = source.Append(name == "IPlugin" ? "public interface IPlugin { }\n" : $"public class {name} : System.Attribute {{ }}\n");
            }
        }

        var compilation = TestCompilation.Create(source.Append('}').ToString(), TestCompilation.FrameworkReferences);

        await Assert.That(PluginLibrarySymbols.Resolve(compilation, PluginLibrary.Core)).IsNull();
        await Assert.That(analyzers::ReactiveUI.Hosting.Extensions.Plugins.Analyzers.Diagnostics.ReferencedPluginLibraries.Resolve(compilation)).IsEmpty();
    }

    /// <summary>Verifies that each package resolves on its own, and that the rules accept a creatable plug-in with its order.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Validate_CreatablePlugin_ReturnsNoneWithOrder()
    {
        const string source =
            """
            [ReactiveUI.Hosting.Extensions.Plugins.RegisterPlugin]
            [ReactiveUI.Hosting.Extensions.Plugins.PluginOrder(7)]
            internal sealed class Creatable : ReactiveUI.Hosting.Extensions.Plugins.IPlugin
            {
                public void ConfigureHost(object hostBuilderContext, Microsoft.Extensions.DependencyInjection.IServiceCollection serviceCollection) { }
            }
            """;
        var compilation = TestCompilation.Create(source, TestCompilation.CoreReferences);
        var symbols = PluginLibrarySymbols.Resolve(compilation, PluginLibrary.Core)!;

        var violation = PluginTypeRules.Validate(compilation.GetTypeByMetadataName("Creatable")!, symbols, out var order);

        await Assert.That(violation).IsEqualTo(PluginTypeViolation.None);
        await Assert.That(order).IsEqualTo(DeclaredOrder);
        await Assert.That(PluginLibrarySymbols.Resolve(compilation, PluginLibrary.Reactive)).IsNull();
    }

    /// <summary>Verifies that only a public class that implements the package's provider interface itself counts as a referenced provider.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task IsReferencedProvider_Types_AcceptOnlyPublicClassesImplementingTheProvider()
    {
        const string source =
            """
            using ReactiveUI.Hosting.Extensions.Plugins;

            public abstract class PublicProvider : System.IDisposable, IPluginProvider
            {
                public abstract int Count { get; }
                public abstract IPlugin CreatePlugin(int index);
                public abstract int GetOrder(int index);
                public void Dispose() { }
            }
            internal abstract class InternalProvider : PublicProvider, IPluginProvider { }
            public abstract class IndirectProvider : PublicProvider { }
            public interface IProviderContract : IPluginProvider { }
            public sealed class Unrelated { }
            """;
        var compilation = TestCompilation.Create(source, TestCompilation.CoreReferences);
        var provider = PluginLibrarySymbols.Resolve(compilation, PluginLibrary.Core)!.PluginProvider;

        await Assert.That(PluginTarget.IsReferencedProvider(compilation.GetTypeByMetadataName("PublicProvider"), provider)).IsTrue();
        await Assert.That(PluginTarget.IsReferencedProvider(compilation.GetTypeByMetadataName("InternalProvider"), provider)).IsFalse();
        await Assert.That(PluginTarget.IsReferencedProvider(compilation.GetTypeByMetadataName("IndirectProvider"), provider)).IsFalse();
        await Assert.That(PluginTarget.IsReferencedProvider(compilation.GetTypeByMetadataName("IProviderContract"), provider)).IsFalse();
        await Assert.That(PluginTarget.IsReferencedProvider(compilation.GetTypeByMetadataName("Unrelated"), provider)).IsFalse();
        await Assert.That(PluginTarget.IsReferencedProvider(null, provider)).IsFalse();
    }

    /// <summary>Gets an integral type's range.</summary>
    /// <param name="type">The C# keyword.</param>
    /// <returns>The smallest and largest values.</returns>
    private static (decimal Minimum, decimal Maximum) Range(string type) => type switch
    {
        "sbyte" => (sbyte.MinValue, sbyte.MaxValue),
        "byte" => (byte.MinValue, byte.MaxValue),
        "short" => (short.MinValue, short.MaxValue),
        "ushort" => (ushort.MinValue, ushort.MaxValue),
        "int" => (int.MinValue, int.MaxValue),
        "uint" => (uint.MinValue, uint.MaxValue),
        "long" => (long.MinValue, long.MaxValue),
        _ => (ulong.MinValue, ulong.MaxValue),
    };
}
