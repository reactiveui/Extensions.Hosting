// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if NET8_0_OR_GREATER
using System.Buffers;
#endif
using System.Reflection;

#if REACTIVE_SHIM
namespace ReactiveUI.Hosting.Extensions.Reactive.Plugins.Internals;
#else
namespace ReactiveUI.Hosting.Extensions.Plugins.Internals;
#endif

/// <summary>Compares an assembly's simple name without allocating an <see cref="AssemblyName"/> per assembly.</summary>
internal static class AssemblySimpleName
{
    /// <summary>The characters that the assembly full name escapes, so a name that holds one cannot be compared as a prefix.</summary>
    private const string EscapedCharacters = ",=\"'\\[]";

    /// <summary>The type the runtime uses for every assembly it loads.</summary>
    private static readonly Type _runtimeAssemblyType = typeof(object).Assembly.GetType();

#if NET8_0_OR_GREATER
    /// <summary>The set of characters that the assembly full name escapes.</summary>
    private static readonly SearchValues<char> _escapedCharacterSet = SearchValues.Create(EscapedCharacters);
#else
    /// <summary>The set of characters that the assembly full name escapes.</summary>
    private static readonly char[] _escapedCharacterSet = EscapedCharacters.ToCharArray();
#endif

    /// <summary>Determines whether an assembly has the given simple name, using an ordinal comparison.</summary>
    /// <param name="assembly">The assembly to test.</param>
    /// <param name="simpleName">The simple name to look for.</param>
    /// <returns>true when the assembly's simple name equals <paramref name="simpleName"/>; otherwise, false.</returns>
    /// <remarks>The assembly full name is cached by the runtime and starts with the simple name, so comparing its prefix
    /// avoids the copy that <see cref="Assembly.GetName()"/> makes for every assembly. A name the full name would escape
    /// falls back to the exact comparison.</remarks>
    internal static bool Matches(Assembly assembly, string simpleName) =>
        RequiresExactComparison(simpleName) || !HasCachedFullName(assembly)
            ? string.Equals(assembly.GetName().Name, simpleName, StringComparison.Ordinal)
            : MatchesFullName(assembly.FullName.AsSpan(), simpleName);

    /// <summary>Determines whether the assembly is one the runtime loaded, whose full name is cached and always available.</summary>
    /// <param name="assembly">The assembly to test.</param>
    /// <returns>true for a runtime-loaded assembly; false for other implementations, such as a persisted assembly builder, whose full name is not implemented.</returns>
    internal static bool HasCachedFullName(Assembly assembly) => assembly.GetType() == _runtimeAssemblyType;

    /// <summary>Builds the name of a type in the assembly's root namespace, such as "Assembly.Plugin".</summary>
    /// <param name="assembly">The assembly whose simple name is the namespace.</param>
    /// <param name="suffix">The text to append to the simple name, including the dot.</param>
    /// <returns>The simple name followed by <paramref name="suffix"/>.</returns>
    /// <remarks>Reading the simple name from the cached full name avoids the <see cref="AssemblyName"/> copy that
    /// <see cref="Assembly.GetName()"/> makes. A name the full name escapes uses that copy instead.</remarks>
    internal static string CreateTypeName(Assembly assembly, string suffix) =>
        HasCachedFullName(assembly)
            ? CreateTypeName(assembly.FullName.AsSpan(), assembly, suffix)
            : string.Concat(assembly.GetName().Name, suffix);

    /// <summary>Builds the name of a type in an assembly's root namespace from the assembly full name.</summary>
    /// <param name="fullName">The assembly full name, such as "Name, Version=1.0.0.0".</param>
    /// <param name="assembly">The assembly that supplies the simple name when the full name escapes it.</param>
    /// <param name="suffix">The text to append to the simple name, including the dot.</param>
    /// <returns>The simple name followed by <paramref name="suffix"/>.</returns>
    internal static string CreateTypeName(ReadOnlySpan<char> fullName, Assembly assembly, string suffix) =>
        TryGetSimpleName(fullName, out var simpleName)
#if NETFRAMEWORK
            ? simpleName.ToString() + suffix
#else
            ? string.Concat(simpleName, suffix.AsSpan())
#endif
            : string.Concat(assembly.GetName().Name, suffix);

    /// <summary>Reads the simple name from the start of an assembly full name.</summary>
    /// <param name="fullName">The assembly full name, such as "Name, Version=1.0.0.0".</param>
    /// <param name="simpleName">The text before the first comma, or all of <paramref name="fullName"/> when it has no comma.</param>
    /// <returns>true when the simple name holds no escaped character; otherwise, false.</returns>
    internal static bool TryGetSimpleName(ReadOnlySpan<char> fullName, out ReadOnlySpan<char> simpleName)
    {
        var index = fullName.IndexOfAny(_escapedCharacterSet);
        if (index >= 0 && fullName[index] != ',')
        {
            simpleName = default;
            return false;
        }

        simpleName = index < 0 ? fullName : fullName.Slice(0, index);
        return true;
    }

    /// <summary>Determines whether an assembly full name begins with a simple name that ends at the first comma.</summary>
    /// <param name="fullName">The assembly full name, such as "Name, Version=1.0.0.0".</param>
    /// <param name="simpleName">The simple name, which must not hold an escaped character.</param>
    /// <returns>true when the full name starts with the simple name and nothing else belongs to the name.</returns>
    internal static bool MatchesFullName(ReadOnlySpan<char> fullName, string simpleName) =>
        fullName.StartsWith(simpleName.AsSpan(), StringComparison.Ordinal)
        && (fullName.Length == simpleName.Length || fullName[simpleName.Length] == ',');

    /// <summary>Determines whether a simple name cannot be compared against the full name prefix.</summary>
    /// <param name="simpleName">The simple name to inspect.</param>
    /// <returns>true when the name is empty, has edge white space or holds an escaped character.</returns>
    internal static bool RequiresExactComparison(string simpleName) =>
        simpleName.Length == 0
        || char.IsWhiteSpace(simpleName, 0)
        || char.IsWhiteSpace(simpleName, simpleName.Length - 1)
        || simpleName.AsSpan().IndexOfAny(_escapedCharacterSet) >= 0;
}
