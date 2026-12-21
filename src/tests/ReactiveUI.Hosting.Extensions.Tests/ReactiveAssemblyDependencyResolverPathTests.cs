// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.IO;
using ReactiveUI.Hosting.Extensions.Reactive.Plugins.Internals;
using ReactiveAssemblyDependencyResolver = ReactiveUI.Hosting.Extensions.Reactive.Plugins.Internals.AssemblyDependencyResolver;
using ReactiveAssemblyLoadContext = ReactiveUI.Hosting.Extensions.Reactive.Plugins.Internals.AssemblyLoadContext;

namespace ReactiveUI.Hosting.Extensions.Tests;

/// <summary>Contains tests for path building and early exits in the System.Reactive plug-in dependency resolver.</summary>
public class ReactiveAssemblyDependencyResolverPathTests
{
    /// <summary>Verifies that a name-less assembly name resolves to nothing.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task ResolveAssemblyToPath_WithNameLessAssemblyName_ReturnsNull()
    {
        var resolver = new ReactiveAssemblyDependencyResolver(Path.Combine(Path.GetTempPath(), "plugin.dll"));

        var resolvedPath = resolver.ResolveAssemblyToPath(new());

        await Assert.That(resolvedPath).IsNull();
    }

    /// <summary>Verifies that a file name is joined to the directory with one separator.</summary>
    /// <param name="directory">The directory that holds the file.</param>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    [Arguments("/plugins")]
    [Arguments("/plugins/")]
    public async Task CombineFilePath_WithDirectory_JoinsWithOneSeparator(string directory)
    {
        var path = ReactiveAssemblyDependencyResolver.CombineFilePath(directory, "Dependency", ".dll");

        await Assert.That(path).IsEqualTo(Path.Combine(directory, "Dependency.dll"));
    }

    /// <summary>Verifies that an empty directory leaves just the file name.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task CombineFilePath_WithEmptyDirectory_ReturnsFileName()
    {
        var path = ReactiveAssemblyDependencyResolver.CombineFilePath(string.Empty, "Dependency", ".dll");

        await Assert.That(path).IsEqualTo("Dependency.dll");
    }

    /// <summary>Verifies that a rooted name replaces the directory, as Path.Combine does.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task CombineFilePath_WithRootedName_ReturnsRootedPath()
    {
        var rooted = Path.Combine(Path.GetTempPath(), "native");

        var path = ReactiveAssemblyDependencyResolver.CombineFilePath("/plugins", rooted, ".dll");

        await Assert.That(path).IsEqualTo($"{rooted}.dll");
    }

    /// <summary>Verifies that looking up a name-less assembly name finds nothing.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task TryGetAssembly_WithNameLessAssemblyName_ReturnsFalse()
    {
        var found = ReactiveAssemblyLoadContext.Default.TryGetAssembly(new(), out var assembly);

        await Assert.That(found).IsFalse();
        await Assert.That(assembly).IsNull();
    }
}
