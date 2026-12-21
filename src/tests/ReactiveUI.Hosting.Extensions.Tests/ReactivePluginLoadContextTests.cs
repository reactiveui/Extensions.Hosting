// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using ReactiveUI.Hosting.Extensions.Reactive.Plugins.Internals;

namespace ReactiveUI.Hosting.Extensions.Tests;

/// <summary>Property tests for the plugin load context that resolves a plugin's dependencies from its own directory.</summary>
public class ReactivePluginLoadContextTests
{
    /// <summary>The largest number of files in the plugin directory.</summary>
    private const int MaxFiles = 6;

    /// <summary>The largest stem length of a generated name.</summary>
    private const int MaxStemLength = 2;

    /// <summary>The iteration count for checks that load an assembly into a new context.</summary>
    private const int LoadIterations = 8;

    /// <summary>The number of load outcomes the assembly load check draws from.</summary>
    private const int LoadOutcomeCount = 3;

    /// <summary>The load outcome where the assembly is already loaded.</summary>
    private const int AlreadyLoaded = 0;

    /// <summary>The load outcome where the assembly sits next to the plugin.</summary>
    private const int PluginLocal = 1;

    /// <summary>The plugin fixture file name.</summary>
    private const string FixtureFileName = "ReactiveUI.Hosting.Extensions.PluginLoading.Reactive.Fixture.dll";

    /// <summary>The file name of a plugin in a plugin directory.</summary>
    private const string PluginFileName = "plugin.dll";

    /// <summary>The name given to contexts in these checks.</summary>
    private const string PluginContextName = "plugin";

    /// <summary>The managed assembly extension the resolver appends.</summary>
    private const string ManagedExtension = ".dll";

    /// <summary>Generates file stems from a small alphabet so queries and files collide often.</summary>
    private static readonly Gen<string> _stems = Gen.String[Gen.Char["ab"], 1, MaxStemLength];

    /// <summary>Generates the files present and the stem asked for.</summary>
    private static readonly Gen<(HashSet<string> Files, string Stem)> _inputs = Gen.Select(
        _stems.HashSet[0, MaxFiles],
        _stems,
        static (stems, stem) => (WithExtension(stems), stem));

    /// <summary>Verifies that the context name is the one it was created with.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task Name_AnyName_IsTheConstructorName() =>
        await Assert.That(static () => Gen.String.Sample(static name => new PluginLoadContext(Path.Combine(AppContext.BaseDirectory, PluginFileName), name).Name == name)).ThrowsNothing();

    /// <summary>Verifies that assembly paths resolve to a sibling .dll of the plugin, or null when it is absent.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task ResolveAssemblyPath_AnyAssemblyName_ResolvesSiblingDllOnlyWhenPresent() =>
        await Assert.That(static () => _inputs.Sample(static input =>
        {
            var directory = Directory.CreateTempSubdirectory("loadcontext").FullName;
            try
            {
                foreach (var file in input.Files)
                {
                    File.WriteAllBytes(Path.Combine(directory, file), []);
                }

                PluginLoadContext context = new(Path.Combine(directory, PluginFileName), PluginContextName);
                var expectedFile = $"{input.Stem}{ManagedExtension}";
                var expected = input.Files.Contains(expectedFile) ? Path.Combine(directory, expectedFile) : null;
                return context.ResolveAssemblyPath(new(input.Stem)) == expected;
            }
            finally
            {
                Directory.Delete(directory, recursive: true);
            }
        })).ThrowsNothing();

    /// <summary>Verifies that an unmanaged library that is not next to the plugin loads as a null handle.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task LoadUnmanagedLibrary_MissingLibrary_ReturnsNullHandle() =>
        await Assert.That(static () => Gen.Guid.Sample(static name =>
            new PluginLoadContext(Path.Combine(AppContext.BaseDirectory, PluginFileName), PluginContextName).LoadUnmanagedLibrary($"{name:N}") == IntPtr.Zero)).ThrowsNothing();

    /// <summary>Verifies that an unmanaged library next to the plugin loads as a real handle.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task LoadUnmanagedLibrary_ExistingLibrary_ReturnsRealHandle() =>
        await Assert.That(static () => Gen.Bool.Sample(static withExtension =>
        {
            var runtimeDirectory = RuntimeEnvironment.GetRuntimeDirectory();
            var fileName = RuntimeLibraryFileName();
            var libraryName = withExtension ? fileName : Path.GetFileNameWithoutExtension(fileName);
            PluginLoadContext context = new(Path.Combine(runtimeDirectory, PluginFileName), PluginContextName);

            // Without an extension the resolver looks for a .dll, which only the Windows runtime library is.
            var expectLoaded = withExtension || OperatingSystem.IsWindows();
            return (context.LoadUnmanagedLibrary(libraryName) != IntPtr.Zero) == expectLoaded;
        })).ThrowsNothing();

    /// <summary>Verifies that an assembly already loaded by default is returned, one next to the plugin is loaded from there, and an unknown one yields null.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task TryLoadFromAssemblyName_AnyOutcome_ReturnsExpectedAssembly() =>
        await Assert.That(static () => Gen.Int[0, LoadOutcomeCount - 1].Sample(LoadsAsExpected, iter: LoadIterations)).ThrowsNothing();

    /// <summary>Adds the managed extension to each stem.</summary>
    /// <param name="stems">The stems.</param>
    /// <returns>The file names.</returns>
    private static HashSet<string> WithExtension(HashSet<string> stems)
    {
        HashSet<string> files = new();
        foreach (var stem in stems)
        {
            _ = files.Add($"{stem}{ManagedExtension}");
        }

        return files;
    }

    /// <summary>Gets the file name of the native runtime library for the current platform.</summary>
    /// <returns>The native runtime library file name.</returns>
    private static string RuntimeLibraryFileName()
    {
        if (OperatingSystem.IsWindows())
        {
            return "coreclr.dll";
        }

        return OperatingSystem.IsMacOS() ? "libcoreclr.dylib" : "libcoreclr.so";
    }

    /// <summary>Runs one assembly load outcome and checks the result.</summary>
    /// <param name="outcome">Already loaded, plugin local, or unknown.</param>
    /// <returns>True when the context returns what the outcome requires.</returns>
    private static bool LoadsAsExpected(int outcome)
    {
        if (outcome == AlreadyLoaded)
        {
            var loaded = typeof(ReactivePluginLoadContextTests).Assembly;
            PluginLoadContext context = new(loaded.Location, nameof(loaded));
            return ReferenceEquals(context.TryLoadFromAssemblyName(loaded.GetName()), loaded);
        }

        if (outcome == PluginLocal)
        {
            var path = Path.Combine(AppContext.BaseDirectory, "ExternalPluginFixtures", "reactive", FixtureFileName);
            var name = AssemblyName.GetAssemblyName(path);
            var assembly = new PluginLoadContext(path, name.Name!).TryLoadFromAssemblyName(name);
            return assembly is not null
                && assembly.GetName().Name == name.Name
                && Path.GetFullPath(assembly.Location) == Path.GetFullPath(path);
        }

        PluginLoadContext unknown = new(Path.Combine(AppContext.BaseDirectory, PluginFileName), "unknown");
        return unknown.TryLoadFromAssemblyName(new($"Missing.{Guid.NewGuid():N}")) is null;
    }
}
