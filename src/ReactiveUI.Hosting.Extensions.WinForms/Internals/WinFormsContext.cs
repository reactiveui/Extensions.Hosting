// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Windows.Threading;
using ReactiveUI.Hosting.Extensions.UiThread;

namespace ReactiveUI.Hosting.Extensions.WinForms.Internals;

/// <summary>Provides a Windows Forms-specific UI context for managing application-wide settings and services.</summary>
/// <remarks>Use this class to configure and interact with Windows Forms application features, such as enabling
/// visual styles and accessing the UI dispatcher. This context is typically used to coordinate UI-related operations in
/// a Windows Forms environment.</remarks>
[DebuggerDisplay("Running = {IsRunning}, Visual styles = {EnableVisualStyles}")]
public class WinFormsContext : BaseUiContext, IWinFormsContext
{
    /// <inheritdoc />
    public bool EnableVisualStyles { get; set; } = true;

    /// <inheritdoc />
    public Dispatcher? Dispatcher { get; set; }
}
