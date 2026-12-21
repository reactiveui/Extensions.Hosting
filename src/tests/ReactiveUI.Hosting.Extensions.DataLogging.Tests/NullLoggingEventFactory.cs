// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using log4net.Core;

namespace ReactiveUI.Hosting.Extensions.DataLogging.Tests;

/// <summary>Provides a logging event factory that counts its calls and never creates an event.</summary>
internal sealed class NullLoggingEventFactory : ILog4NetLoggingEventFactory
{
    /// <summary>The number of calls made so far.</summary>
    private int _calls;

    /// <summary>Gets the number of times <see cref="CreateLoggingEvent{TState}"/> was called.</summary>
    internal int Calls => Volatile.Read(ref _calls);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LoggingEvent? CreateLoggingEvent<TState>(
        in MessageCandidate<TState> messageCandidate,
        log4net.Core.ILogger logger,
        Log4NetProviderOptions options,
        IExternalScopeProvider scopeProvider)
    {
        _ = Interlocked.Increment(ref _calls);
        return null;
    }
}
