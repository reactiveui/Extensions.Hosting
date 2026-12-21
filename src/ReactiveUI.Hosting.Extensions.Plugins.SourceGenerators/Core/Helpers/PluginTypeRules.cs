// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using Microsoft.CodeAnalysis;

namespace ReactiveUI.Hosting.Extensions.Plugins.SourceGenerators.Helpers;

/// <summary>Decides which plug-in classes generated code can create, shared by the generator and the analyzer so they always agree.</summary>
internal static class PluginTypeRules
{
    /// <summary>Checks that generated code can create a class marked with <c>RegisterPluginAttribute</c>, and reads its order.</summary>
    /// <param name="type">The marked class. <c>RegisterPluginAttribute</c> only applies to classes.</param>
    /// <param name="symbols">The plug-in package's symbols.</param>
    /// <param name="order">The class's <c>PluginOrderAttribute</c> value, or 0 when it has none.</param>
    /// <returns><see cref="PluginTypeViolation.None"/>, or the first rule the class breaks.</returns>
    internal static PluginTypeViolation Validate(INamedTypeSymbol type, PluginLibrarySymbols symbols, out int order)
    {
        order = 0;
        if (type.IsAbstract || type.IsStatic)
        {
            return PluginTypeViolation.Abstract;
        }

        // IsGenericType is also true when a containing type has type parameters.
        if (type.IsGenericType)
        {
            return PluginTypeViolation.Generic;
        }

        if (!Implements(type, symbols.PluginInterface))
        {
            return PluginTypeViolation.NotAPlugin;
        }

        if (!IsAccessibleFromAssembly(type))
        {
            return PluginTypeViolation.NotAccessible;
        }

        if (!HasParameterlessConstructor(type))
        {
            return PluginTypeViolation.NoParameterlessConstructor;
        }

        return TryGetOrder(type, symbols.PluginOrderAttribute, out order) ? PluginTypeViolation.None : PluginTypeViolation.InvalidOrder;
    }

    /// <summary>Reads a class's <c>PluginOrderAttribute</c> value at compile time.</summary>
    /// <param name="type">The class to read.</param>
    /// <param name="orderAttribute">The <c>PluginOrderAttribute</c> class.</param>
    /// <param name="order">The order, or 0 when the class has no order attribute.</param>
    /// <returns>false when the value is not an int or an enum value that fits in an int.</returns>
    internal static bool TryGetOrder(INamedTypeSymbol type, INamedTypeSymbol orderAttribute, out int order)
    {
        foreach (var attribute in type.GetAttributes())
        {
            if (!SymbolEqualityComparer.Default.Equals(attribute.AttributeClass, orderAttribute))
            {
                continue;
            }

            var arguments = attribute.ConstructorArguments;
            if (arguments.IsEmpty)
            {
                break;
            }

            return TryConvertToInt32(arguments[0], out order);
        }

        order = 0;
        return true;
    }

    /// <summary>Reads an order argument that is an int, or an enum value that fits in an int.</summary>
    /// <param name="argument">The attribute argument.</param>
    /// <param name="value">The order.</param>
    /// <returns>false for any other argument.</returns>
    /// <remarks>
    /// <c>[PluginOrder(n)]</c> binds the int constructor and an enum value binds the object constructor. The object constructor
    /// also accepts strings, floating-point numbers and other values that <see cref="Convert.ToInt32(object)"/> converts with the
    /// current culture or by rounding at run time; generated code cannot reproduce that, so those are rejected here instead.
    /// </remarks>
    internal static bool TryConvertToInt32(TypedConstant argument, out int value)
    {
        // Every integral type fits in a decimal, so the range check needs no exception handling.
        if (argument.Kind is TypedConstantKind.Primitive or TypedConstantKind.Enum
            && argument.Value is IConvertible convertible
            && convertible.GetTypeCode() is >= TypeCode.SByte and <= TypeCode.UInt64)
        {
            var number = convertible.ToDecimal(CultureInfo.InvariantCulture);
            if (number is >= int.MinValue and <= int.MaxValue)
            {
                value = (int)number;
                return true;
            }
        }

        value = 0;
        return false;
    }

    /// <summary>Determines whether a type implements an interface, directly or through a base class or another interface.</summary>
    /// <param name="type">The type to check.</param>
    /// <param name="interfaceType">The interface.</param>
    /// <returns>true when the type implements the interface.</returns>
    internal static bool Implements(INamedTypeSymbol type, INamedTypeSymbol interfaceType)
    {
        foreach (var implemented in type.AllInterfaces)
        {
            if (SymbolEqualityComparer.Default.Equals(implemented, interfaceType))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Determines whether code elsewhere in the type's assembly can name it.</summary>
    /// <param name="type">The type to check.</param>
    /// <returns>true when the type and every type it is nested in are public or internal, and none is file-local.</returns>
    private static bool IsAccessibleFromAssembly(INamedTypeSymbol type)
    {
        for (INamedTypeSymbol? current = type; current is not null; current = current.ContainingType)
        {
            if (current.IsFileLocal || !IsAssemblyAccessible(current.DeclaredAccessibility))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Determines whether a class has a parameterless constructor that code in its assembly can call.</summary>
    /// <param name="type">The class to check.</param>
    /// <returns>true when such a constructor exists, including the implicit one.</returns>
    private static bool HasParameterlessConstructor(INamedTypeSymbol type)
    {
        foreach (var constructor in type.InstanceConstructors)
        {
            if (constructor.Parameters.IsEmpty && IsAssemblyAccessible(constructor.DeclaredAccessibility))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Determines whether an accessibility lets other code in the same assembly use a member.</summary>
    /// <param name="accessibility">The declared accessibility.</param>
    /// <returns>true for public, internal and protected internal.</returns>
    private static bool IsAssemblyAccessible(Accessibility accessibility) =>
        accessibility is Accessibility.Public or Accessibility.Internal or Accessibility.ProtectedOrInternal;
}
