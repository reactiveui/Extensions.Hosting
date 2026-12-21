// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Reflection;
using ReactiveUI.Hosting.Extensions.Reactive.Plugins.Internals;
using RuntimeLoadContext = System.Runtime.Loader.AssemblyLoadContext;

namespace ReactiveUI.Hosting.Extensions.Tests;

/// <summary>Property tests for <see cref="AssemblyLoadContextExtensions"/>.</summary>
public class ReactiveAssemblyLoadContextExtensionsTests
{
    /// <summary>Generates a name that is present, differs in case, or is absent.</summary>
    private static readonly Gen<NameQuery> _queries = Gen.Select(
        Gen.Int[0, 2],
        Gen.Int[0, int.MaxValue],
        Gen.Guid,
        static (kind, index, guid) => new NameQuery(kind, index, guid));

    /// <summary>Verifies that lookup finds the first default-context assembly with exactly the requested name, and nothing otherwise.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task TryGetAssembly_AnyName_FindsFirstExactNameInDefaultContext() =>
        await Assert.That(static () => _queries.Sample(static query =>
        {
            List<Assembly> loaded = new();
            foreach (var assembly in RuntimeLoadContext.Default.Assemblies)
            {
                if (assembly.GetName().Name is not null)
                {
                    loaded.Add(assembly);
                }
            }

            var requested = RequestedName(query, loaded);
            var expected = FirstNamed(loaded, requested);
            var found = AssemblyLoadContext.Default.TryGetAssembly(new(requested), out var actual);
            return found == (expected is not null) && ReferenceEquals(actual, expected);
        })).ThrowsNothing();

    /// <summary>Verifies that a null context finds nothing, and a null name finds nothing in a real context.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task TryGetAssembly_NullContextOrName_FindsNothing() =>
        await Assert.That(static () => Gen.Bool.Sample(static nullContext =>
        {
            var context = nullContext ? null! : AssemblyLoadContext.Default;
            var found = context.TryGetAssembly(typeof(object).Assembly.GetName(), out var actual);
            if (nullContext)
            {
                return !found && actual is null;
            }

            found = context.TryGetAssembly(null!, out actual);
            return !found && actual is null;
        })).ThrowsNothing();

    /// <summary>Finds the first assembly with exactly the given simple name.</summary>
    /// <param name="assemblies">The assemblies to search.</param>
    /// <param name="name">The simple name.</param>
    /// <returns>The first match, or null.</returns>
    private static Assembly? FirstNamed(List<Assembly> assemblies, string name)
    {
        foreach (var assembly in assemblies)
        {
            if (assembly.GetName().Name == name)
            {
                return assembly;
            }
        }

        return null;
    }

    /// <summary>Picks the assembly name a query asks for.</summary>
    /// <param name="query">The query.</param>
    /// <param name="loaded">The loaded assemblies with names.</param>
    /// <returns>The simple name to look up.</returns>
    private static string RequestedName(NameQuery query, List<Assembly> loaded)
    {
        var present = loaded[query.Index % loaded.Count].GetName().Name!;
        return query.Kind switch
        {
            0 => present,
            1 => present.ToUpperInvariant(),
            _ => $"Missing.{query.Missing:N}",
        };
    }

    /// <summary>Describes one lookup.</summary>
    /// <param name="Kind">0 for a loaded name, 1 for the same name in upper case, 2 for a name that is absent.</param>
    /// <param name="Index">Selects which loaded assembly's name is used.</param>
    /// <param name="Missing">A unique token for an absent name.</param>
    private readonly record struct NameQuery(int Kind, int Index, Guid Missing);
}
