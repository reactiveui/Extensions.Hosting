// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM
using ReactiveUI.Hosting.Extensions.Reactive.PluginService;
#else
using ReactiveUI.Hosting.Extensions.PluginService;
#endif

namespace ReactiveUI.Hosting.Extensions.PluginService.Platform.Tests;

/// <summary>Records <see cref="ServiceHost"/> static state before any test creates a service host.</summary>
public static class ServiceHostStartupState
{
    /// <summary>Gets a value indicating whether <see cref="ServiceHost.Logger"/> was null when the test assembly started.</summary>
    public static bool LoggerWasNull { get; private set; }

    /// <summary>Captures the logger default before test ordering can assign a logger.</summary>
    [Before(HookType.Assembly)]
    public static void CaptureInitialServiceHostLogger() => LoggerWasNull = ServiceHost.Logger is null;
}
