// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using ReactiveUI.Hosting.Extensions.HyperPresentation.Internals;
using ReactiveUI.Hosting.Extensions.PropertyChecks;

namespace ReactiveUI.Hosting.Extensions.HyperPresentation.Tests;

/// <summary>Property checks for <see cref="HyperPresentationContext"/>.</summary>
public sealed class HyperPresentationContextTests
{
    /// <summary>Verifies a new context has no window and is neither running nor linked, and keeps each flag set on it independently.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Flags_AnyAssignments_StartFalseAndRoundTrip()
    {
        var samples = await PropertyRun.HoldsAsync(Gen.Select(Gen.Bool, Gen.Bool), static values => FlagsRoundTrip(values.Item1, values.Item2));

        await Assert.That(samples).IsGreaterThan(0);
    }

    /// <summary>Checks the context's defaults and that its flags read back what was written.</summary>
    /// <param name="linked">The lifetime-linked value to assign.</param>
    /// <param name="running">The running value to assign.</param>
    /// <returns><see langword="true"/> when everything reads back.</returns>
    private static bool FlagsRoundTrip(bool linked, bool running)
    {
        var context = new HyperPresentationContext();
        var defaults = context.Window is null && !context.IsLifetimeLinked && !context.IsRunning;
        context.IsLifetimeLinked = linked;
        context.IsRunning = running;
        return defaults && context.IsLifetimeLinked == linked && context.IsRunning == running && context.Window is null;
    }
}
