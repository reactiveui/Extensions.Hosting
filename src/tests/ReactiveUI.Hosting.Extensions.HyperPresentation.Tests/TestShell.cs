// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Controls.Elements;

namespace ReactiveUI.Hosting.Extensions.HyperPresentation.Tests;

/// <summary>A shell whose window shows one empty element. The host's services dispose it with the host.</summary>
[DebuggerDisplay("TestShell")]
public sealed class TestShell : IHyperPresentationShell, IDisposable
{
    /// <inheritdoc />
    public IElement Content { get; } = new Spacer();

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Dispose() => Content.Dispose();
}
