// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Controls.Hosting;

namespace ReactiveUI.Hosting.Extensions.HyperPresentation.Tests;

/// <summary>Records the window it is given, then runs a test's action so the window run can end.</summary>
/// <param name="whenOpened">What to do with the open window, such as close it or stop the host.</param>
[DebuggerDisplay("Thread = {ThreadId}")]
public sealed class RecordingWindowService(Action<UiWindow> whenOpened) : IHyperPresentationService
{
    /// <summary>Gets the window the host opened.</summary>
    public UiWindow? Window { get; private set; }

    /// <summary>Gets the managed id of the thread the window was set up on.</summary>
    public int ThreadId { get; private set; }

    /// <inheritdoc />
    public void Initialize(UiWindow window)
    {
        Window = window;
        ThreadId = Environment.CurrentManagedThreadId;
        whenOpened(window);
    }
}
