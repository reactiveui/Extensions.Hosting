// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using BenchmarkDotNet.Configs;
using BenchmarkDotNet.Jobs;

namespace ReactiveUI.Hosting.Extensions.Benchmarks;

/// <summary>Runs each iteration as exactly one invocation, so iteration setup runs before every measured call.</summary>
public sealed class SingleInvocationConfig : ManualConfig
{
    /// <summary>Initializes a new instance of the <see cref="SingleInvocationConfig"/> class.</summary>
    public SingleInvocationConfig() =>
        AddJob(Job.Default.WithInvocationCount(1).WithUnrollFactor(1));
}
