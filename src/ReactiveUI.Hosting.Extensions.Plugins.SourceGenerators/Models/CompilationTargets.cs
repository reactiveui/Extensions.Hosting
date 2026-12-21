// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Microsoft.CodeAnalysis;

namespace ReactiveUI.Hosting.Extensions.Plugins.SourceGenerators.Models;

/// <summary>The generator's view of a compilation for both plug-in packages.</summary>
/// <param name="Core">The target for ReactiveUI.Hosting.Extensions.Plugins, or null when it is not referenced.</param>
/// <param name="Reactive">The target for ReactiveUI.Hosting.Extensions.Plugins.Reactive, or null when it is not referenced.</param>
internal sealed record CompilationTargets(PluginTarget? Core, PluginTarget? Reactive)
{
    /// <summary>Reads a compilation for both plug-in packages.</summary>
    /// <param name="compilation">The compilation.</param>
    /// <param name="cancellationToken">Cancels the read when the compilation changes.</param>
    /// <returns>The targets.</returns>
    internal static CompilationTargets Create(Compilation compilation, CancellationToken cancellationToken) =>
        new(
            PluginTarget.Create(compilation, PluginLibrary.Core, cancellationToken),
            PluginTarget.Create(compilation, PluginLibrary.Reactive, cancellationToken));
}
