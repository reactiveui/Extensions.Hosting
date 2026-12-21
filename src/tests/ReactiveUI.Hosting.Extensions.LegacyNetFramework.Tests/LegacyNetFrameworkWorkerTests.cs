// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace ReactiveUI.Hosting.Extensions.LegacyNetFramework.Tests;

/// <summary>Verifies package behavior compiled for .NET Framework through a child worker process.</summary>
public sealed class LegacyNetFrameworkWorkerTests
{
    /// <summary>Stores the result line payload offset after the prefix and separating space.</summary>
    private const int ResultPayloadOffset = 7;

    /// <summary>Stores the maximum time allowed for the worker process to complete.</summary>
    private static readonly TimeSpan WorkerTimeout = TimeSpan.FromSeconds(30);

    /// <summary>Runs the .NET Framework worker and validates all legacy package probes.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task LegacyNetFrameworkWorker_CoversPackageCompatibilityPaths()
    {
        var workerDirectory = Path.Combine(AppContext.BaseDirectory, "LegacyNetFrameworkWorker");
        var workerPath = Path.Combine(workerDirectory, "ReactiveUI.Hosting.Extensions.LegacyNetFramework.Worker.exe");
        var normalPluginDirectory = Path.Combine(workerDirectory, "ExternalPluginFixtures", "normal");
        var reactivePluginDirectory = Path.Combine(workerDirectory, "ExternalPluginFixtures", "reactive");
        var resultPath = Path.Combine(workerDirectory, $"legacy-results-{Guid.NewGuid():N}.txt");

        await Assert.That(File.Exists(workerPath)).IsTrue();
        await Assert.That(Directory.Exists(normalPluginDirectory)).IsTrue();
        await Assert.That(Directory.Exists(reactivePluginDirectory)).IsTrue();

        using var process = new Process
        {
            StartInfo = new(workerPath)
            {
                ArgumentList = { Path.GetFileName(resultPath) },
                CreateNoWindow = true,
                RedirectStandardError = true,
                RedirectStandardOutput = true,
                UseShellExecute = false,
                WorkingDirectory = workerDirectory,
            },
        };

        _ = process.Start();
        var standardOutputTask = process.StandardOutput.ReadToEndAsync();
        var standardErrorTask = process.StandardError.ReadToEndAsync();
        var exitCode = await WaitForNormalExitCodeAsync(process, WorkerTimeout);
        var standardOutput = await standardOutputTask;
        var standardError = await standardErrorTask;

        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(standardError).IsEmpty();

        await Assert.That(standardOutput).IsEmpty();
        await Assert.That(File.Exists(resultPath)).IsTrue();

        var results = ParseResults(await File.ReadAllTextAsync(resultPath));
        await Assert.That(results["resource_mutex"]).IsEqualTo("PASS");
        await Assert.That(results["base_ui_thread"]).IsEqualTo("PASS");
        await Assert.That(results["normal_plugin_load"]).IsEqualTo("PASS");
        await Assert.That(results["reactive_plugin_load"]).IsEqualTo("PASS");
        await Assert.That(results["missing_plugin_load"]).IsEqualTo("PASS");
        await Assert.That(results["log4net_finalizer"]).IsEqualTo("PASS");
    }

    /// <summary>Waits for the worker process and terminates it when it exceeds the timeout.</summary>
    /// <param name="process">The worker process.</param>
    /// <param name="timeout">The maximum time to wait.</param>
    /// <returns>A task whose result is the exit code of a normal exit, or null when the worker timed out or was ended by a signal.</returns>
    private static async Task<int?> WaitForNormalExitCodeAsync(Process process, TimeSpan timeout)
    {
        using var timeoutSource = new CancellationTokenSource(timeout);
        try
        {
#if NET11_0_OR_GREATER
            // The exit status tells a normal exit apart from termination by a signal, which ExitCode alone cannot.
            var status = await process.WaitForExitStatusAsync(timeoutSource.Token);
            if (!status.Canceled)
            {
                return status.Signal is null ? status.ExitCode : null;
            }
#else
            await process.WaitForExitAsync(timeoutSource.Token);
            return process.ExitCode;
#endif
        }
        catch (OperationCanceledException)
        {
        }

        KillIfRunning(process);
        return null;
    }

    /// <summary>Ends a worker that overran its timeout, ignoring one that exited in the meantime.</summary>
    /// <param name="process">The worker process.</param>
    private static void KillIfRunning(Process process)
    {
        try
        {
            process.Kill(entireProcessTree: true);
        }
        catch (InvalidOperationException)
        {
        }
    }

    /// <summary>Parses worker result lines from the worker result file.</summary>
    /// <param name="standardOutput">The result file content.</param>
    /// <returns>The probe names and pass/fail markers reported by the worker.</returns>
    private static Dictionary<string, string> ParseResults(string standardOutput)
    {
        var results = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var line in standardOutput.Split([Environment.NewLine], StringSplitOptions.RemoveEmptyEntries))
        {
            if (!line.StartsWith("RESULT ", StringComparison.Ordinal))
            {
                continue;
            }

            var parts = line[ResultPayloadOffset..].Split(['='], count: 2);
            if (parts.Length == 2)
            {
                results[parts[0]] = parts[1];
            }
        }

        return results;
    }
}
