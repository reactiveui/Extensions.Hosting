// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using BenchmarkDotNet.Attributes;
using Microsoft.Extensions.DependencyInjection;
using ReactiveUI.Hosting.Extensions.UiThread;

namespace ReactiveUI.Hosting.Extensions.Benchmarks;

/// <summary>Measures creating and starting the UI thread hand-off, with and without a dedicated thread.</summary>
[MemoryDiagnoser]
[DebuggerDisplay("Started thread callbacks = {_startedThread.StartCount}")]
public class BaseUiThreadBenchmarks : IDisposable
{
    /// <summary>The service provider that supplies the UI context.</summary>
    private ServiceProvider _serviceProvider = null!;

    /// <summary>A thread that has already been started, used to measure the repeat call.</summary>
    private BenchmarkUiThread _startedThread = null!;

    /// <summary>Builds the service provider and one started thread.</summary>
    [GlobalSetup]
    public void Setup()
    {
        var services = new ServiceCollection();
        _ = services.AddSingleton<BaseUiContext>();
        _serviceProvider = services.BuildServiceProvider();
        _startedThread = new(_serviceProvider, useDedicatedUiThread: false);
        _startedThread.Start();
    }

    /// <summary>Releases the benchmark resources.</summary>
    [GlobalCleanup]
    public void Dispose()
    {
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }

    /// <summary>Creates, starts and disposes a thread that runs its callback on the caller.</summary>
    /// <returns>The number of callbacks that ran.</returns>
    [Benchmark]
    public int StartOnCaller()
    {
        using var thread = new BenchmarkUiThread(_serviceProvider, useDedicatedUiThread: false);
        thread.Start();
        return thread.StartCount;
    }

    /// <summary>Creates and disposes a thread that would run its callback on a dedicated thread, without starting it.</summary>
    /// <returns>The number of callbacks that ran.</returns>
    [Benchmark]
    public int CreateDedicated()
    {
        using var thread = new BenchmarkUiThread(_serviceProvider, useDedicatedUiThread: true);
        return thread.StartCount;
    }

    /// <summary>Starts a thread that has already started.</summary>
    /// <returns>The number of callbacks that ran.</returns>
    [Benchmark]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int StartAgain()
    {
        _startedThread.Start();
        return _startedThread.StartCount;
    }

    /// <summary>Releases the benchmark resources.</summary>
    /// <param name="disposing">Whether managed resources are released.</param>
    protected virtual void Dispose(bool disposing)
    {
        if (!disposing)
        {
            return;
        }

        _startedThread.Dispose();
        _serviceProvider.Dispose();
    }
}
