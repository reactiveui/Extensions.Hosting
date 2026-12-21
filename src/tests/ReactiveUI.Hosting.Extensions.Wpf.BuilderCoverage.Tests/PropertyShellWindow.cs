// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows;

namespace ReactiveUI.Hosting.Extensions.Wpf.BuilderCoverage.Tests;

/// <summary>A window type that implements the shell interface; properties only inspect the type and never create it.</summary>
public sealed class PropertyShellWindow : Window, IWpfShell;
