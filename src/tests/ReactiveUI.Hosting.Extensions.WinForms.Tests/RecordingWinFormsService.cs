// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using ReactiveUI.Hosting.Extensions.WinForms;

namespace ReactiveUI.Hosting.Extensions.WinForms.Tests;

/// <summary>Records whether initialization occurred on the Windows Forms UI thread.</summary>
[DebuggerDisplay("Initialization = {Initialized.Task.Status}")]
public sealed class RecordingWinFormsService : IWinFormsService
{
    /// <summary>Gets completion for the service initialization operation.</summary>
    public TaskCompletionSource Initialized { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <inheritdoc />
    public void Initialize() => _ = Initialized.TrySetResult();
}
