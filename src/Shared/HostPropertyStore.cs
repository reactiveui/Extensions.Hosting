// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;

namespace ReactiveUI.Hosting.Extensions.Shared;

/// <summary>Keeps one shared value per key in a host builder's property bag.</summary>
internal static class HostPropertyStore
{
    /// <summary>Gets the value stored under a key, or creates and stores it when the key is missing.</summary>
    /// <typeparam name="T">The type of the stored value.</typeparam>
    /// <param name="properties">The host builder's property bag.</param>
    /// <param name="key">The key the value is stored under.</param>
    /// <param name="create">Creates the value when the key is missing.</param>
    /// <param name="value">The stored or newly created value.</param>
    /// <returns><see langword="true"/> when the value was already stored; <see langword="false"/> when it was created.</returns>
    internal static bool TryGetOrAdd<T>(IDictionary<object, object> properties, object key, Func<T> create, out T value)
        where T : class
    {
        if (properties.TryGetValue(key, out var stored))
        {
            value = (T)stored;
            return true;
        }

        value = create();
        properties[key] = value;
        return false;
    }
}
