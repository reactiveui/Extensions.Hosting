// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace ReactiveUI.Hosting.Extensions.Tests;

/// <summary>The shapes a generated plugin type can take.</summary>
internal enum GeneratedPluginKind
{
    /// <summary>A public concrete class implementing the plugin interface.</summary>
    Concrete = 0,

    /// <summary>An internal concrete class implementing the plugin interface.</summary>
    InternalConcrete = 1,

    /// <summary>A public class that does not implement the plugin interface.</summary>
    NonPlugin = 2,

    /// <summary>A public abstract class implementing the plugin interface.</summary>
    Abstract = 3,

    /// <summary>A public interface extending the plugin interface.</summary>
    InterfaceDerived = 4,

    /// <summary>A public struct implementing the plugin interface.</summary>
    StructPlugin = 5,

    /// <summary>A public class implementing the plugin interface with no parameterless constructor.</summary>
    NoDefaultConstructor = 6,

    /// <summary>A public class that holds a public nested plugin class.</summary>
    NestedConcrete = 7,

    /// <summary>A public open generic class implementing the plugin interface.</summary>
    OpenGeneric = 8,
}
