// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

#if REACTIVE_SHIM
namespace ReactiveUI.Hosting.Extensions.GeneratedPlugins.Reactive.Fixture;
#else
namespace ReactiveUI.Hosting.Extensions.GeneratedPlugins.Fixture;
#endif

/// <summary>Records that a generated plug-in configured the host, in configuration order.</summary>
/// <param name="Name">The plug-in's class name.</param>
[DebuggerDisplay("{Name,nq}")]
public sealed record ConfiguredGeneratedPlugin(string Name);
