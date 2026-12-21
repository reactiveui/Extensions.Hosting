// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using ReactiveUI.Hosting.Extensions.PluginService;

namespace ReactiveUI.Hosting.Extensions.Console.Example;

/// <summary>Provides the console example entry point.</summary>
internal static class Program
{
    /// <summary>Runs the plugin service host.</summary>
    /// <param name="args">The command-line arguments.</param>
    /// <returns>A task representing the host lifetime.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static Task Main(string[] args) =>
        ServiceHost.Create(typeof(Program), args);
}
