// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Microsoft.CodeAnalysis.Diagnostics;

namespace ReactiveUI.Hosting.Extensions.Plugins.SourceGenerators.Tests;

/// <summary>Runs one analyzer over a compilation.</summary>
internal static class AnalyzerRun
{
    /// <summary>Gets the messages an analyzer reports with one id, sorted, after checking the compilation has no errors.</summary>
    /// <param name="compilation">The compilation.</param>
    /// <param name="analyzer">The analyzer.</param>
    /// <param name="id">The diagnostic id.</param>
    /// <returns>The messages.</returns>
    /// <exception cref="InvalidOperationException">The compilation has errors, so the analyzer would test nothing.</exception>
    internal static async Task<List<string>> GetMessagesAsync(Compilation compilation, DiagnosticAnalyzer analyzer, string id)
    {
        var errors = new List<string>();
        foreach (var diagnostic in compilation.GetDiagnostics())
        {
            if (diagnostic.Severity == DiagnosticSeverity.Error)
            {
                errors.Add(diagnostic.ToString());
            }
        }

        // An analyzer reports on code that compiles; a broken case would test nothing.
        if (errors.Count > 0)
        {
            throw new InvalidOperationException(string.Join(Environment.NewLine, errors));
        }

        var messages = new List<string>();
        foreach (var diagnostic in await compilation.WithAnalyzers([analyzer]).GetAnalyzerDiagnosticsAsync().ConfigureAwait(false))
        {
            if (diagnostic.Id == id)
            {
                messages.Add(diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture));
            }
        }

        messages.Sort(StringComparer.Ordinal);
        return messages;
    }
}
