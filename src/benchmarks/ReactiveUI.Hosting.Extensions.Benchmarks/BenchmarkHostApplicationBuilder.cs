// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.Metrics;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace ReactiveUI.Hosting.Extensions.Benchmarks;

/// <summary>A host application builder that supplies only what plugin registration uses, so the benchmarks do not pay for a full host.</summary>
/// <param name="environment">The hosting environment to report.</param>
[DebuggerDisplay("Services = {Services.Count}")]
public sealed class BenchmarkHostApplicationBuilder(IHostEnvironment environment) : IHostApplicationBuilder
{
    /// <inheritdoc/>
    public IDictionary<object, object> Properties { get; } = new Dictionary<object, object>();

    /// <inheritdoc/>
    public IConfigurationManager Configuration => throw new NotSupportedException();

    /// <inheritdoc/>
    public IHostEnvironment Environment { get; } = environment;

    /// <inheritdoc/>
    public ILoggingBuilder Logging => throw new NotSupportedException();

    /// <inheritdoc/>
    public IMetricsBuilder Metrics => throw new NotSupportedException();

    /// <inheritdoc/>
    public IServiceCollection Services { get; } = new ServiceCollection();

    /// <inheritdoc/>
    public void ConfigureContainer<TContainerBuilder>(
        IServiceProviderFactory<TContainerBuilder> factory,
        Action<TContainerBuilder>? configure = null)
        where TContainerBuilder : notnull =>
        throw new NotSupportedException();
}
