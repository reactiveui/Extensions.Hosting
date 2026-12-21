// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using BenchmarkDotNet.Attributes;
using ReactiveUI.Hosting.Extensions.Logging;

namespace ReactiveUI.Hosting.Extensions.Benchmarks;

/// <summary>Measures getting a logger that the provider already holds.</summary>
[MemoryDiagnoser]
[DebuggerDisplay("Cached category = {CachedCategory,nq}")]
public class Log4NetProviderBenchmarks : IDisposable
{
    /// <summary>The category that is created once and then found in the cache.</summary>
    private const string CachedCategory = "Cached";

    /// <summary>The log4net repository used by this benchmark.</summary>
    private const string RepositoryName = "ReactiveUI.Hosting.Extensions.Benchmarks.Provider";

    /// <summary>The provider under test.</summary>
    private Log4NetProvider _provider = null!;

    /// <summary>Creates the provider and caches one logger.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _provider = new(new Log4NetProviderOptions { LoggerRepository = RepositoryName, ExternalConfigurationSetup = true });
        _ = _provider.CreateLogger(CachedCategory);
    }

    /// <summary>Releases the benchmark resources.</summary>
    [GlobalCleanup]
    public void Dispose()
    {
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }

    /// <summary>Gets a logger that the provider already holds.</summary>
    /// <returns>The logger.</returns>
    [Benchmark]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ILogger CreateCachedLogger() => _provider.CreateLogger(CachedCategory);

    /// <summary>Releases the benchmark resources.</summary>
    /// <param name="disposing">Whether managed resources are released.</param>
    protected virtual void Dispose(bool disposing)
    {
        if (!disposing)
        {
            return;
        }

        _provider.Dispose();
    }
}
