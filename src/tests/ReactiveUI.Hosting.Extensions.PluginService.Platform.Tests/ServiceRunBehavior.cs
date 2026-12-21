// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace ReactiveUI.Hosting.Extensions.PluginService.Platform.Tests;

/// <summary>What a recorded service run does when the service host starts it.</summary>
internal enum ServiceRunBehavior
{
    /// <summary>The run blocks until it is released.</summary>
    Block = 0,

    /// <summary>The run returns at once.</summary>
    ReturnImmediately = 1,

    /// <summary>The run throws the configured exception.</summary>
    Throw = 2,
}
