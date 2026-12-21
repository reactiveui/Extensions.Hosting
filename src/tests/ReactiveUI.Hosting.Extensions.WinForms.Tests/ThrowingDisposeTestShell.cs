// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Windows.Forms;
using ReactiveUI.Hosting.Extensions.WinForms;

namespace ReactiveUI.Hosting.Extensions.WinForms.Tests;

/// <summary>Provides a shell that fails once during hosted-service cleanup.</summary>
[DebuggerDisplay("Name = {Name,nq}, Disposed = {IsDisposed}")]
public sealed class ThrowingDisposeTestShell : Form, IWinFormsShell
{
    /// <summary>Indicates whether the next disposal attempt should fail.</summary>
    private bool _throwOnDispose = true;

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing && IsDisposed && _throwOnDispose)
        {
            _throwOnDispose = false;
            throw new InvalidOperationException("The test shell cleanup failed.");
        }

        base.Dispose(disposing);
    }
}
