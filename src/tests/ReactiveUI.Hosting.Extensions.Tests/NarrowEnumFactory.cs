// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Reflection;
using System.Reflection.Emit;

namespace ReactiveUI.Hosting.Extensions.Tests;

/// <summary>Builds enums backed by byte, sbyte, short and ushort, which the repository analyzers forbid in source.</summary>
internal static class NarrowEnumFactory
{
    /// <summary>Stores the dynamic module that holds the generated enums.</summary>
    private static readonly ModuleBuilder _module = AssemblyBuilder
        .DefineDynamicAssembly(new("ReactiveUI.Hosting.Extensions.Tests.NarrowEnums"), AssemblyBuilderAccess.Run)
        .DefineDynamicModule("NarrowEnums");

    /// <summary>Gets an enum backed by <see cref="byte"/>.</summary>
    internal static Type ByteEnum { get; } = Create(nameof(ByteEnum), typeof(byte), (byte)0);

    /// <summary>Gets an enum backed by <see cref="sbyte"/>.</summary>
    internal static Type SByteEnum { get; } = Create(nameof(SByteEnum), typeof(sbyte), (sbyte)0);

    /// <summary>Gets an enum backed by <see cref="short"/>.</summary>
    internal static Type ShortEnum { get; } = Create(nameof(ShortEnum), typeof(short), (short)0);

    /// <summary>Gets an enum backed by <see cref="ushort"/>.</summary>
    internal static Type UShortEnum { get; } = Create(nameof(UShortEnum), typeof(ushort), (ushort)0);

    /// <summary>Creates an enum type with a single zero member.</summary>
    /// <param name="name">The enum name.</param>
    /// <param name="underlyingType">The underlying integral type.</param>
    /// <param name="zero">The boxed zero of the underlying type.</param>
    /// <returns>The created enum type.</returns>
    private static Type Create(string name, Type underlyingType, object zero)
    {
        var builder = _module.DefineEnum(name, TypeAttributes.Public, underlyingType);
        _ = builder.DefineLiteral("None", zero);
        return builder.CreateType();
    }
}
