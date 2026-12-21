// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Hosting;

namespace ReactiveUI.Hosting.Extensions.HyperPresentation;

/// <summary>Runs set-up work once the HyperPresentation window is open. Register any number in the service collection.</summary>
public interface IHyperPresentationService
{
    /// <summary>Sets up the service for the open window. Called on the window's thread before it starts reading events.</summary>
    /// <param name="window">The open window.</param>
    void Initialize(UiWindow window);
}
