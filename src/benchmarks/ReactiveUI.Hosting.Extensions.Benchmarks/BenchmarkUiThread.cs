// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Diagnostics;
using ReactiveUI.Hosting.Extensions.UiThread;

namespace ReactiveUI.Hosting.Extensions.Benchmarks;

/// <summary>A UI thread that does no UI work, so the benchmarks measure only the base class hand-off.</summary>
/// <param name="serviceProvider">The service provider that supplies the UI context.</param>
/// <param name="useDedicatedUiThread">Whether the callback runs on its own thread.</param>
[DebuggerDisplay("Start count = {StartCount}")]
public sealed class BenchmarkUiThread(IServiceProvider serviceProvider, bool useDedicatedUiThread) : BaseUiThread<BaseUiContext>(serviceProvider, useDedicatedUiThread)
{
    /// <summary>Gets the number of times the start-up callback ran.</summary>
    public int StartCount { get; private set; }

    /// <inheritdoc/>
    protected override void PreUiThreadStart()
    {
    }

    /// <inheritdoc/>
    protected override void UiThreadStart() => StartCount++;
}
