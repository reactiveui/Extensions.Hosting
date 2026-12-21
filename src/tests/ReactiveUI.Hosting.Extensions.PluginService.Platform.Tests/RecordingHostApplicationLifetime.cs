// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using System.Threading;
using Microsoft.Extensions.Hosting;

namespace ReactiveUI.Hosting.Extensions.PluginService.Platform.Tests;

/// <summary>An application lifetime whose stopping token is cancelled by <see cref="StopApplication"/> or <see cref="TriggerStopping"/>.</summary>
internal sealed class RecordingHostApplicationLifetime : IHostApplicationLifetime, IDisposable
{
    /// <summary>Source for the started token.</summary>
    private readonly CancellationTokenSource _started = new();

    /// <summary>Source for the stopping token.</summary>
    private readonly CancellationTokenSource _stopping = new();

    /// <summary>Source for the stopped token.</summary>
    private readonly CancellationTokenSource _stopped = new();

    /// <summary>Counts stop requests.</summary>
    private int _stopApplicationCalls;

    /// <inheritdoc/>
    public CancellationToken ApplicationStarted => _started.Token;

    /// <inheritdoc/>
    public CancellationToken ApplicationStopping => _stopping.Token;

    /// <inheritdoc/>
    public CancellationToken ApplicationStopped => _stopped.Token;

    /// <summary>Gets how many times <see cref="StopApplication"/> was called.</summary>
    public int StopApplicationCalls => Volatile.Read(ref _stopApplicationCalls);

    /// <inheritdoc/>
    public void StopApplication()
    {
        _ = Interlocked.Increment(ref _stopApplicationCalls);
        TriggerStopping();
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        _started.Dispose();
        _stopping.Dispose();
        _stopped.Dispose();
    }

    /// <summary>Cancels the stopping token.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void TriggerStopping() => _stopping.Cancel();
}
