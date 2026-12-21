// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Hosting;
using ReactiveUI.Hosting.Extensions.UiThread;

namespace ReactiveUI.Hosting.Extensions.HyperPresentation;

/// <summary>Holds the HyperPresentation window the host runs, and whether closing it stops the host.</summary>
public interface IHyperPresentationContext : IUiContext
{
    /// <summary>Gets the window while it runs, or <see langword="null"/> before it opens and after it closes.</summary>
    UiWindow? Window { get; }
}
