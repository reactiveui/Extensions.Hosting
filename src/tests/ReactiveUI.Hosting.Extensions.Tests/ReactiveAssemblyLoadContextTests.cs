// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using ReactiveUI.Hosting.Extensions.Reactive.Plugins;
using PluginAssemblyLoadContext = ReactiveUI.Hosting.Extensions.Reactive.Plugins.Internals.AssemblyLoadContext;

namespace ReactiveUI.Hosting.Extensions.Tests;

/// <summary>Property tests for the plugin <see cref="PluginAssemblyLoadContext"/>.</summary>
public class ReactiveAssemblyLoadContextTests
{
    /// <summary>The largest number of path detours added to a generated path.</summary>
    private const int MaxDetours = 3;

    /// <summary>The largest number of repeated reads of the loaded assembly list.</summary>
    private const int MaxReads = 3;

    /// <summary>Assemblies that are loaded in the default context and have a file on disk.</summary>
    private static readonly Assembly[] _loadedAssemblies =
    [
        typeof(Microsoft.Extensions.Hosting.IHost).Assembly,
        typeof(IPlugin).Assembly,
        typeof(ReactiveAssemblyLoadContextTests).Assembly,
    ];

    /// <summary>Generates a loaded assembly index and path detours that keep the path pointing at the same file.</summary>
    private static readonly Gen<PathCase> _pathCases = Gen.Select(
        Gen.Int[0, _loadedAssemblies.Length - 1],
        Gen.Int[0, MaxDetours],
        Gen.Int[0, MaxDetours],
        static (index, dots, parents) => new PathCase(index, dots, parents));

    /// <summary>Generates blank paths of every kind.</summary>
    private static readonly Gen<string?> _blankPaths = Gen.Select(
        Gen.OneOf(" ", "\t", "   ", string.Empty),
        Gen.Bool,
        static (blank, useNull) => useNull ? null : blank);

    /// <summary>Verifies that the context keeps the name it was created with.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task Name_AnyName_IsTheConstructorName() =>
        await Assert.That(static () => Gen.String.Sample(static name => new PluginAssemblyLoadContext(name).Name == name)).ThrowsNothing();

    /// <summary>Verifies that the default context is one shared instance named default.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task Default_AnyRead_IsTheSharedInstanceNamedDefault() =>
        await Assert.That(static () => Gen.Int[1, MaxReads].Sample(static reads =>
        {
            var first = PluginAssemblyLoadContext.Default;
            for (var read = 0; read < reads; read++)
            {
                if (!ReferenceEquals(PluginAssemblyLoadContext.Default, first))
                {
                    return false;
                }
            }

            return first.Name == "default";
        })).ThrowsNothing();

    /// <summary>Verifies that the loaded assembly list only grows between reads and always holds the known loaded assemblies.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task Assemblies_AnyReads_HoldKnownAssembliesAndNeverShrink() =>
        await Assert.That(static () => Gen.Int[1, MaxReads].Sample(static reads =>
        {
            HashSet<Assembly> previous = new(PluginAssemblyLoadContext.Assemblies);
            for (var read = 0; read < reads; read++)
            {
                HashSet<Assembly> current = new(PluginAssemblyLoadContext.Assemblies);
                if (!current.IsSupersetOf(previous) || !current.IsSupersetOf(_loadedAssemblies))
                {
                    return false;
                }

                previous = current;
            }

            return true;
        })).ThrowsNothing();

    /// <summary>Verifies that loading a loaded assembly by any equivalent path returns that assembly.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task LoadFromAssemblyPath_EquivalentPaths_ReturnLoadedAssembly() =>
        await Assert.That(static () => _pathCases.Sample(static pathCase =>
        {
            var assembly = _loadedAssemblies[pathCase.Index];
            var directory = Path.GetDirectoryName(assembly.Location)!;
            var path = directory;
            for (var dot = 0; dot < pathCase.Dots; dot++)
            {
                path = Path.Combine(path, ".");
            }

            for (var parent = 0; parent < pathCase.Parents; parent++)
            {
                path = Path.Combine(path, "..", Path.GetFileName(directory));
            }

            return ReferenceEquals(PluginAssemblyLoadContext.LoadFromAssemblyPath(Path.Combine(path, Path.GetFileName(assembly.Location))), assembly);
        })).ThrowsNothing();

    /// <summary>Verifies that a blank path is rejected with an argument exception.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task LoadFromAssemblyPath_BlankPath_ThrowsArgumentException() =>
        await Assert.That(static () => _blankPaths.Sample(static path =>
        {
            try
            {
                _ = PluginAssemblyLoadContext.LoadFromAssemblyPath(path!);
            }
            catch (ArgumentException)
            {
                return true;
            }

            return false;
        })).ThrowsNothing();

    /// <summary>Verifies that a path to a missing file fails to load.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task LoadFromAssemblyPath_MissingFile_ThrowsFileNotFoundException() =>
        await Assert.That(static () => Gen.Guid.Sample(static name =>
        {
            try
            {
                _ = PluginAssemblyLoadContext.LoadFromAssemblyPath(Path.Combine(AppContext.BaseDirectory, $"{name:N}.dll"));
            }
            catch (FileNotFoundException)
            {
                return true;
            }

            return false;
        })).ThrowsNothing();

    /// <summary>Verifies that the base context loads nothing, and a derived context returns exactly what its Load override returns for the requested name.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task LoadFromAssemblyName_AnyName_ReturnsLoadResultForThatName() =>
        await Assert.That(static () => Gen.Select(Gen.String[Gen.Char.AlphaNumeric, 1, MaxDetours + 1], Gen.Int[0, _loadedAssemblies.Length - 1]).Sample(static input =>
        {
            AssemblyName requested = new(input.Item1);
            var expected = _loadedAssemblies[input.Item2];
            PluginAssemblyLoadContext baseContext = new("base");
            RecordingLoadContext derived = new(expected);
            return baseContext.LoadFromAssemblyName(requested) is null
                && ReferenceEquals(derived.LoadFromAssemblyName(requested), expected)
                && ReferenceEquals(derived.LastRequested, requested);
        })).ThrowsNothing();

    /// <summary>Verifies that a null assembly name is rejected.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task LoadFromAssemblyName_NullName_ThrowsArgumentNullException() =>
        await Assert.That(static () => Gen.String.Sample(static name =>
        {
            try
            {
                _ = new PluginAssemblyLoadContext(name).LoadFromAssemblyName(null!);
            }
            catch (ArgumentNullException)
            {
                return true;
            }

            return false;
        })).ThrowsNothing();

    /// <summary>Verifies that the unmanaged load hooks return a null handle for any name or path.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task UnmanagedHooks_AnyName_ReturnNullHandle() =>
        await Assert.That(static () => Gen.String.Sample(static name =>
            RecordingLoadContext.CallLoadUnmanagedDllFromPath(name) == IntPtr.Zero
            && new RecordingLoadContext(typeof(object).Assembly).CallLoadUnmanagedDll(name) == IntPtr.Zero)).ThrowsNothing();

    /// <summary>Describes a loaded assembly and path detours.</summary>
    /// <param name="Index">The index of the loaded assembly.</param>
    /// <param name="Dots">The number of current-directory segments added.</param>
    /// <param name="Parents">The number of parent-and-back detours added.</param>
    private readonly record struct PathCase(int Index, int Dots, int Parents);

    /// <summary>A derived context that exposes the protected members and returns a fixed assembly.</summary>
    /// <param name="result">The assembly the Load override returns.</param>
    private sealed class RecordingLoadContext(Assembly result) : PluginAssemblyLoadContext("recording")
    {
        /// <summary>Gets the name last passed to the Load override.</summary>
        public AssemblyName? LastRequested { get; private set; }

        /// <summary>Calls the protected static unmanaged path loader.</summary>
        /// <param name="path">The path to load.</param>
        /// <returns>The returned handle.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static IntPtr CallLoadUnmanagedDllFromPath(string path) => LoadUnmanagedDllFromPath(path);

        /// <summary>Calls the protected unmanaged loader.</summary>
        /// <param name="name">The library name.</param>
        /// <returns>The returned handle.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IntPtr CallLoadUnmanagedDll(string name) => LoadUnmanagedDll(name);

        /// <inheritdoc />
        protected override Assembly Load(AssemblyName assemblyName)
        {
            LastRequested = assemblyName;
            return result;
        }
    }
}
