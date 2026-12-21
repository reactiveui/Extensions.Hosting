// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Diagnostics.CodeAnalysis;

namespace ReactiveUI.Hosting.Extensions.Shared;

/// <summary>Checks that a type a caller registers derives from, or implements, the type a UI framework needs.</summary>
internal static class UiTypeRequirement
{
    /// <summary>Throws when the type is missing or does not derive from the required type.</summary>
    /// <param name="candidate">The type the caller registers.</param>
    /// <param name="requiredType">The base class or interface the type must have.</param>
    /// <param name="message">The error message when the type does not qualify.</param>
    /// <param name="parameterName">The caller's parameter name, reported in the exception.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="candidate"/> is null.</exception>
    /// <exception cref="ArgumentException">Thrown when <paramref name="candidate"/> does not derive from <paramref name="requiredType"/>.</exception>
    internal static void Require([NotNull] Type? candidate, Type requiredType, string message, string parameterName)
    {
        ArgumentExceptionHelper.ThrowIfNull(candidate, parameterName);
        if (requiredType.IsAssignableFrom(candidate))
        {
            return;
        }

        throw new ArgumentException(message, parameterName);
    }
}
