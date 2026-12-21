// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace ReactiveUI.Hosting.Extensions.UiThread;

/// <inheritdoc />
[DebuggerDisplay("Running = {IsRunning}, Lifetime linked = {IsLifetimeLinked}")]
public class BaseUiContext : IUiContext
{
    /// <inheritdoc />
    public bool IsLifetimeLinked { get; set; }

    /// <inheritdoc />
    public bool IsRunning { get; set; }
}
