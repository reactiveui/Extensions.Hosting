// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;

#if REACTIVE_SHIM
namespace ReactiveUI.Hosting.Extensions.Reactive.Plugins;
#else
namespace ReactiveUI.Hosting.Extensions.Plugins;
#endif

/// <summary>Creates the plug-ins of one assembly without reflection.</summary>
/// <remarks>The plug-in source generator writes one public <c>GeneratedPluginProvider</c> class per assembly that marks plug-ins
/// with <see cref="RegisterPluginAttribute"/>. Plug-in scanning finds it among the assembly's exported types and creates the
/// plug-ins through it, instead of creating every exported plug-in type by reflection.</remarks>
public interface IPluginProvider
{
    /// <summary>Gets the number of plug-ins the provider creates.</summary>
    int Count { get; }

    /// <summary>Creates a new instance of a plug-in.</summary>
    /// <param name="index">The plug-in's position, from 0 to one less than <see cref="Count"/>.</param>
    /// <returns>A new plug-in instance.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="index"/> is outside the provider's plug-ins.</exception>
    IPlugin CreatePlugin(int index);

    /// <summary>Gets a plug-in's <see cref="PluginOrderAttribute.Order"/>, read when the provider was generated.</summary>
    /// <param name="index">The plug-in's position, from 0 to one less than <see cref="Count"/>.</param>
    /// <returns>The plug-in's order, or 0 when it has no <see cref="PluginOrderAttribute"/>.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="index"/> is outside the provider's plug-ins.</exception>
    int GetOrder(int index);
}
