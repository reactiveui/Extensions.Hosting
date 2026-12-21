// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections;
using System.Runtime.CompilerServices;
using Microsoft.CodeAnalysis.Text;

namespace ReactiveUI.Hosting.Extensions.Plugins.SourceGenerators.Tests;

/// <summary>Tests that the generator's cached steps hold only value-equal data and are reused when nothing they read changes.</summary>
public class IncrementalCachingTests
{
    /// <summary>How deep the value walk goes before it reports a value as too deep to be plain data.</summary>
    private const int MaximumDepth = 8;

    /// <summary>Two marked plug-ins, so a change to one leaves the other's data equal.</summary>
    private const string PluginsSource =
        """
        using Microsoft.Extensions.DependencyInjection;
        using ReactiveUI.Hosting.Extensions.Plugins;

        namespace Sample
        {
            [RegisterPlugin] [PluginOrder(1)] public sealed class FirstPlugin : IPlugin { public void ConfigureHost(object hostBuilderContext, IServiceCollection serviceCollection) { } }
            [RegisterPlugin] [PluginOrder(2)] public sealed class SecondPlugin : IPlugin { public void ConfigureHost(object hostBuilderContext, IServiceCollection serviceCollection) { } }
        }
        """;

    /// <summary>A file the generator never reads.</summary>
    private const string UnrelatedSource = "namespace Other { public class Unrelated { public int Value => 1; } }";

    /// <summary>The tracked steps under test.</summary>
    private static readonly string[] TrackedStepNames = [TrackingNames.CorePlugins, TrackingNames.ReactivePlugins, TrackingNames.PluginTargets];

    /// <summary>Verifies that editing a file the generator does not read reuses every tracked step and every output.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RunGenerators_UnrelatedEdit_ReusesEveryStepAndOutput()
    {
        var (driver, compilation, unrelated) = CreateDriver();

        var edited = compilation.ReplaceSyntaxTree(unrelated, unrelated.WithChangedText(SourceText.From(UnrelatedSource.Replace("=> 1", "=> 2", StringComparison.Ordinal))));
        var result = driver.RunGenerators(edited).GetRunResult().Results[0];

        var notReused = 0;
        foreach (var name in TrackedStepNames)
        {
            notReused += CountNotReused(result.TrackedSteps, name);
        }

        await Assert.That(notReused).IsEqualTo(0);
        await Assert.That(CountNotReused(result.TrackedOutputSteps, only: null)).IsEqualTo(0);
    }

    /// <summary>Verifies that changing a plug-in's order reruns the plug-in step but reuses the targets, which do not read plug-ins.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RunGenerators_PluginOrderEdit_ReusesTargets()
    {
        var (driver, compilation, _) = CreateDriver();
        var plugins = compilation.SyntaxTrees[0];

        var edited = compilation.ReplaceSyntaxTree(plugins, plugins.WithChangedText(SourceText.From(PluginsSource.Replace("PluginOrder(2)", "PluginOrder(0)", StringComparison.Ordinal))));
        var result = driver.RunGenerators(edited).GetRunResult().Results[0];

        await Assert.That(CountNotReused(result.TrackedSteps, TrackingNames.CorePlugins)).IsGreaterThan(0);
        await Assert.That(CountNotReused(result.TrackedSteps, TrackingNames.PluginTargets)).IsEqualTo(0);
    }

    /// <summary>Verifies that no tracked step outputs a symbol, syntax node, compilation or location, or anything other than value-equal records of strings and numbers.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TrackedSteps_Outputs_HoldOnlyValueEqualData()
    {
        var (driver, _, _) = CreateDriver();
        var problems = new List<string>();
        var steps = driver.GetRunResult().Results[0].TrackedSteps;

        foreach (var name in TrackedStepNames)
        {
            foreach (var step in steps[name])
            {
                foreach (var (value, _) in step.Outputs)
                {
                    CheckValueData(value, name, problems, depth: 0);
                }
            }
        }

        await Assert.That(problems).IsEmpty();
    }

    /// <summary>Runs the generator once over two plug-ins and an unrelated file, with both packages referenced.</summary>
    /// <returns>The driver after the run, the compilation and the unrelated tree.</returns>
    private static (GeneratorDriver Driver, CSharpCompilation Compilation, SyntaxTree Unrelated) CreateDriver()
    {
        var unrelated = CSharpSyntaxTree.ParseText(UnrelatedSource, TestCompilation.OldestParseOptions, path: "Unrelated.cs");
        var compilation = TestCompilation.Create(PluginsSource, TestCompilation.BothReferences).AddSyntaxTrees(unrelated);
        return (TestCompilation.Run(compilation).Driver, compilation, unrelated);
    }

    /// <summary>Counts the outputs that were recomputed rather than reused.</summary>
    /// <param name="steps">The tracked steps by name.</param>
    /// <param name="only">The one step to count, or null for every step.</param>
    /// <returns>The number of outputs that are not cached or unchanged.</returns>
    private static int CountNotReused(IReadOnlyDictionary<string, ImmutableArray<IncrementalGeneratorRunStep>> steps, string? only)
    {
        var count = 0;
        foreach (var (name, runs) in steps)
        {
            if (only is null || name == only)
            {
                count += CountNotReused(runs);
            }
        }

        return count;
    }

    /// <summary>Counts the outputs of a step's runs that were recomputed rather than reused.</summary>
    /// <param name="runs">The runs.</param>
    /// <returns>The number of outputs that are not cached or unchanged.</returns>
    private static int CountNotReused(ImmutableArray<IncrementalGeneratorRunStep> runs)
    {
        var count = 0;
        foreach (var run in runs)
        {
            foreach (var (_, reason) in run.Outputs)
            {
                if (reason is not (IncrementalStepRunReason.Cached or IncrementalStepRunReason.Unchanged))
                {
                    count++;
                }
            }
        }

        return count;
    }

    /// <summary>Records every value in a step output that is not plain value-equal data.</summary>
    /// <param name="value">The value.</param>
    /// <param name="path">Where the value sits in the output.</param>
    /// <param name="problems">The problems found.</param>
    /// <param name="depth">How deep the walk is, so a cycle cannot run forever.</param>
    private static void CheckValueData(object? value, string path, List<string> problems, int depth)
    {
        if (value is null || IsPlainValue(value))
        {
            return;
        }

        var type = value.GetType();
        if (depth > MaximumDepth || IsCompilerObject(value))
        {
            problems.Add($"{path} holds {type.FullName}");
        }
        else if (IsArray(type))
        {
            CheckItems((IEnumerable)value, path, problems, depth);
        }
        else if (ComparesByValue(type))
        {
            CheckMembers(value, path, problems, depth);
        }
        else
        {
            problems.Add($"{path} is {type.FullName}, which does not compare by value");
        }
    }

    /// <summary>Determines whether a value is text, a number, a flag or an enum value.</summary>
    /// <param name="value">The value.</param>
    /// <returns>true for a plain value.</returns>
    private static bool IsPlainValue(object value) => value is string or int or bool || value.GetType().IsEnum;

    /// <summary>Determines whether a value is a compiler object that must never be cached, because it differs on every edit.</summary>
    /// <param name="value">The value.</param>
    /// <returns>true for a symbol, syntax node, compilation, semantic model or location.</returns>
    private static bool IsCompilerObject(object value) => value is ISymbol or SyntaxNode or Compilation or SemanticModel or Location;

    /// <summary>Checks every public property and field of a value-equal type.</summary>
    /// <param name="value">The value.</param>
    /// <param name="path">Where the value sits in the output.</param>
    /// <param name="problems">The problems found.</param>
    /// <param name="depth">How deep the walk is.</param>
    private static void CheckMembers(object value, string path, List<string> problems, int depth)
    {
        foreach (var property in value.GetType().GetProperties())
        {
            if (property.GetIndexParameters().Length == 0)
            {
                CheckValueData(property.GetValue(value), $"{path}.{property.Name}", problems, depth + 1);
            }
        }

        foreach (var field in value.GetType().GetFields())
        {
            CheckValueData(field.GetValue(value), $"{path}.{field.Name}", problems, depth + 1);
        }
    }

    /// <summary>Checks every item of an array.</summary>
    /// <param name="items">The items.</param>
    /// <param name="path">Where the array sits in the output.</param>
    /// <param name="problems">The problems found.</param>
    /// <param name="depth">How deep the walk is.</param>
    private static void CheckItems(IEnumerable items, string path, List<string> problems, int depth)
    {
        var index = 0;
        foreach (var item in items)
        {
            CheckValueData(item, $"{path}[{index}]", problems, depth + 1);
            index++;
        }
    }

    /// <summary>Determines whether a type is an array or an immutable array, which the walk looks inside.</summary>
    /// <param name="type">The type.</param>
    /// <returns>true for an array.</returns>
    private static bool IsArray(Type type) =>
        type.IsArray || (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(ImmutableArray<>));

    /// <summary>Determines whether a type compares by value: records, record structs and value tuples implement <see cref="IEquatable{T}"/> of themselves.</summary>
    /// <param name="type">The type.</param>
    /// <returns>true when the type is equatable to itself.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool ComparesByValue(Type type) => typeof(IEquatable<>).MakeGenericType(type).IsAssignableFrom(type);
}
