// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Reflection;
using System.Runtime.CompilerServices;

namespace ReactiveUI.Hosting.Extensions.Plugins.SourceGenerators.Tests;

/// <summary>Compares a generator run's sources with the approved <c>.verified.cs</c> files in the Snapshots folder.</summary>
/// <remarks>Set <c>ACCEPT_SNAPSHOTS</c> to any value to approve the current output instead.</remarks>
internal static class GeneratorSnapshot
{
    /// <summary>The environment variable that approves the current output.</summary>
    private const string AcceptVariable = "ACCEPT_SNAPSHOTS";

    /// <summary>The assembly metadata key that records the Snapshots folder.</summary>
    private const string DirectoryMetadataKey = "GeneratorSnapshotDirectory";

    /// <summary>The suffix of an approved snapshot.</summary>
    private const string VerifiedSuffix = ".verified.cs";

    /// <summary>The suffix of output that did not match its approved snapshot.</summary>
    private const string ReceivedSuffix = ".received.cs";

    /// <summary>The placeholder that stands for the generator's version, so a release does not change every snapshot.</summary>
    private const string VersionPlaceholder = "{GeneratorVersion}";

    /// <summary>The generator's version, as it appears in the GeneratedCode attribute.</summary>
    private static readonly string GeneratorVersion = $"\"{typeof(PluginProviderGenerator).Assembly.GetName().Version}\"";

    /// <summary>The folder that holds the snapshots.</summary>
    private static readonly string SnapshotDirectory = ReadSnapshotDirectory();

    /// <summary>Gets the problems found comparing a run's sources with the snapshots named after a scenario.</summary>
    /// <param name="driver">The driver after a run.</param>
    /// <param name="scenario">The scenario name, which starts every snapshot file name of the run.</param>
    /// <returns>The mismatched, new and no-longer-generated snapshots; empty when they all match.</returns>
    internal static async Task<List<string>> CompareAsync(GeneratorDriver driver, string scenario)
    {
        var prefix = $"{scenario}#";
        var accept = !string.IsNullOrEmpty(Environment.GetEnvironmentVariable(AcceptVariable));
        var produced = new HashSet<string>(StringComparer.Ordinal);
        var problems = new List<string>();
        foreach (var result in driver.GetRunResult().Results)
        {
            foreach (var source in result.GeneratedSources)
            {
                // The shared root is left out of the file name to keep the path within the Windows limit of 260 characters.
                var name = $"{prefix}{Path.GetFileNameWithoutExtension(source.HintName).Replace("ReactiveUI.Hosting.Extensions.", string.Empty, StringComparison.Ordinal)}";
                _ = produced.Add(name);
                var text = $"//HintName: {source.HintName}\n{Normalize(source.SourceText.ToString())}";
                if (!await StoreAsync(Path.Combine(SnapshotDirectory, name), text, accept).ConfigureAwait(false))
                {
                    problems.Add($"{name}{VerifiedSuffix} does not match the output; see {name}{ReceivedSuffix}");
                }
            }
        }

        foreach (var snapshot in Directory.EnumerateFiles(SnapshotDirectory, $"{prefix}*{VerifiedSuffix}"))
        {
            var fileName = Path.GetFileName(snapshot);
            if (produced.Contains(fileName[..^VerifiedSuffix.Length]))
            {
                continue;
            }

            if (accept)
            {
                File.Delete(snapshot);
            }
            else
            {
                problems.Add($"{fileName} is no longer generated");
            }
        }

        return problems;
    }

    /// <summary>Compares one output with its snapshot, approving or recording it as asked.</summary>
    /// <param name="basePath">The snapshot path without its suffix.</param>
    /// <param name="text">The output.</param>
    /// <param name="accept">Whether to approve the output.</param>
    /// <returns>true when the output matches, or was approved.</returns>
    private static async Task<bool> StoreAsync(string basePath, string text, bool accept)
    {
        var verifiedPath = basePath + VerifiedSuffix;
        var receivedPath = basePath + ReceivedSuffix;

        // A matching snapshot is left as it is, so approving never rewrites unchanged files.
        if (File.Exists(verifiedPath) && Normalize(await File.ReadAllTextAsync(verifiedPath).ConfigureAwait(false)) == text)
        {
            File.Delete(receivedPath);
            return true;
        }

        if (accept)
        {
            await File.WriteAllTextAsync(verifiedPath, text).ConfigureAwait(false);
            File.Delete(receivedPath);
            return true;
        }

        await File.WriteAllTextAsync(receivedPath, text).ConfigureAwait(false);
        return false;
    }

    /// <summary>Reads the Snapshots folder that the build recorded.</summary>
    /// <returns>The folder.</returns>
    /// <exception cref="InvalidOperationException">The build recorded no folder.</exception>
    private static string ReadSnapshotDirectory()
    {
        foreach (var attribute in typeof(GeneratorSnapshot).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>())
        {
            if (attribute.Key == DirectoryMetadataKey && !string.IsNullOrEmpty(attribute.Value))
            {
                return attribute.Value;
            }
        }

        throw new InvalidOperationException($"The test assembly records no '{DirectoryMetadataKey}' assembly metadata.");
    }

    /// <summary>Makes line endings the same on every operating system and replaces the generator version with a placeholder.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The normalised text.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static string Normalize(string text) =>
        text.Replace("\r\n", "\n", StringComparison.Ordinal).Replace(GeneratorVersion, $"\"{VersionPlaceholder}\"", StringComparison.Ordinal);
}
