// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Microsoft.Extensions.DependencyInjection;

namespace ReactiveUI.Hosting.Extensions.Tests;

/// <summary>A concrete plugin derived from an abstract plugin.</summary>
public class ConcreteTestPlugin : AbstractTestPlugin
{
    /// <inheritdoc />
    protected override void ConfigureHostCore(object hostBuilderContext, IServiceCollection serviceCollection)
    {
    }
}
