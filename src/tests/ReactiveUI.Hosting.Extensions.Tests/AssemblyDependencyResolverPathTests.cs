// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.IO;
using ReactiveUI.Hosting.Extensions.Plugins.Internals;
using PluginAssemblyDependencyResolver = ReactiveUI.Hosting.Extensions.Plugins.Internals.AssemblyDependencyResolver;
using PluginAssemblyLoadContext = ReactiveUI.Hosting.Extensions.Plugins.Internals.AssemblyLoadContext;

namespace ReactiveUI.Hosting.Extensions.Tests;

/// <summary>Contains tests for path building and early exits in the plug-in dependency resolver.</summary>
public class AssemblyDependencyResolverPathTests
{
    /// <summary>A plug-in directory without a trailing separator.</summary>
    private const string PluginsDirectory = "/plugins";

    /// <summary>A plug-in directory with a trailing separator.</summary>
    private const string PluginsDirectoryWithSeparator = "/plugins/";

    /// <summary>Verifies that a name-less assembly name resolves to nothing.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task ResolveAssemblyToPath_WithNameLessAssemblyName_ReturnsNull()
    {
        var resolver = new PluginAssemblyDependencyResolver(Path.Combine(Path.GetTempPath(), "plugin.dll"));

        var resolvedPath = resolver.ResolveAssemblyToPath(new());

        await Assert.That(resolvedPath).IsNull();
    }

    /// <summary>Verifies that a file name is joined to the directory with one separator.</summary>
    /// <param name="directory">The directory that holds the file.</param>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    [Arguments(PluginsDirectory)]
    [Arguments(PluginsDirectoryWithSeparator)]
    public async Task CombineFilePath_WithDirectory_JoinsWithOneSeparator(string directory)
    {
        var path = PluginAssemblyDependencyResolver.CombineFilePath(directory, "Dependency", ".dll");

        await Assert.That(path).IsEqualTo(Path.Combine(directory, "Dependency.dll"));
    }

    /// <summary>Verifies that an empty directory leaves just the file name.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task CombineFilePath_WithEmptyDirectory_ReturnsFileName()
    {
        var path = PluginAssemblyDependencyResolver.CombineFilePath(string.Empty, "Dependency", ".dll");

        await Assert.That(path).IsEqualTo("Dependency.dll");
    }

    /// <summary>Verifies that a rooted name replaces the directory, as Path.Combine does.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task CombineFilePath_WithRootedName_ReturnsRootedPath()
    {
        var rooted = Path.Combine(Path.GetTempPath(), "native");

        var path = PluginAssemblyDependencyResolver.CombineFilePath(PluginsDirectory, rooted, ".dll");

        await Assert.That(path).IsEqualTo($"{rooted}.dll");
    }

    /// <summary>Verifies that a name which already has an extension keeps it when no extension is added.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task CombineFilePath_WithEmptyExtension_KeepsTheName()
    {
        var path = PluginAssemblyDependencyResolver.CombineFilePath(PluginsDirectory, "native.so", string.Empty);

        await Assert.That(path).IsEqualTo(Path.Combine(PluginsDirectory, "native.so"));
    }

    /// <summary>Verifies that looking up a name-less assembly name finds nothing.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task TryGetAssembly_WithNameLessAssemblyName_ReturnsFalse()
    {
        var found = PluginAssemblyLoadContext.Default.TryGetAssembly(new(), out var assembly);

        await Assert.That(found).IsFalse();
        await Assert.That(assembly).IsNull();
    }
}
