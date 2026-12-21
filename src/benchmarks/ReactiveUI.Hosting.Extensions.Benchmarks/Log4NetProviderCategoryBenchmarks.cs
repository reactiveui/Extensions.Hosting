// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Diagnostics;
using BenchmarkDotNet.Attributes;
using ReactiveUI.Hosting.Extensions.Logging;

namespace ReactiveUI.Hosting.Extensions.Benchmarks;

/// <summary>Measures creating a logger for categories the provider has not seen.</summary>
/// <remarks>Each measured call runs once, on category names built in the iteration setup, so every lookup is a miss.</remarks>
[MemoryDiagnoser]
[Config(typeof(SingleInvocationConfig))]
[DebuggerDisplay("Iteration = {_iteration}")]
public class Log4NetProviderCategoryBenchmarks : IDisposable
{
    /// <summary>The number of new categories created by one measured call.</summary>
    private const int CategoryCount = 1024;

    /// <summary>The log4net repository used by this benchmark.</summary>
    private const string RepositoryName = "ReactiveUI.Hosting.Extensions.Benchmarks.ProviderCategories";

    /// <summary>Category names that are built fresh before each iteration.</summary>
    private readonly string[] _categories = new string[CategoryCount];

    /// <summary>The number of iterations run so far, used to make category names unique.</summary>
    private int _iteration;

    /// <summary>The provider under test.</summary>
    private Log4NetProvider _provider = null!;

    /// <summary>Creates the provider.</summary>
    [GlobalSetup]
    public void Setup() =>
        _provider = new(new Log4NetProviderOptions { LoggerRepository = RepositoryName, ExternalConfigurationSetup = true });

    /// <summary>Releases the benchmark resources.</summary>
    [GlobalCleanup]
    public void Dispose()
    {
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }

    /// <summary>Builds category names that no earlier iteration has used.</summary>
    [IterationSetup]
    public void PrepareCategories()
    {
        _iteration++;
        for (var index = 0; index < _categories.Length; index++)
        {
            _categories[index] = $"Category.{_iteration}.{index}";
        }
    }

    /// <summary>Creates a logger for each of many new categories.</summary>
    /// <returns>The last logger created.</returns>
    [Benchmark(OperationsPerInvoke = CategoryCount)]
    public ILogger CreateNewCategories()
    {
        ILogger logger = null!;
        foreach (var category in _categories)
        {
            logger = _provider.CreateLogger(category);
        }

        return logger;
    }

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
