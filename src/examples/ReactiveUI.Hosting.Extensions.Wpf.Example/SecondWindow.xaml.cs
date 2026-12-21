// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace ReactiveUI.Hosting.Extensions.Wpf.Example;

/// <summary>Interaction logic for SecondWindow.xaml.</summary>
[DebuggerDisplay("Title = {Title,nq}")]
public partial class SecondWindow
{
    /// <summary>Initializes a new instance of the <see cref="SecondWindow"/> class.</summary>
    public SecondWindow() => InitializeComponent();
}
