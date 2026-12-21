// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using ReactiveUI.Hosting.Extensions.UiThread;

namespace ReactiveUI.Hosting.Extensions.Tests;

/// <summary>Property tests for <see cref="BaseUiContext"/> and the <see cref="IUiContext"/> contract it implements.</summary>
public class BaseUiContextTests
{
    /// <summary>The largest number of writes to one flag.</summary>
    private const int MaxWrites = 5;

    /// <summary>Verifies that a new context is idle and unlinked.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task NewContext_Always_IsIdleAndUnlinked() =>
        await Assert.That(static () => Gen.Const(static () => new BaseUiContext()).Sample(static context =>
            !context.IsRunning && !context.IsLifetimeLinked)).ThrowsNothing();

    /// <summary>Verifies that each flag keeps its last written value, independently of the other, through the interface too.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task Flags_AnyWrites_KeepLastWrittenValuesIndependently() =>
        await Assert.That(static () => Gen.Select(Gen.Bool.Array[1, MaxWrites], Gen.Bool.Array[1, MaxWrites]).Sample(static input =>
        {
            BaseUiContext context = new();
            var contract = context;
            foreach (var running in input.Item1)
            {
                context.IsRunning = running;
            }

            foreach (var linked in input.Item2)
            {
                contract.IsLifetimeLinked = linked;
            }

            return contract.IsRunning == input.Item1[^1]
                && context.IsLifetimeLinked == input.Item2[^1]
                && context.IsRunning == input.Item1[^1]
                && contract.IsLifetimeLinked == input.Item2[^1];
        })).ThrowsNothing();
}
