// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Threading;
using System.Threading.Tasks;

namespace ReactiveUI.Hosting.Extensions.Shared;

/// <summary>Starts a UI thread when a hosted service starts.</summary>
internal static class UiThreadStart
{
    /// <summary>Starts the UI thread unless the host has already cancelled start-up.</summary>
    /// <param name="starter">The UI thread to start.</param>
    /// <param name="cancellationToken">The host's start-up token.</param>
    /// <returns>A completed task.</returns>
    internal static Task StartUnlessCancelled(IUiThreadStarter starter, CancellationToken cancellationToken)
    {
        if (cancellationToken.IsCancellationRequested)
        {
            return Task.CompletedTask;
        }

        starter.Start();
        return Task.CompletedTask;
    }
}
