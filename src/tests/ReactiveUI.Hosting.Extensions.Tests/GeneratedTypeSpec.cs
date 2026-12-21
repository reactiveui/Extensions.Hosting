// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace ReactiveUI.Hosting.Extensions.Tests;

/// <summary>Describes one generated type.</summary>
/// <param name="FullName">The namespace-qualified type name.</param>
/// <param name="Kind">The shape of the type.</param>
internal readonly record struct GeneratedTypeSpec(string FullName, GeneratedPluginKind Kind);
