// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Avalonia.Threading;
using ReactiveUI.Hosting.Extensions.Avalonia.Internals;

namespace ReactiveUI.Hosting.Extensions.Avalonia.Tests;

/// <summary>Tests the Avalonia hosting context.</summary>
public sealed partial class AvaloniaContextTests
{
    /// <summary>Verifies that the context hands out Avalonia's UI thread dispatcher.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Dispatcher_ReturnsUiThreadDispatcher() =>
        await Assert.That(new AvaloniaContext().Dispatcher).IsSameReferenceAs(Dispatcher.UIThread);
}
