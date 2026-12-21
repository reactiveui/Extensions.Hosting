// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.IO;
using ReactiveUI.Hosting.Extensions.Reactive.Plugins.Internals;
using PluginAssemblyDependencyResolver = ReactiveUI.Hosting.Extensions.Reactive.Plugins.Internals.AssemblyDependencyResolver;

namespace ReactiveUI.Hosting.Extensions.Tests;

/// <summary>Property tests for the plugin <see cref="PluginAssemblyDependencyResolver"/>.</summary>
public class ReactiveAssemblyDependencyResolverTests
{
    /// <summary>The managed assembly extension the resolver appends.</summary>
    private const string ManagedExtension = ".dll";

    /// <summary>The largest number of files in the plugin directory.</summary>
    private const int MaxFiles = 6;

    /// <summary>The largest number of queries per sample.</summary>
    private const int MaxQueries = 6;

    /// <summary>The largest stem length of a generated name.</summary>
    private const int MaxStemLength = 2;

    /// <summary>Generates file stems from a small alphabet so queries and files collide often.</summary>
    private static readonly Gen<string> _stems = Gen.String[Gen.Char["ab"], 1, MaxStemLength];

    /// <summary>Generates managed and native file names, with and without extensions.</summary>
    private static readonly Gen<string> _fileNames = Gen.Select(
        _stems,
        Gen.OneOf(ManagedExtension, ".so", ".dylib"),
        static (stem, extension) => $"{stem}{extension}");

    /// <summary>Generates unmanaged queries: a bare stem or a name with an extension.</summary>
    private static readonly Gen<string> _unmanagedQueries = Gen.OneOf(_stems, _fileNames);

    /// <summary>Generates the files present and the queries asked.</summary>
    private static readonly Gen<ResolverInput> _inputs = Gen.Select(
        _fileNames.HashSet[0, MaxFiles],
        _stems.Array[0, MaxQueries],
        _unmanagedQueries.Array[0, MaxQueries],
        static (files, managed, unmanaged) => new ResolverInput(files, managed, unmanaged));

    /// <summary>Generates blank strings of every kind.</summary>
    private static readonly Gen<string?> _blankNames = Gen.Select(
        Gen.OneOf(" ", "\t", "  \t ", string.Empty),
        Gen.Bool,
        static (blank, useNull) => useNull ? null : blank);

    /// <summary>Verifies that managed assemblies resolve to a sibling file named after the assembly with a .dll extension, or null when absent.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task ResolveAssemblyToPath_AnyAssemblyName_ResolvesSiblingDllOnlyWhenPresent() =>
        await Assert.That(static () => _inputs.Sample(static input => WithFiles(input, ManagedResolvesToModel))).ThrowsNothing();

    /// <summary>Verifies that unmanaged libraries resolve to a sibling file, adding .dll only when the name has no extension, or null when absent.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task ResolveUnmanagedDllToPath_AnyLibraryName_AppendsDllOnlyWithoutExtension() =>
        await Assert.That(static () => _inputs.Sample(static input => WithFiles(input, UnmanagedResolvesToModel))).ThrowsNothing();

    /// <summary>Verifies that a blank unmanaged library name is rejected with an argument exception.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task ResolveUnmanagedDllToPath_BlankName_ThrowsArgumentException() =>
        await Assert.That(static () => _blankNames.Sample(static name =>
        {
            PluginAssemblyDependencyResolver resolver = new(Path.Combine(Path.GetTempPath(), "plugin.dll"));
            try
            {
                _ = resolver.ResolveUnmanagedDllToPath(name!);
            }
            catch (ArgumentException)
            {
                return true;
            }

            return false;
        })).ThrowsNothing();

    /// <summary>Verifies that a null assembly name is rejected with a null argument exception.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task ResolveAssemblyToPath_NullAssemblyName_ThrowsArgumentNullException() =>
        await Assert.That(static () => Gen.String.Sample(static pluginPath =>
        {
            PluginAssemblyDependencyResolver resolver = new(pluginPath);
            try
            {
                _ = resolver.ResolveAssemblyToPath(null!);
            }
            catch (ArgumentNullException)
            {
                return true;
            }

            return false;
        })).ThrowsNothing();

    /// <summary>Creates a directory with the input's files, runs a check and deletes the directory.</summary>
    /// <param name="input">The files and queries.</param>
    /// <param name="check">The check to run with the resolver, the directory and the input.</param>
    /// <returns>The check result.</returns>
    private static bool WithFiles(ResolverInput input, Func<PluginAssemblyDependencyResolver, string, ResolverInput, bool> check)
    {
        var directory = Directory.CreateTempSubdirectory("resolver").FullName;
        try
        {
            foreach (var file in input.Files)
            {
                File.WriteAllBytes(Path.Combine(directory, file), []);
            }

            return check(new(Path.Combine(directory, "plugin.dll")), directory, input);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>Compares managed resolution with the model.</summary>
    /// <param name="resolver">The resolver under test.</param>
    /// <param name="directory">The plugin directory.</param>
    /// <param name="input">The files and queries.</param>
    /// <returns>True when every query resolves as modelled.</returns>
    private static bool ManagedResolvesToModel(PluginAssemblyDependencyResolver resolver, string directory, ResolverInput input)
    {
        foreach (var stem in input.Managed)
        {
            var expectedFile = $"{stem}{ManagedExtension}";
            var expected = input.Files.Contains(expectedFile) ? Path.Combine(directory, expectedFile) : null;
            if (resolver.ResolveAssemblyToPath(new(stem)) != expected)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Compares unmanaged resolution with the model.</summary>
    /// <param name="resolver">The resolver under test.</param>
    /// <param name="directory">The plugin directory.</param>
    /// <param name="input">The files and queries.</param>
    /// <returns>True when every query resolves as modelled.</returns>
    private static bool UnmanagedResolvesToModel(PluginAssemblyDependencyResolver resolver, string directory, ResolverInput input)
    {
        foreach (var query in input.Unmanaged)
        {
            var expectedFile = query.Contains('.', StringComparison.Ordinal) ? query : $"{query}{ManagedExtension}";
            var expected = input.Files.Contains(expectedFile) ? Path.Combine(directory, expectedFile) : null;
            if (resolver.ResolveUnmanagedDllToPath(query) != expected)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Describes the files in a plugin directory and the names asked for.</summary>
    /// <param name="Files">The file names present.</param>
    /// <param name="Managed">The managed assembly simple names asked for.</param>
    /// <param name="Unmanaged">The unmanaged library names asked for.</param>
    private readonly record struct ResolverInput(HashSet<string> Files, string[] Managed, string[] Unmanaged)
    {
        /// <inheritdoc />
        public override string ToString() =>
            $"Files [{string.Join(", ", Files)}] Managed [{string.Join(", ", Managed)}] Unmanaged [{string.Join(", ", Unmanaged)}]";
    }
}
