// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace ReactiveUI.Hosting.Extensions.Plugins.SourceGenerators.Tests;

/// <summary>Tests for <see cref="PluginType"/> sorting and the <see cref="EquatableArray{T}"/> it returns.</summary>
public class PluginTypeTests
{
    /// <summary>Plug-ins drawn from few names and orders, so ties and duplicates are common, with skipped classes as nulls.</summary>
    private static readonly Gen<ImmutableArray<PluginType?>> Plugins =
        Gen.Select(Gen.OneOf("global::A", "global::B", "global::a", "global::A.B"), Gen.Int[-2, 2], static (name, order) => new PluginType(name, order))
            .Nullable()
            .Array[0, 12]
            .Select(ImmutableArray.Create);

    /// <summary>Verifies that sorting drops skipped classes and orders by order, then by ordinal name, as an insertion sort does.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Sort_AnyPlugins_MatchesInsertionSortModel()
    {
        var samples = await PropertyRun.HoldsAsync(Plugins, static plugins => PluginType.Sort(plugins).Equals(new(InsertionSort(plugins))));

        await Assert.That(samples).IsGreaterThan(0);
    }

    /// <summary>Verifies that arrays with equal items are equal with equal hash codes, and that a change to any item makes them differ.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EquatableArray_EqualityContract_ComparesItems()
    {
        var samples = await PropertyRun.HoldsAsync(Gen.String[Gen.Char["ab"], 0, 2].Array[0, 4], static items =>
        {
            var left = new EquatableArray<string>(items);
            var copy = new EquatableArray<string>([.. items]);
            var longer = new EquatableArray<string>([.. items, "x"]);
            var changed = items.Length == 0 || left != new EquatableArray<string>([.. items[..^1], $"{items[^1]}!"]);
            return left == copy && left.GetHashCode() == copy.GetHashCode() && left != longer && changed;
        });

        await Assert.That(samples).IsGreaterThan(0);
    }

    /// <summary>Verifies that a default array, whose items are null, is empty and equal to an empty array.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EquatableArray_Default_IsEmptyAndEqualsEmpty()
    {
        EquatableArray<string> unset = default;

        await Assert.That(unset.IsEmpty).IsTrue();
        await Assert.That(unset.Length).IsEqualTo(0);
        await Assert.That(unset == new EquatableArray<string>([])).IsTrue();
        await Assert.That(unset.GetHashCode()).IsEqualTo(new EquatableArray<string>([]).GetHashCode());
    }

    /// <summary>Sorts plug-ins the slow, plain way: each one is inserted after every plug-in that sorts before or level with it.</summary>
    /// <param name="plugins">The plug-ins, with nulls for skipped classes.</param>
    /// <returns>The sorted plug-ins.</returns>
    private static PluginType[] InsertionSort(ImmutableArray<PluginType?> plugins)
    {
        var sorted = new List<PluginType>();
        foreach (var plugin in plugins)
        {
            if (plugin is not { } value)
            {
                continue;
            }

            var position = sorted.Count;
            while (position > 0 && IsBefore(value, sorted[position - 1]))
            {
                position--;
            }

            sorted.Insert(position, value);
        }

        return [.. sorted];
    }

    /// <summary>Determines whether one plug-in sorts strictly before another.</summary>
    /// <param name="left">The first plug-in.</param>
    /// <param name="right">The second plug-in.</param>
    /// <returns>true when <paramref name="left"/> has a lower order, or the same order and an ordinally lower name.</returns>
    private static bool IsBefore(PluginType left, PluginType right) =>
        left.Order < right.Order || (left.Order == right.Order && string.CompareOrdinal(left.TypeName, right.TypeName) < 0);
}
