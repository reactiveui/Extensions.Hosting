// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Diagnosers;

namespace ReactiveUI.Hosting.Extensions.Benchmarks;

/// <summary>Collects EventPipe allocation stacks for creating Log4Net loggers for new categories. Run it apart from the timing benchmarks, because tracing changes timings.</summary>
[EventPipeProfiler(EventPipeProfile.GcVerbose)]
[DebuggerDisplay("Profiled allocation run")]
public class Log4NetProviderCategoryProfiledAllocationBenchmarks : Log4NetProviderCategoryBenchmarks
{
}
