// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Controls.Hosting;
using ReactiveUI.Hosting.Extensions.UiThread;

namespace ReactiveUI.Hosting.Extensions.HyperPresentation.Internals;

/// <inheritdoc cref="IHyperPresentationContext" />
[DebuggerDisplay("Running = {IsRunning}, Lifetime linked = {IsLifetimeLinked}")]
internal sealed class HyperPresentationContext : BaseUiContext, IHyperPresentationContext
{
    /// <inheritdoc />
    public UiWindow? Window { get; set; }
}
