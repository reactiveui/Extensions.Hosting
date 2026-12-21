// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace ReactiveUI.Hosting.Extensions.Plugins.SourceGenerators.Helpers;

/// <summary>Why generated code cannot create a class marked with <c>RegisterPluginAttribute</c>.</summary>
internal enum PluginTypeViolation
{
    /// <summary>Generated code can create the class.</summary>
    None = 0,

    /// <summary>The class is abstract or static.</summary>
    Abstract = 1,

    /// <summary>The class, or a class it is nested in, is generic.</summary>
    Generic = 2,

    /// <summary>The class does not implement <c>IPlugin</c>.</summary>
    NotAPlugin = 3,

    /// <summary>The class, or a class it is nested in, is private, protected or file-local.</summary>
    NotAccessible = 4,

    /// <summary>The class has no public or internal parameterless constructor.</summary>
    NoParameterlessConstructor = 5,

    /// <summary>The class's <c>PluginOrderAttribute</c> value is not an int or an enum value that fits in an int.</summary>
    InvalidOrder = 6,
}
