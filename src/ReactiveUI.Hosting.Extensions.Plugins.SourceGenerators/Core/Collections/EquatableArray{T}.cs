// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace ReactiveUI.Hosting.Extensions.Plugins.SourceGenerators.Collections;

/// <summary>An array compared by its items, so generator pipeline stages that hold one can be cached between edits.</summary>
/// <typeparam name="T">The item type.</typeparam>
/// <param name="Items">The items; a default instance holds none.</param>
internal readonly record struct EquatableArray<T>(T[] Items)
    where T : IEquatable<T>
{
    /// <summary>Gets the items, or an empty array for a default instance.</summary>
    internal T[] Values => Items ?? [];

    /// <summary>Gets the number of items.</summary>
    internal int Length => Values.Length;

    /// <summary>Gets a value indicating whether the array holds no items.</summary>
    internal bool IsEmpty => Values.Length == 0;

    /// <summary>Compares the items of two arrays in order.</summary>
    /// <param name="other">The array to compare with.</param>
    /// <returns>true when both hold equal items in the same order.</returns>
    public bool Equals(EquatableArray<T> other)
    {
        var left = Values;
        var right = other.Values;
        if (left.Length != right.Length)
        {
            return false;
        }

        for (var index = 0; index < left.Length; index++)
        {
            if (!left[index].Equals(right[index]))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Combines the hash codes of the items.</summary>
    /// <returns>The combined hash code.</returns>
    public override int GetHashCode()
    {
        // netstandard2.0 has no System.HashCode.
        var hash = 17;
        foreach (var item in Values)
        {
            hash = unchecked((hash * 31) + item.GetHashCode());
        }

        return hash;
    }
}
