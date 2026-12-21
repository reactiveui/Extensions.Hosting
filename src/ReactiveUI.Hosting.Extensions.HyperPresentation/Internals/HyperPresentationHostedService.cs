// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Hosting;

namespace ReactiveUI.Hosting.Extensions.HyperPresentation.Internals;

/// <summary>Runs the HyperPresentation window when the host starts.</summary>
/// <param name="thread">The thread that runs the window.</param>
internal sealed class HyperPresentationHostedService(HyperPresentationThread thread) : IHostedService
{
    /// <summary>Runs the window on the calling thread and returns once it closes.</summary>
    /// <param name="cancellationToken">Skips the window when already cancelled.</param>
    /// <returns>A completed task.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Task StartAsync(CancellationToken cancellationToken) =>
        UiThreadStart.StartUnlessCancelled(thread, cancellationToken);

    /// <summary>Does nothing: the window closed before <see cref="StartAsync"/> returned.</summary>
    /// <param name="cancellationToken">Not used.</param>
    /// <returns>A completed task.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
