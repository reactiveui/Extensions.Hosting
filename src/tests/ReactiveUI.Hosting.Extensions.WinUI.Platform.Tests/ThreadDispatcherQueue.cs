// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Microsoft.UI.Dispatching;

namespace ReactiveUI.Hosting.Extensions.WinUI.Platform.Tests;

/// <summary>Gives each test thread one dispatcher queue that lives as long as the thread.</summary>
internal static class ThreadDispatcherQueue
{
    /// <summary>The controller that owns the calling thread's queue.</summary>
    /// <remarks>
    /// The queue shuts down when its controller is collected. Tests share pool threads, so a controller dropped by one test
    /// would stop the queue a later test on the same thread found and relied on. Holding it per thread keeps every queue alive.
    /// </remarks>
    [ThreadStatic]
    private static DispatcherQueueController? _controller;

    /// <summary>Creates the calling thread's dispatcher queue when it has none.</summary>
    /// <returns>The calling thread's dispatcher queue.</returns>
    internal static DispatcherQueue Ensure()
    {
        if (DispatcherQueue.GetForCurrentThread() is { } existing)
        {
            return existing;
        }

        _controller = DispatcherQueueController.CreateOnCurrentThread();
        return _controller.DispatcherQueue;
    }
}
