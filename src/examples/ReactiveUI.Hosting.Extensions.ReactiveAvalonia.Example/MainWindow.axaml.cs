// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using ReactiveUI.Avalonia;
using ReactiveUI.Hosting.Extensions.Avalonia;

namespace ReactiveUI.Hosting.Extensions.ReactiveAvalonia.Example;

/// <summary>Represents the main application window for the reactive NuGet browser sample.</summary>
[DebuggerDisplay("Title = {Title,nq}")]
public partial class MainWindow : ReactiveWindow<AppViewModel>, IAvaloniaShell
{
    /// <summary>Initializes a new instance of the <see cref="MainWindow"/> class.</summary>
    public MainWindow()
    {
        InitializeComponent();
        ViewModel = new();
        DataContext = ViewModel;
    }
}
