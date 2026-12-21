// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Threading;
using System.Threading.Tasks;

namespace ReactiveUI.Hosting.Extensions.Shared;

/// <summary>Asks a UI dispatcher to shut its application down, and reports when that has run.</summary>
/// <typeparam name="TContext">The type of the UI context.</typeparam>
/// <param name="Context">The UI context the shutdown callback reads.</param>
/// <param name="Shutdown">Shuts the application down; it runs on the UI thread.</param>
/// <param name="Completion">Completes once the shutdown callback has run.</param>
internal sealed record UiShutdownRequest<TContext>(TContext Context, Action<TContext> Shutdown, TaskCompletionSource Completion)
{
    /// <summary>Queues the shutdown callback on the UI dispatcher and waits for it to run.</summary>
    /// <param name="tryQueue">Queues a callback on the UI dispatcher; returns <see langword="false"/> when the dispatcher rejects it.</param>
    /// <param name="context">The UI context passed to <paramref name="shutdown"/>.</param>
    /// <param name="shutdown">Shuts the application down.</param>
    /// <param name="rejectedMessage">The error message when the dispatcher rejects the callback.</param>
    /// <param name="cancellationToken">Stops waiting for the callback to run.</param>
    /// <returns>A task that completes when the callback has run, or faults with the callback's error.</returns>
    internal static Task QueueAsync(
        Func<Action, bool> tryQueue,
        TContext context,
        Action<TContext> shutdown,
        string rejectedMessage,
        CancellationToken cancellationToken)
    {
        // A UI dispatcher that rejects the callback never runs it, so its completion would never come and shutdown would hang.
        var request = new UiShutdownRequest<TContext>(context, shutdown, new(TaskCreationOptions.RunContinuationsAsynchronously));
        return tryQueue(request.Run)
            ? request.Completion.Task.WaitAsync(cancellationToken)
            : Task.FromException(new InvalidOperationException(rejectedMessage));
    }

    /// <summary>Runs the shutdown callback on the UI thread and hands its outcome back to the waiting caller.</summary>
    private void Run()
    {
        try
        {
            Shutdown(Context);
            _ = Completion.TrySetResult();
        }
        catch (Exception exception)
        {
            // The dispatcher runs this on the UI thread, so the error is handed back to the caller instead of escaping there.
            _ = Completion.TrySetException(exception);
        }
    }
}
