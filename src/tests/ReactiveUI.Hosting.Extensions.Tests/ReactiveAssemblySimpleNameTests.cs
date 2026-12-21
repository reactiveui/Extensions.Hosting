// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Reflection;
using System.Reflection.Emit;
using ReactiveAssemblySimpleName = ReactiveUI.Hosting.Extensions.Reactive.Plugins.Internals.AssemblySimpleName;

namespace ReactiveUI.Hosting.Extensions.Tests;

/// <summary>Contains tests for comparing assembly simple names in the System.Reactive plug-in variant.</summary>
public class ReactiveAssemblySimpleNameTests
{
    /// <summary>The type name suffix the plug-in scanner appends.</summary>
    private const string PluginSuffix = ".Plugin";

    /// <summary>The assembly that holds these tests.</summary>
    private static readonly Assembly _testAssembly = typeof(ReactiveAssemblySimpleNameTests).Assembly;

    /// <summary>Verifies that the simple name of a loaded assembly matches.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task Matches_WithSimpleNameOfAssembly_ReturnsTrue()
    {
        var matches = ReactiveAssemblySimpleName.Matches(_testAssembly, _testAssembly.GetName().Name!);

        await Assert.That(matches).IsTrue();
    }

    /// <summary>Verifies that a name which only starts with the simple name does not match.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task Matches_WithPrefixOfSimpleName_ReturnsFalse()
    {
        var matches = ReactiveAssemblySimpleName.Matches(_testAssembly, "ReactiveUI.Hosting.Extensions");

        await Assert.That(matches).IsFalse();
    }

    /// <summary>Verifies that names the full name would escape are compared through the assembly name.</summary>
    /// <param name="simpleName">The name that needs the exact comparison.</param>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    [Arguments("")]
    [Arguments(" leading")]
    [Arguments("trailing ")]
    [Arguments("with,comma")]
    public async Task Matches_WithNameThatNeedsExactComparison_ReturnsFalse(string simpleName)
    {
        var requiresExact = ReactiveAssemblySimpleName.RequiresExactComparison(simpleName);
        var matches = ReactiveAssemblySimpleName.Matches(_testAssembly, simpleName);

        await Assert.That(requiresExact).IsTrue();
        await Assert.That(matches).IsFalse();
    }

    /// <summary>Verifies that the type name is the simple name followed by the suffix.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task CreateTypeName_WithOrdinaryAssembly_ReturnsSimpleNameAndSuffix()
    {
        var typeName = ReactiveAssemblySimpleName.CreateTypeName(_testAssembly, PluginSuffix);

        await Assert.That(typeName).IsEqualTo($"{_testAssembly.GetName().Name}{PluginSuffix}");
    }

    /// <summary>Verifies that an assembly name the full name escapes is read from the assembly name instead.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task CreateTypeName_WithEscapedAssemblyName_UsesAssemblyName()
    {
        var dynamicAssembly = AssemblyBuilder.DefineDynamicAssembly(new() { Name = "Escaped,Name" }, AssemblyBuilderAccess.RunAndCollect);

        var typeName = ReactiveAssemblySimpleName.CreateTypeName(dynamicAssembly, PluginSuffix);

        await Assert.That(typeName).IsEqualTo("Escaped,Name.Plugin");
    }

    /// <summary>Verifies that a full name which escapes the simple name is replaced by the name read from the assembly.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task CreateTypeName_WithEscapedFullName_UsesAssemblyName()
    {
        var typeName = ReactiveAssemblySimpleName.CreateTypeName("Na\\,me, Version=1.0.0.0".AsSpan(), _testAssembly, PluginSuffix);

        await Assert.That(typeName).IsEqualTo($"{_testAssembly.GetName().Name}{PluginSuffix}");
    }

    /// <summary>Verifies that an assembly the runtime did not load is compared through its assembly name, never its full name.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task Matches_WithAssemblyBuilder_ComparesTheAssemblyName()
    {
        var dynamicAssembly = AssemblyBuilder.DefineDynamicAssembly(new() { Name = "Built.Assembly" }, AssemblyBuilderAccess.RunAndCollect);

        await Assert.That(ReactiveAssemblySimpleName.HasCachedFullName(dynamicAssembly)).IsFalse();
        await Assert.That(ReactiveAssemblySimpleName.HasCachedFullName(_testAssembly)).IsTrue();
        await Assert.That(ReactiveAssemblySimpleName.Matches(dynamicAssembly, "Built.Assembly")).IsTrue();
        await Assert.That(ReactiveAssemblySimpleName.Matches(dynamicAssembly, "Built")).IsFalse();
    }

    /// <summary>Verifies the simple name read from full names with and without a comma or an escaped character.</summary>
    /// <param name="fullName">The assembly full name.</param>
    /// <param name="expectedFound">Whether a simple name is expected.</param>
    /// <param name="expectedName">The expected simple name.</param>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    [Arguments("Name, Version=1.0.0.0", true, "Name")]
    [Arguments("Name", true, "Name")]
    [Arguments("Na\\,me, Version=1.0.0.0", false, "")]
    public async Task TryGetSimpleName_WithFullName_ReadsTheNameBeforeTheFirstComma(string fullName, bool expectedFound, string expectedName)
    {
        var found = ReactiveAssemblySimpleName.TryGetSimpleName(fullName.AsSpan(), out var simpleName);
        var name = simpleName.ToString();

        await Assert.That(found).IsEqualTo(expectedFound);
        await Assert.That(name).IsEqualTo(expectedName);
    }

    /// <summary>Verifies the full name comparison for a name that ends the string, ends at a comma, or continues.</summary>
    /// <param name="fullName">The assembly full name.</param>
    /// <param name="simpleName">The simple name to match.</param>
    /// <param name="expected">The expected result.</param>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    [Arguments("Name", "Name", true)]
    [Arguments("Name, Version=1.0.0.0", "Name", true)]
    [Arguments("Name.Longer, Version=1.0.0.0", "Name", false)]
    public async Task MatchesFullName_WithFullName_ComparesTheSimpleNameOrdinally(string fullName, string simpleName, bool expected)
    {
        var matches = ReactiveAssemblySimpleName.MatchesFullName(fullName.AsSpan(), simpleName);

        await Assert.That(matches).IsEqualTo(expected);
    }
}
