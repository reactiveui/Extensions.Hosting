// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;

namespace ReactiveUI.Hosting.Extensions.PropertyChecks;

/// <summary>Runs a CsCheck property and reports how many samples it checked, so a test can assert the property really ran.</summary>
internal static class PropertyRun
{
    /// <summary>Checks that a rule holds for every generated value.</summary>
    /// <typeparam name="T">The generated value type.</typeparam>
    /// <param name="generator">The generator of inputs.</param>
    /// <param name="rule">The rule that must hold for every input; it must not assert.</param>
    /// <param name="threads">The number of threads to sample on, or a value below one for the CsCheck default.</param>
    /// <returns>The number of samples the rule was checked against.</returns>
    internal static async Task<long> HoldsAsync<T>(Gen<T> generator, Func<T, bool> rule, int threads = -1)
    {
        long samples = 0;
        await generator.SampleAsync(
            sample =>
            {
                _ = Interlocked.Increment(ref samples);
                return Task.FromResult(rule(sample));
            },
            threads: threads);
        return Interlocked.Read(ref samples);
    }

    /// <summary>Checks that an asynchronous rule holds for every generated value.</summary>
    /// <typeparam name="T">The generated value type.</typeparam>
    /// <param name="generator">The generator of inputs.</param>
    /// <param name="rule">The asynchronous rule that must hold for every input; it must not assert.</param>
    /// <param name="threads">The number of threads to sample on, or a value below one for the CsCheck default.</param>
    /// <param name="iterations">The number of samples to draw.</param>
    /// <returns>The number of samples the rule was checked against.</returns>
    internal static async Task<long> HoldsAsync<T>(Gen<T> generator, Func<T, Task<bool>> rule, int threads, int iterations)
    {
        long samples = 0;
        await generator.SampleAsync(
            async sample =>
            {
                _ = Interlocked.Increment(ref samples);
                return await rule(sample).ConfigureAwait(false);
            },
            iter: iterations,
            threads: threads);
        return Interlocked.Read(ref samples);
    }
}
