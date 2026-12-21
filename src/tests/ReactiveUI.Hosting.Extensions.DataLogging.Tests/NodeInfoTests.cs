// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;

namespace ReactiveUI.Hosting.Extensions.DataLogging.Tests;

/// <summary>Property checks for <see cref="NodeInfo"/>.</summary>
public sealed class NodeInfoTests
{
    /// <summary>Verifies a new node starts with no path, no content and no attributes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NodeInfo_New_HasNoPathContentOrAttributes()
    {
        var node = new NodeInfo();

        await Assert.That(node.XPath).IsNull();
        await Assert.That(node.NodeContent).IsNull();
        await Assert.That(node.Attributes.Count).IsEqualTo(0);
    }

    /// <summary>Verifies the path and content hold what was last assigned, including a missing value, without affecting each other.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NodeInfo_AnyAssignments_HoldLastAssignedValues() =>
        await Assert.That(static () => Gen.Select(Gen.String[0, 12].Null().List, Gen.String[0, 12].Null().List)
            .Sample(static pair => AssignmentsAreHeld(pair.Item1, pair.Item2))).ThrowsNothing();

    /// <summary>Verifies the attributes behave as a case-sensitive dictionary that keeps its identity across any sequence of changes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Attributes_AnyChangeSequence_MatchesOrdinalDictionaryModel() =>
        await Assert.That(static () => Gen.Select(Gen.String[Gen.Char["abAB"], 0, 3], Gen.String[0, 3], Gen.Bool).List
            .Sample(AttributesMatchModel)).ThrowsNothing();

    /// <summary>Checks the path and content properties against the last assigned values.</summary>
    /// <param name="paths">The paths to assign in order.</param>
    /// <param name="contents">The contents to assign in order.</param>
    /// <returns>true when each property holds the last value assigned to it.</returns>
    private static bool AssignmentsAreHeld(List<string?> paths, List<string?> contents)
    {
        var node = new NodeInfo();
        string? lastPath = null;
        string? lastContent = null;
        foreach (var path in paths)
        {
            node.XPath = path;
            lastPath = path;
            if (node.NodeContent != lastContent)
            {
                return false;
            }
        }

        foreach (var content in contents)
        {
            node.NodeContent = content;
            lastContent = content;
            if (node.XPath != lastPath)
            {
                return false;
            }
        }

        return node.XPath == lastPath && node.NodeContent == lastContent;
    }

    /// <summary>Checks a sequence of adds and removes against a plain dictionary.</summary>
    /// <param name="changes">The key, the value and whether to add or remove.</param>
    /// <returns>true when the attributes equal the model after every change.</returns>
    private static bool AttributesMatchModel(List<(string Key, string Value, bool Add)> changes)
    {
        var node = new NodeInfo();
        var attributes = node.Attributes;
        var model = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var (key, value, add) in changes)
        {
            if (add)
            {
                node.Attributes[key] = value;
                model[key] = value;
            }
            else
            {
                _ = node.Attributes.Remove(key);
                _ = model.Remove(key);
            }

            if (!ReferenceEquals(node.Attributes, attributes) || !SameEntries(node.Attributes, model))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Compares two dictionaries entry by entry.</summary>
    /// <param name="actual">The dictionary under test.</param>
    /// <param name="expected">The dictionary to compare with.</param>
    /// <returns>true when both hold the same keys and values.</returns>
    private static bool SameEntries(Dictionary<string, string> actual, Dictionary<string, string> expected)
    {
        if (actual.Count != expected.Count)
        {
            return false;
        }

        foreach (var pair in expected)
        {
            if (!actual.TryGetValue(pair.Key, out var value) || value != pair.Value)
            {
                return false;
            }
        }

        return true;
    }
}
