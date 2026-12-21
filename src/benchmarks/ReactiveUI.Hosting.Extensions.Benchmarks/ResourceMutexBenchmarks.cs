// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using BenchmarkDotNet.Attributes;
using ReactiveUI.Hosting.Extensions.AppServices;

namespace ReactiveUI.Hosting.Extensions.Benchmarks;

/// <summary>Measures taking and releasing the single-instance mutex, which starts and joins one owner thread.</summary>
[MemoryDiagnoser]
public class ResourceMutexBenchmarks
{
    /// <summary>A mutex identifier that no other process uses.</summary>
    private const string MutexId = "ReactiveUI.Hosting.Extensions.Benchmarks.ResourceMutex";

    /// <summary>Takes the mutex, then releases it.</summary>
    /// <returns>Whether the mutex was taken.</returns>
    [Benchmark]
    public bool CreateAndDispose()
    {
        using var mutex = ResourceMutex.Create(logger: null, MutexId);
        return mutex.IsLocked;
    }

    /// <summary>Fails fast on a blank identifier.</summary>
    /// <returns>Whether an argument exception was thrown.</returns>
    [Benchmark]
    public bool RejectBlankIdentifier()
    {
        try
        {
            using var mutex = ResourceMutex.Create(logger: null, mutexId: " ");
            return false;
        }
        catch (ArgumentException)
        {
            return true;
        }
    }
}
