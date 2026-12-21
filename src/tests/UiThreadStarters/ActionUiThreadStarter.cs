// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using ReactiveUI.Hosting.Extensions.Shared;

namespace ReactiveUI.Hosting.Extensions.UiThreadStarters;

/// <summary>A UI thread starter that runs a test's callback instead of starting a real UI thread.</summary>
/// <param name="start">The callback to run when the thread is started.</param>
internal sealed class ActionUiThreadStarter(Action start) : IUiThreadStarter
{
    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Start() => start();
}
