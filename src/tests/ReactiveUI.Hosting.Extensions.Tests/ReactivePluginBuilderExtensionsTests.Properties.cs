// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.IO;
using Microsoft.Extensions.FileSystemGlobbing;
using ReactiveUI.Hosting.Extensions.Reactive.Plugins;
using ReactiveUI.Hosting.Extensions.Reactive.Plugins.Internals;

namespace ReactiveUI.Hosting.Extensions.Tests;

/// <summary>Property tests for <see cref="PluginBuilderExtensions"/>.</summary>
public partial class ReactivePluginBuilderExtensionsTests
{
    /// <summary>The glob that matches every file.</summary>
    private const string MatchAllGlob = "*";

    /// <summary>The glob that matches every .dll file.</summary>
    private const string MatchDllGlob = "*.dll";

    /// <summary>The extension the .dll glob matches.</summary>
    private const string DllExtension = ".dll";

    /// <summary>The largest number of files in a generated directory.</summary>
    private const int MaxFiles = 6;

    /// <summary>The largest number of globs passed in one call.</summary>
    private const int MaxGlobs = 3;

    /// <summary>The largest stem length of a generated file name.</summary>
    private const int MaxStemLength = 3;

    /// <summary>The largest number of path segments in a generated directory.</summary>
    private const int MaxSegments = 4;

    /// <summary>The largest number of directories passed in one call.</summary>
    private const int MaxDirectories = 4;

    /// <summary>The call kind that uses the parameterless overload.</summary>
    private const int ParameterlessRequire = 0;

    /// <summary>The call kind that passes true.</summary>
    private const int RequireTrue = 1;

    /// <summary>The number of different RequirePlugins call forms.</summary>
    private const int RequireCallKinds = 3;

    /// <summary>The largest number of calls in a RequirePlugins sequence.</summary>
    private const int MaxRequireCalls = 6;

    /// <summary>The path segments used to build generated directories, including dot segments.</summary>
    private static readonly string[] _segments = ["a", "bb", "..", ".", "c d"];

    /// <summary>Calls each params method with a null array.</summary>
    private static readonly Action<IPluginBuilder>[] _nullArrayCalls =
    [
        static builder => builder.AddScanDirectories(null!),
        static builder => builder.IncludeFrameworks(null!),
        static builder => builder.ExcludeFrameworks(null!),
        static builder => builder.IncludePlugins(null!),
        static builder => builder.ExcludePlugins(null!),
    ];

    /// <summary>Generates file names with a few extensions.</summary>
    private static readonly Gen<string> _fileNames = Gen.Select(
        Gen.String[Gen.Char["abcd"], 1, MaxStemLength],
        Gen.OneOf(DllExtension, ".txt", ".so"),
        static (stem, extension) => $"{stem}{extension}");

    /// <summary>Generates globs: a literal name, every .dll file, or every file.</summary>
    private static readonly Gen<string> _globs = Gen.OneOf(
        _fileNames,
        Gen.Const(MatchDllGlob),
        Gen.Const(MatchAllGlob));

    /// <summary>Generates a file set with include and exclude globs.</summary>
    private static readonly Gen<GlobInput> _globInputs = Gen.Select(
        _fileNames.HashSet[0, MaxFiles],
        _globs.Array[0, MaxGlobs],
        _globs.Array[0, MaxGlobs],
        static (files, includes, excludes) => new GlobInput(files, includes, excludes));

    /// <summary>Generates directory strings with dot segments, optional leading and trailing separators.</summary>
    private static readonly Gen<string> _directories = Gen.Select(
        Gen.Int[0, _segments.Length - 1].Array[1, MaxSegments],
        Gen.Bool,
        Gen.Bool,
        static (indexes, rooted, trailing) =>
        {
            var parts = new string[indexes.Length];
            for (var index = 0; index < indexes.Length; index++)
            {
                parts[index] = _segments[indexes[index]];
            }

            var joined = string.Join('/', parts);
            return $"{(rooted ? "/" : string.Empty)}{joined}{(trailing ? "/" : string.Empty)}";
        });

    /// <summary>Verifies that AddScanDirectories appends each directory's full path to both lists and keeps earlier entries.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task AddScanDirectories_AnyDirectories_AppendsFullPathsToBothLists() =>
        await Assert.That(static () => Gen.Select(_directories.Array[0, MaxDirectories], _directories.Array[0, MaxDirectories]).Sample(static input =>
        {
            PluginBuilder builder = new();
            foreach (var existing in input.Item1)
            {
                builder.FrameworkDirectories.Add(existing);
                builder.PluginDirectories.Add(existing);
            }

            builder.AddScanDirectories(input.Item2);

            var expectedCount = input.Item1.Length + input.Item2.Length;
            if (builder.FrameworkDirectories.Count != expectedCount || builder.PluginDirectories.Count != expectedCount)
            {
                return false;
            }

            for (var index = 0; index < input.Item1.Length; index++)
            {
                if (builder.FrameworkDirectories[index] != input.Item1[index] || builder.PluginDirectories[index] != input.Item1[index])
                {
                    return false;
                }
            }

            for (var index = 0; index < input.Item2.Length; index++)
            {
                var expected = Path.GetFullPath(input.Item2[index]);
                var position = input.Item1.Length + index;
                if (builder.FrameworkDirectories[position] != expected || builder.PluginDirectories[position] != expected)
                {
                    return false;
                }
            }

            return true;
        })).ThrowsNothing();

    /// <summary>Verifies that a null builder ignores directories, globs and requirements without throwing.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task Extensions_NullBuilder_IgnoreValidArguments() =>
        await Assert.That(static () => Gen.Select(_directories.Array[0, MaxDirectories], _globs.Array[0, MaxGlobs]).Sample(static input =>
        {
            IPluginBuilder builder = null!;
            builder.AddScanDirectories(input.Item1);
            builder.IncludeFrameworks(input.Item2);
            builder.ExcludeFrameworks(input.Item2);
            builder.IncludePlugins(input.Item2);
            builder.ExcludePlugins(input.Item2);
            return true;
        })).ThrowsNothing();

    /// <summary>Verifies that every params method rejects a null array for any builder.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task Extensions_NullArray_ThrowsArgumentNullException() =>
        await Assert.That(static () => Gen.Select(Gen.Int[0, _nullArrayCalls.Length - 1], Gen.Bool).Sample(static input =>
        {
            IPluginBuilder builder = input.Item2 ? new PluginBuilder() : null!;
            try
            {
                _nullArrayCalls[input.Item1](builder);
            }
            catch (ArgumentNullException)
            {
                return true;
            }

            return false;
        })).ThrowsNothing();

    /// <summary>Verifies that the framework matcher matches exactly the files the include and exclude globs select, and leaves the plugin matcher alone.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task FrameworkGlobs_AnyIncludesAndExcludes_MatchModelAndIsolatePluginMatcher() =>
        await Assert.That(static () => _globInputs.Sample(static input => GlobsMatchModel(input, frameworks: true))).ThrowsNothing();

    /// <summary>Verifies that the plugin matcher matches exactly the files the include and exclude globs select, and leaves the framework matcher alone.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task PluginGlobs_AnyIncludesAndExcludes_MatchModelAndIsolateFrameworkMatcher() =>
        await Assert.That(static () => _globInputs.Sample(static input => GlobsMatchModel(input, frameworks: false))).ThrowsNothing();

    /// <summary>Verifies that including everything and then excluding one existing file removes only that file.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task Globs_IncludeAllThenExcludeOneFile_RemovesOnlyThatFile() =>
        await Assert.That(static () => Gen.Select(_fileNames.HashSet[1, MaxFiles], Gen.Bool).Sample(static input =>
        {
            using var enumerator = input.Item1.GetEnumerator();
            _ = enumerator.MoveNext();
            var excluded = enumerator.Current;

            var directory = CreateFiles(input.Item1);
            try
            {
                PluginBuilder builder = new();
                if (input.Item2)
                {
                    builder.IncludeFrameworks(MatchAllGlob);
                    builder.ExcludeFrameworks(excluded);
                }
                else
                {
                    builder.IncludePlugins(MatchAllGlob);
                    builder.ExcludePlugins(excluded);
                }

                var actual = ResultNames(input.Item2 ? builder.FrameworkMatcher : builder.PluginMatcher, directory);
                var expected = new HashSet<string>(input.Item1);
                _ = expected.Remove(excluded);
                return actual.SetEquals(expected);
            }
            finally
            {
                Directory.Delete(directory, recursive: true);
            }
        })).ThrowsNothing();

    /// <summary>Verifies that the last RequirePlugins call decides the flag, and the parameterless overload requires plugins.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task RequirePlugins_AnyCallSequence_LastCallWins() =>
        await Assert.That(static () => Gen.Int[0, RequireCallKinds - 1].Array[1, MaxRequireCalls].Sample(static calls =>
        {
            PluginBuilder builder = new();
            var expected = false;
            foreach (var call in calls)
            {
                if (call == ParameterlessRequire)
                {
                    builder.RequirePlugins();
                    expected = true;
                }
                else
                {
                    var failIfNone = call == RequireTrue;
                    builder.RequirePlugins(failIfNone);
                    expected = failIfNone;
                }

                if (builder.FailIfNoPlugins != expected)
                {
                    return false;
                }
            }

            return true;
        })).ThrowsNothing();

    /// <summary>Verifies that both RequirePlugins overloads reject a null builder.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task RequirePlugins_NullBuilder_ThrowsArgumentNullException() =>
        await Assert.That(static () => Gen.Select(Gen.Bool, Gen.Bool).Sample(static input =>
        {
            IPluginBuilder builder = null!;
            try
            {
                if (input.Item1)
                {
                    builder.RequirePlugins();
                }
                else
                {
                    builder.RequirePlugins(input.Item2);
                }
            }
            catch (ArgumentNullException)
            {
                return true;
            }

            return false;
        })).ThrowsNothing();

    /// <summary>Creates a temporary directory holding empty files with the given names.</summary>
    /// <param name="names">The file names.</param>
    /// <returns>The directory path.</returns>
    private static string CreateFiles(HashSet<string> names)
    {
        var directory = Directory.CreateTempSubdirectory("pluginglobs").FullName;
        foreach (var name in names)
        {
            File.WriteAllBytes(Path.Combine(directory, name), []);
        }

        return directory;
    }

    /// <summary>Gets the file names a matcher returns for a directory, checking every result is a full path inside it.</summary>
    /// <param name="matcher">The matcher.</param>
    /// <param name="directory">The directory to search.</param>
    /// <returns>The matched file names, or an empty set when a result is not a path in the directory.</returns>
    private static HashSet<string> ResultNames(Matcher matcher, string directory)
    {
        HashSet<string> names = new();
        foreach (var path in matcher.GetResultsInFullPath(directory))
        {
            if (!Path.IsPathRooted(path) || Path.GetDirectoryName(path) != directory)
            {
                return [];
            }

            _ = names.Add(Path.GetFileName(path));
        }

        return names;
    }

    /// <summary>Checks whether a glob selects a file name.</summary>
    /// <param name="glob">The generated glob.</param>
    /// <param name="file">The file name.</param>
    /// <returns>True when the glob matches the name.</returns>
    private static bool GlobMatches(string glob, string file) => glob switch
    {
        MatchAllGlob => true,
        MatchDllGlob => file.EndsWith(DllExtension, StringComparison.Ordinal),
        _ => glob == file,
    };

    /// <summary>Checks whether any glob in a list selects a file name.</summary>
    /// <param name="globs">The globs.</param>
    /// <param name="file">The file name.</param>
    /// <returns>True when at least one glob matches.</returns>
    private static bool AnyGlobMatches(string[] globs, string file)
    {
        foreach (var glob in globs)
        {
            if (GlobMatches(glob, file))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Runs one glob scenario against real files and compares with the model.</summary>
    /// <param name="input">The files and globs.</param>
    /// <param name="frameworks">True to use the framework matcher, false for the plugin matcher.</param>
    /// <returns>True when the selected matcher matches the model and the other matcher matches nothing.</returns>
    private static bool GlobsMatchModel(GlobInput input, bool frameworks)
    {
        var directory = CreateFiles(input.Files);
        try
        {
            PluginBuilder builder = new();
            if (frameworks)
            {
                builder.IncludeFrameworks(input.Includes);
                builder.ExcludeFrameworks(input.Excludes);
            }
            else
            {
                builder.IncludePlugins(input.Includes);
                builder.ExcludePlugins(input.Excludes);
            }

            var selected = ResultNames(frameworks ? builder.FrameworkMatcher : builder.PluginMatcher, directory);
            var other = ResultNames(frameworks ? builder.PluginMatcher : builder.FrameworkMatcher, directory);

            HashSet<string> expected = new();
            foreach (var file in input.Files)
            {
                if (AnyGlobMatches(input.Includes, file) && !AnyGlobMatches(input.Excludes, file))
                {
                    _ = expected.Add(file);
                }
            }

            return other.Count == 0 && selected.SetEquals(expected);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>Describes a directory of files and the globs applied to it.</summary>
    /// <param name="Files">The file names in the directory.</param>
    /// <param name="Includes">The include globs.</param>
    /// <param name="Excludes">The exclude globs.</param>
    private readonly record struct GlobInput(HashSet<string> Files, string[] Includes, string[] Excludes)
    {
        /// <inheritdoc />
        public override string ToString() =>
            $"Files [{string.Join(", ", Files)}] Include [{string.Join(", ", Includes)}] Exclude [{string.Join(", ", Excludes)}]";
    }
}
