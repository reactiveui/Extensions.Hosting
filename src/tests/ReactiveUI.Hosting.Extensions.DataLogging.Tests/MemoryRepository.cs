// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using log4net;
using log4net.Appender;
using log4net.Core;
using log4net.Repository.Hierarchy;

namespace ReactiveUI.Hosting.Extensions.DataLogging.Tests;

/// <summary>Provides a uniquely named log4net repository that collects every event in memory.</summary>
internal sealed class MemoryRepository
{
    /// <summary>The appender that stores the events.</summary>
    private readonly MemoryAppender _appender = new();

    /// <summary>Initializes a new instance of the <see cref="MemoryRepository"/> class.</summary>
    /// <param name="rootLevel">The level of the root logger.</param>
    /// <param name="threshold">The repository threshold.</param>
    internal MemoryRepository(Level rootLevel, Level threshold)
    {
        Name = $"memory-{Guid.NewGuid():N}";
        Hierarchy = (Hierarchy)LogManager.CreateRepository(Name, typeof(Hierarchy));
        Hierarchy.Root.AddAppender(_appender);
        Hierarchy.Root.Level = rootLevel;
        Hierarchy.Threshold = threshold;
        Hierarchy.Configured = true;
    }

    /// <summary>Gets the unique repository name.</summary>
    internal string Name { get; }

    /// <summary>Gets the repository hierarchy.</summary>
    internal Hierarchy Hierarchy { get; }

    /// <summary>Gets the events stored so far.</summary>
    internal LoggingEvent[] Events => _appender.GetEvents();

    /// <summary>Sets the level of a named logger.</summary>
    /// <param name="loggerName">The logger name.</param>
    /// <param name="level">The level to set, or null to inherit.</param>
    internal void SetLoggerLevel(string loggerName, Level? level) =>
        ((Logger)Hierarchy.GetLogger(loggerName)).Level = level;
}
