// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Threading;

namespace ReactiveUI.Hosting.Extensions.Avalonia.Internals;

/// <summary>Decides whether a thread can start the Avalonia desktop lifetime.</summary>
internal static class AvaloniaStartupThread
{
    /// <summary>Returns whether the calling thread can start Avalonia.</summary>
    /// <param name="isWindows">Whether the process runs on Windows.</param>
    /// <param name="apartmentState">The apartment state of the calling thread.</param>
    /// <returns><see langword="true"/> unless the process runs on Windows and the thread is not single-threaded apartment (STA).</returns>
    /// <remarks>Windows needs an STA thread for OLE drag and drop and the clipboard; other platforms have no apartments.</remarks>
    internal static bool IsSupported(bool isWindows, ApartmentState apartmentState) =>
        !isWindows || apartmentState == ApartmentState.STA;
}
