// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using Microsoft.Extensions.DependencyInjection;

#if REACTIVE_SHIM
using ReactiveUI.Hosting.Extensions.Reactive.Plugins;

namespace ReactiveUI.Hosting.Extensions.GeneratedPlugins.Reactive.Fixture;
#else
using ReactiveUI.Hosting.Extensions.Plugins;

namespace ReactiveUI.Hosting.Extensions.GeneratedPlugins.Fixture;
#endif

/// <summary>An internal plug-in the generated provider creates first, which reflection scanning could never find.</summary>
[RegisterPlugin]
[PluginOrder(1)]
internal sealed class EarlyGeneratedPlugin : IPlugin
{
    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void ConfigureHost(object hostBuilderContext, IServiceCollection serviceCollection) =>
        serviceCollection.AddSingleton(new ConfiguredGeneratedPlugin(nameof(EarlyGeneratedPlugin)));
}
