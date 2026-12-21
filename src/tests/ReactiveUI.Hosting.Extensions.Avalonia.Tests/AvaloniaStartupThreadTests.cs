// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Threading;
using ReactiveUI.Hosting.Extensions.Avalonia.Internals;

namespace ReactiveUI.Hosting.Extensions.Avalonia.Tests;

/// <summary>Tests the thread rule that guards Avalonia desktop startup.</summary>
public sealed partial class AvaloniaStartupThreadTests
{
    /// <summary>Verifies that Windows needs an STA thread and other platforms accept any thread.</summary>
    /// <param name="isWindows">Whether the process runs on Windows.</param>
    /// <param name="apartmentState">The apartment state of the starting thread.</param>
    /// <param name="expected">Whether startup is allowed.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(true, ApartmentState.STA, true)]
    [Arguments(true, ApartmentState.MTA, false)]
    [Arguments(true, ApartmentState.Unknown, false)]
    [Arguments(false, ApartmentState.MTA, true)]
    [Arguments(false, ApartmentState.Unknown, true)]
    public async Task IsSupported_ReturnsWhetherTheThreadCanStartAvalonia(bool isWindows, ApartmentState apartmentState, bool expected) =>
        await Assert.That(AvaloniaStartupThread.IsSupported(isWindows, apartmentState)).IsEqualTo(expected);
}
