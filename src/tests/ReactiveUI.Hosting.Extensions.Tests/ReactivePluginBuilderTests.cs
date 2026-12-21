// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Reflection;
using ReactiveUI.Hosting.Extensions.Reactive.Plugins;
using ReactiveUI.Hosting.Extensions.Reactive.Plugins.Internals;

namespace ReactiveUI.Hosting.Extensions.Tests;

/// <summary>Property tests for the plugin builder that backs <see cref="IPluginBuilder"/>.</summary>
public class ReactivePluginBuilderTests
{
    /// <summary>The largest number of directories added to a list.</summary>
    private const int MaxDirectories = 4;

    /// <summary>The largest length threshold used by the validation delegate.</summary>
    private const int MaxThreshold = 12;

    /// <summary>The iteration count for checks that scan whole assemblies.</summary>
    private const int ScanIterations = 12;

    /// <summary>Assemblies the default scan delegate is run against.</summary>
    private static readonly Assembly[] _scannedAssemblies = [typeof(IPlugin).Assembly, typeof(ReactivePluginBuilderTests).Assembly];

    /// <summary>Generates the values a builder is configured with.</summary>
    private static readonly Gen<BuilderValues> _values = Gen.Select(
        Gen.Bool,
        Gen.Bool,
        Gen.String.Array[0, MaxDirectories],
        Gen.String.Array[0, MaxDirectories],
        Gen.Int[0, MaxThreshold],
        static (failIfNoPlugins, useContentRoot, pluginDirectories, frameworkDirectories, threshold) =>
            new BuilderValues(failIfNoPlugins, useContentRoot, pluginDirectories, frameworkDirectories, threshold));

    /// <summary>Verifies that a new builder starts empty, accepts every plugin path and leaves requirements off.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task NewBuilder_AnyPath_HasDefaults() =>
        await Assert.That(static () => Gen.String.Sample(static path =>
        {
            PluginBuilder builder = new();
            return builder.ValidatePlugin(path)
                && !builder.FailIfNoPlugins
                && !builder.UseContentRoot
                && builder.PluginDirectories.Count == 0
                && builder.FrameworkDirectories.Count == 0
                && builder.FrameworkMatcher is not null
                && builder.PluginMatcher is not null
                && !ReferenceEquals(builder.FrameworkMatcher, builder.PluginMatcher);
        })).ThrowsNothing();

    /// <summary>Verifies that the default scan delegate yields the same plugins as <see cref="PluginScanner.ScanForPluginInstances"/>.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task NewBuilder_DefaultScan_MatchesScanForPluginInstances() =>
        await Assert.That(static () => Gen.Int[0, _scannedAssemblies.Length - 1].Sample(DefaultScanMatches, iter: ScanIterations)).ThrowsNothing();

    /// <summary>Verifies that every settable member returns what was set and that the lists and matchers are stable and mutable.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task Builder_AnyConfiguration_RoundTrips() =>
        await Assert.That(static () => _values.Sample(static values =>
        {
            PluginBuilder builder = new();
            Func<string, bool> validate = path => path.Length > values.Threshold;
            IPlugin?[] scanned = [];
            Func<Assembly, IEnumerable<IPlugin?>?> scan = _ => scanned;
            builder.FailIfNoPlugins = values.FailIfNoPlugins;
            builder.UseContentRoot = values.UseContentRoot;
            builder.ValidatePlugin = validate;
            builder.AssemblyScanFunc = scan;
            foreach (var directory in values.PluginDirectories)
            {
                builder.PluginDirectories.Add(directory);
            }

            foreach (var directory in values.FrameworkDirectories)
            {
                builder.FrameworkDirectories.Add(directory);
            }

            return builder.FailIfNoPlugins == values.FailIfNoPlugins
                && builder.UseContentRoot == values.UseContentRoot
                && ReferenceEquals(builder.ValidatePlugin, validate)
                && ReferenceEquals(builder.AssemblyScanFunc, scan)
                && builder.ValidatePlugin(new('x', values.Threshold + 1))
                && !builder.ValidatePlugin(new('x', values.Threshold))
                && ReferenceEquals(builder.AssemblyScanFunc(typeof(object).Assembly), scanned)
                && SameStrings(builder.PluginDirectories, values.PluginDirectories)
                && SameStrings(builder.FrameworkDirectories, values.FrameworkDirectories)
                && ReferenceEquals(builder.PluginDirectories, builder.PluginDirectories)
                && ReferenceEquals(builder.FrameworkMatcher, builder.FrameworkMatcher)
                && ReferenceEquals(builder.PluginMatcher, builder.PluginMatcher);
        })).ThrowsNothing();

    /// <summary>Compares the default scan delegate with the plugin scanner for one assembly.</summary>
    /// <param name="index">The index of the assembly.</param>
    /// <returns>True when both produce the same plugin types.</returns>
    private static bool DefaultScanMatches(int index)
    {
        PluginBuilder builder = new();
        var assembly = _scannedAssemblies[index];
        var expected = TypeNames(PluginScanner.ScanForPluginInstances(assembly));
        var actual = TypeNames(builder.AssemblyScanFunc(assembly));
        return expected.Count == actual.Count && expected.TrueForAll(actual.Contains);
    }

    /// <summary>Lists the concrete type names of a plugin sequence.</summary>
    /// <param name="plugins">The plugins.</param>
    /// <returns>The type full names.</returns>
    private static List<string> TypeNames(IEnumerable<IPlugin?>? plugins)
    {
        List<string> names = new();
        if (plugins is null)
        {
            return names;
        }

        foreach (var plugin in plugins)
        {
            names.Add(plugin!.GetType().FullName!);
        }

        return names;
    }

    /// <summary>Compares a list with an array in order.</summary>
    /// <param name="actual">The list.</param>
    /// <param name="expected">The array.</param>
    /// <returns>True when both hold the same strings in the same order.</returns>
    private static bool SameStrings(IList<string> actual, string[] expected)
    {
        if (actual.Count != expected.Length)
        {
            return false;
        }

        for (var index = 0; index < expected.Length; index++)
        {
            if (actual[index] != expected[index])
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Describes the values a builder is configured with.</summary>
    /// <param name="FailIfNoPlugins">The requirement flag.</param>
    /// <param name="UseContentRoot">The content-root flag.</param>
    /// <param name="PluginDirectories">The plugin directories.</param>
    /// <param name="FrameworkDirectories">The framework directories.</param>
    /// <param name="Threshold">The length threshold of the validation delegate.</param>
    private readonly record struct BuilderValues(bool FailIfNoPlugins, bool UseContentRoot, string[] PluginDirectories, string[] FrameworkDirectories, int Threshold);
}
