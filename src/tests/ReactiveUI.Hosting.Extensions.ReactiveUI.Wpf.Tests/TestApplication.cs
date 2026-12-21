// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows;
using System.Windows.Threading;

namespace ReactiveUI.Hosting.Extensions.Wpf.Bridge.Tests;

/// <summary>Signals when the hosted WPF application has entered its startup lifecycle.</summary>
public sealed class TestApplication : Application
{
    /// <summary>Gets the dispatcher reported by the hosted application at startup.</summary>
    public static TaskCompletionSource<Dispatcher> Started { get; } =
        new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <inheritdoc />
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        _ = Started.TrySetResult(Dispatcher);
    }
}
