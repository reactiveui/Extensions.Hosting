// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ReactiveUI.Hosting.Extensions.AppServices;
using ReactiveUI.Hosting.Extensions.AppServices.Internal;

namespace ReactiveUI.Hosting.Extensions.Tests;

/// <summary>Property tests for the mutex builder that backs <see cref="IMutexBuilder"/>.</summary>
public partial class MutexBuilderTests
{
    /// <summary>Verifies that a new builder starts with no id, a local mutex and no handler.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task NewBuilder_Always_HasDefaults() =>
        await Assert.That(static () => Gen.Const(static () => new MutexBuilder()).Sample(static builder =>
            builder.MutexId is null && !builder.IsGlobal && builder.WhenNotFirstInstance is null)).ThrowsNothing();

    /// <summary>Verifies that any sequence of writes leaves each member holding its last written value.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task Builder_AnyWrites_KeepLastWrittenValues() =>
        await Assert.That(static () => Gen.Select(Gen.String.Null().Array[1, 4], Gen.Bool.Array[1, 4], Gen.Bool).Sample(static input =>
        {
            MutexBuilder builder = new();
            Action<IHostEnvironment, ILogger> handler = static (_, _) => { };
            foreach (var id in input.Item1)
            {
                builder.MutexId = id;
            }

            foreach (var isGlobal in input.Item2)
            {
                builder.IsGlobal = isGlobal;
            }

            builder.WhenNotFirstInstance = input.Item3 ? handler : null;
            return builder.MutexId == input.Item1[^1]
                && builder.IsGlobal == input.Item2[^1]
                && ReferenceEquals(builder.WhenNotFirstInstance, input.Item3 ? handler : null);
        })).ThrowsNothing();
}
