// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using HyperPresentation.Controls.Hosting;
using HyperPresentation.Windowing.Windows;

namespace ReactiveUI.Hosting.Extensions.HyperPresentation.Internals;

/// <summary>How the host opens its HyperPresentation window.</summary>
/// <param name="OpenWindow">Opens the platform window and its screen reader bridge.</param>
/// <param name="WindowOptions">Gives how the window opens and looks.</param>
internal sealed record HyperPresentationWindowSetup(
    Func<IServiceProvider, AccessibleWindow> OpenWindow,
    Func<IServiceProvider, UiWindowOptions> WindowOptions);
