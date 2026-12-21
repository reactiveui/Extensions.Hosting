// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Generic;

namespace ReactiveUI.Hosting.Extensions.Shared;

/// <summary>Marks one-time work in a host builder's property bag, so only the first caller does it.</summary>
internal static class HostPropertyClaim
{
    /// <summary>Claims a key in the property bag.</summary>
    /// <param name="properties">The host builder's property bag.</param>
    /// <param name="key">The key that marks the work.</param>
    /// <returns><see langword="true"/> for the first caller; <see langword="false"/> once the key is claimed.</returns>
    internal static bool TryClaim(IDictionary<object, object> properties, object key)
    {
        if (properties.ContainsKey(key))
        {
            return false;
        }

        properties[key] = true;
        return true;
    }
}
