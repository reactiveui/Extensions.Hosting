// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace ReactiveUI.Hosting.Extensions.Plugins.SourceGenerators.Helpers;

/// <summary>The names of the generator's pipeline steps, which tests read to prove the steps are cached between edits.</summary>
internal static class TrackingNames
{
    /// <summary>The sorted plug-ins marked with ReactiveUI.Hosting.Extensions.Plugins' <c>RegisterPluginAttribute</c>.</summary>
    internal const string CorePlugins = nameof(CorePlugins);

    /// <summary>The sorted plug-ins marked with ReactiveUI.Hosting.Extensions.Plugins.Reactive's <c>RegisterPluginAttribute</c>.</summary>
    internal const string ReactivePlugins = nameof(ReactivePlugins);

    /// <summary>The compilation's plug-in packages, assembly name and referenced providers.</summary>
    internal const string PluginTargets = nameof(PluginTargets);
}
