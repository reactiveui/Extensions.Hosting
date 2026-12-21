// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Threading;
using CsCheck;
using ReactiveUI.Hosting.Extensions.Avalonia.Internals;
using ReactiveUI.Hosting.Extensions.PropertyChecks;

namespace ReactiveUI.Hosting.Extensions.Avalonia.Tests;

/// <summary>Property checks for <see cref="AvaloniaStartupThread"/>.</summary>
public sealed partial class AvaloniaStartupThreadTests
{
    /// <summary>Verifies any platform and apartment state is supported exactly when the platform is not Windows or the thread is STA.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task IsSupported_AnyPlatformAndApartment_RequiresStaOnlyOnWindows()
    {
        var samples = await PropertyRun.HoldsAsync(
            Gen.Select(Gen.Bool, Gen.Enum<ApartmentState>()),
            static values => AvaloniaStartupThread.IsSupported(values.Item1, values.Item2) == (!values.Item1 || values.Item2 == ApartmentState.STA));

        await Assert.That(samples).IsGreaterThan(0);
    }
}
