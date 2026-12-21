// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace ReactiveUI.Hosting.Extensions.Plugins.SourceGenerators.Tests;

/// <summary>A marked class that generated code cannot create.</summary>
/// <param name="Name">The class name RXHP001 names.</param>
/// <param name="Declarations">The declarations, the class and anything it needs.</param>
/// <param name="Reason">The reason RXHP001 gives.</param>
internal sealed record UncreatablePlugin(string Name, string Declarations, string Reason);
