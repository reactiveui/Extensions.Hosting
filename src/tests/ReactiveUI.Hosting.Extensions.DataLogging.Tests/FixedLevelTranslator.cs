// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using log4net.Core;

namespace ReactiveUI.Hosting.Extensions.DataLogging.Tests;

/// <summary>Provides a translator that gives the same log4net level, or none, for every input.</summary>
/// <param name="level">The level to give, or null for none.</param>
internal sealed class FixedLevelTranslator(Level? level) : ILog4NetLogLevelTranslator
{
    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Level? TranslateLogLevel(LogLevel logLevel, Log4NetProviderOptions options) => level;
}
