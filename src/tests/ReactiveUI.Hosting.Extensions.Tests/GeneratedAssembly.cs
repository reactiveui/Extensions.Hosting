// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Reflection;

namespace ReactiveUI.Hosting.Extensions.Tests;

/// <summary>An assembly stand-in that reports generated types the way a loaded assembly would.</summary>
/// <remarks>Dynamic assemblies cannot list their exported types, so the scanners are pointed at this wrapper instead.</remarks>
internal sealed class GeneratedAssembly : Assembly
{
    /// <summary>Stores the assembly simple name.</summary>
    private readonly string _name;

    /// <summary>Stores every created type, nested types included, in definition order.</summary>
    private readonly Type[] _types;

    /// <summary>Initializes a new instance of the <see cref="GeneratedAssembly"/> class.</summary>
    /// <param name="name">The assembly simple name.</param>
    /// <param name="types">Every created type, nested types included, in definition order.</param>
    internal GeneratedAssembly(string name, Type[] types)
    {
        _name = name;
        _types = types;
    }

    /// <inheritdoc />
    public override IEnumerable<Type> ExportedTypes
    {
        get
        {
            List<Type> exported = new();
            foreach (var type in _types)
            {
                if (type.IsVisible)
                {
                    exported.Add(type);
                }
            }

            return exported;
        }
    }

    /// <inheritdoc />
    public override AssemblyName GetName() => new(_name);

    /// <inheritdoc />
    public override Type? GetType(string name, bool throwOnError, bool ignoreCase)
    {
        var comparison = ignoreCase ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        foreach (var type in _types)
        {
            if (string.Equals(type.FullName, name, comparison))
            {
                return type;
            }
        }

        return throwOnError ? throw new TypeLoadException(name) : null;
    }
}
