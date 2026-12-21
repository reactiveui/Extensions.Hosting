// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Avalonia.Controls;
using Avalonia.Threading;
using CsCheck;
using ReactiveUI.Hosting.Extensions.Avalonia.Internals;
using ReactiveUI.Hosting.Extensions.PropertyChecks;

namespace ReactiveUI.Hosting.Extensions.Avalonia.Tests;

/// <summary>Property checks for <see cref="AvaloniaContext"/>.</summary>
public sealed partial class AvaloniaContextTests
{
    /// <summary>Verifies the context starts with its defaults and keeps every value assigned to it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Properties_AnyAssignments_StartDefaultAndRoundTrip()
    {
        var samples = await PropertyRun.HoldsAsync(
            Gen.Select(Gen.Enum<ShutdownMode>(), Gen.Bool, Gen.Bool, Gen.Bool),
            static values => ContextRoundTrips(values.Item1, values.Item2, values.Item3, values.Item4),
            threads: 1);

        await Assert.That(samples).IsGreaterThan(0);
    }

    /// <summary>Checks a new context holds the documented defaults.</summary>
    /// <param name="context">The context to inspect.</param>
    /// <returns><see langword="true"/> when every property has its default.</returns>
    private static bool HasDefaults(AvaloniaContext context) =>
        context.ShutdownMode == ShutdownMode.OnLastWindowClose
        && !context.IsLifetimeLinked
        && !context.IsRunning
        && context.AvaloniaApplication is null
        && context.ApplicationLifetime is null;

    /// <summary>Checks the defaults and that each property keeps what it is given.</summary>
    /// <param name="mode">The shutdown mode to assign.</param>
    /// <param name="linked">The lifetime-linked value to assign.</param>
    /// <param name="running">The running value to assign.</param>
    /// <param name="withApplication">Whether to assign an application.</param>
    /// <returns><see langword="true"/> when every property reads back correctly.</returns>
    private static bool ContextRoundTrips(ShutdownMode mode, bool linked, bool running, bool withApplication)
    {
        var context = new AvaloniaContext();
        var defaults = HasDefaults(context);

        var application = withApplication ? new TestApplication() : null;
        context.ShutdownMode = mode;
        context.IsLifetimeLinked = linked;
        context.IsRunning = running;
        context.AvaloniaApplication = application;
        return defaults
            && context.ShutdownMode == mode
            && context.IsLifetimeLinked == linked
            && context.IsRunning == running
            && ReferenceEquals(context.AvaloniaApplication, application)
            && ReferenceEquals(context.Dispatcher, Dispatcher.UIThread);
    }
}
