// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace ReactiveUI.Hosting.Extensions.Plugins.SourceGenerators.Tests;

/// <summary>Tests for <see cref="GeneratedNames"/>, which turns assembly names into provider namespaces.</summary>
public class GeneratedNamesTests
{
    /// <summary>Assembly names built from dots, letters, digits, keywords, underscores and characters an identifier cannot hold.</summary>
    private static readonly Gen<string> AssemblyNames = Gen.OneOf(
        Gen.String,
        Gen.String[Gen.Char["ab1_.- é"], 0, 12],
        Gen.OneOf("class", "int", "1st", "a..b", ".", "_", "My.App", "global", "__arglist").SelectMany(word => Gen.String[Gen.Char["ab.1"], 0, 4].Select(tail => word + tail)),
        Gen.String[Gen.Char[char.MinValue, char.MaxValue], 0, 8]);

    /// <summary>Verifies that every assembly name maps to a namespace C# parses, with one segment per dot-separated part.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ToNamespaceSegments_AnyAssemblyName_IsParseableNamespaceWithOneSegmentPerPart()
    {
        var samples = await PropertyRun.HoldsAsync(AssemblyNames, static name =>
        {
            var segments = GeneratedNames.ToNamespaceSegments(name);
            var tree = CSharpSyntaxTree.ParseText($"namespace Root.{segments} {{ }}");
            var expectedParts = string.IsNullOrWhiteSpace(name) ? 1 : name.Split('.').Length;
            return !tree.GetRoot().ContainsDiagnostics && segments.Split('.').Length == expectedParts;
        });

        await Assert.That(samples).IsGreaterThan(0);
    }

    /// <summary>Verifies that mapping a mapped name again changes nothing, so every segment is already a valid identifier.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ToNamespaceSegments_MappedName_IsUnchangedByMappingAgain()
    {
        var samples = await PropertyRun.HoldsAsync(AssemblyNames, static name =>
        {
            var once = GeneratedNames.ToNamespaceSegments(name);
            return GeneratedNames.ToNamespaceSegments(once) == once;
        });

        await Assert.That(samples).IsGreaterThan(0);
    }

    /// <summary>Verifies the mapping of names an identifier needs fixing for, and of blank names.</summary>
    /// <param name="assemblyName">The assembly name.</param>
    /// <param name="expected">The namespace segments.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("My.App", "My.App")]
    [Arguments("class", "_class")]
    [Arguments("1st", "_1st")]
    [Arguments("a..b", "a._.b")]
    [Arguments("my-app v2", "my_app_v2")]
    [Arguments(null, "Anonymous")]
    [Arguments("  ", "Anonymous")]
    public async Task ToNamespaceSegments_KnownNames_MapAsExpected(string? assemblyName, string expected) =>
        await Assert.That(GeneratedNames.ToNamespaceSegments(assemblyName)).IsEqualTo(expected);

    /// <summary>Verifies that a provider namespace sits under the package's Generated namespace.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ToProviderNamespace_Package_IsUnderGeneratedNamespace()
    {
        await Assert.That(GeneratedNames.ToProviderNamespace(PluginLibrary.Core, "My.App")).IsEqualTo("ReactiveUI.Hosting.Extensions.Plugins.Generated.My.App");
        await Assert.That(GeneratedNames.ToProviderNamespace(PluginLibrary.Reactive, null)).IsEqualTo("ReactiveUI.Hosting.Extensions.Reactive.Plugins.Generated.Anonymous");
    }
}
