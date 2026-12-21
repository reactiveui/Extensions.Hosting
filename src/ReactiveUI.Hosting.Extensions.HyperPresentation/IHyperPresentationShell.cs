// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;

namespace ReactiveUI.Hosting.Extensions.HyperPresentation;

/// <summary>Supplies the element tree the host shows in its HyperPresentation window. Register one in the service collection.</summary>
public interface IHyperPresentationShell
{
    /// <summary>Gets the root element of the window, such as the <c>Content</c> of a view generated from a <c>*.ui.json</c> layout.</summary>
    IElement Content { get; }
}
