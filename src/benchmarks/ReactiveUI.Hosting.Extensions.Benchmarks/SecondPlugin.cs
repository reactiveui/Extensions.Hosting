// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Microsoft.Extensions.DependencyInjection;

namespace ReactiveUI.Hosting.Extensions.Benchmarks;

/// <summary>A second exported plugin, so type scanning finds more than one instance.</summary>
public sealed class SecondPlugin : IPlugin
{
    /// <inheritdoc/>
    public void ConfigureHost(object hostBuilderContext, IServiceCollection serviceCollection)
    {
    }
}
