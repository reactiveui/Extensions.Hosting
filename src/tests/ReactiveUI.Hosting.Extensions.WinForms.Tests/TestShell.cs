// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Forms;
using ReactiveUI.Hosting.Extensions.WinForms;

namespace ReactiveUI.Hosting.Extensions.WinForms.Tests;

/// <summary>Provides a shell form for Windows Forms host integration tests.</summary>
public sealed class TestShell : Form, IWinFormsShell;
