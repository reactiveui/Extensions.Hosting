// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Windows;
using ReactiveUI.Hosting.Extensions.Wpf;

namespace ReactiveUI.Hosting.Extensions.Wpf.SingleShellCoverage.Tests;

/// <summary>Provides the registered WPF shell window for the lifecycle test.</summary>
public sealed class SingleShellWindow : Window, IWpfShell
{
    /// <summary>Gets the registered shell window type.</summary>
    public static Type RegistrationType => typeof(SingleShellWindow);
}
