// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Avalonia.Controls;
using ReactiveUI.Hosting.Extensions.Avalonia;

namespace ReactiveUI.Hosting.Extensions.Avalonia.Tests;

/// <summary>A shell window used to verify shell registration.</summary>
public sealed class TestShellWindow : Window, IAvaloniaShell;
