// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace ReactiveUI.Hosting.Extensions.PropertyChecks;

/// <summary>Reports the exact exception type an action throws, so a property can state which exception a rule requires.</summary>
internal static class ThrownException
{
    /// <summary>Runs an action and returns the exact type of the exception it threw.</summary>
    /// <param name="action">The action to run.</param>
    /// <returns>The thrown exception's type, or <see langword="null"/> when the action returned normally.</returns>
    internal static Type? TypeOf(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (Exception exception)
        {
            return exception.GetType();
        }
    }

    /// <summary>Checks that an action throws exactly the expected exception type.</summary>
    /// <typeparam name="TException">The exact exception type required.</typeparam>
    /// <param name="action">The action to run.</param>
    /// <returns><see langword="true"/> when the action threw exactly <typeparamref name="TException"/>.</returns>
    internal static bool IsExactly<TException>(Action action)
        where TException : Exception => TypeOf(action) == typeof(TException);
}
