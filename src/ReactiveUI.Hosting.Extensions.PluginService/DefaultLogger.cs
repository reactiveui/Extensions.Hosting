// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using Microsoft.Extensions.Logging;

#if REACTIVE_SHIM
namespace ReactiveUI.Hosting.Extensions.Reactive.PluginService;
#else
namespace ReactiveUI.Hosting.Extensions.PluginService;
#endif

/// <summary>Provides a default implementation of a logger that wraps an existing <see cref="ILogger"/> instance.</summary>
/// <param name="logger">The underlying <see cref="ILogger{DefaultLogger}"/> instance to use for logging operations. Cannot be null.</param>
[DebuggerDisplay("Logger = {Logger}")]
public class DefaultLogger(ILogger<DefaultLogger> logger)
{
    /// <summary>Gets the logger instance used for recording diagnostic and operational messages.</summary>
    public ILogger Logger { get; } = logger;
}
