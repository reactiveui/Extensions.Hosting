// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using CsCheck;

namespace ReactiveUI.Hosting.Extensions.DataLogging.Tests;

/// <summary>Provides every scope shape the logging event factory understands, with a plain model of the property values each one must produce.</summary>
internal static class Log4NetScopeModel
{
    /// <summary>The property name used for scopes that carry no key of their own.</summary>
    internal const string DefaultKey = "scope";

    /// <summary>The key a scope or message field may use to collide with the event identifier.</summary>
    internal const string EventIdKey = "eventId";

    /// <summary>Provides a shared object whose identity must survive being copied into a property.</summary>
    internal static readonly object SharedObject = new();

    /// <summary>Provides the keys scopes and fields draw from; a small set makes collisions common.</summary>
    internal static readonly Gen<string> Keys = Gen.OneOf("a", "b", "A", "message", DefaultKey, EventIdKey, string.Empty);

    /// <summary>Provides the texts scopes draw from; empty texts and missing texts matter to the joining rule.</summary>
    internal static readonly Gen<string?> Texts = Gen.Frequency(
        (2, Gen.Bool.Select(static _ => (string?)string.Empty)),
        (1, Gen.Bool.Select(static _ => (string?)null)),
        (6, Gen.String[1, 3].Select(static text => (string?)text)));

    /// <summary>Provides the values a message field may hold.</summary>
    internal static readonly Gen<object?> FieldValues = Gen.OneOf(
        Gen.Bool.Select(static _ => (object?)null),
        Gen.String[0, 3].Select(static text => (object?)text),
        Gen.Int.Select(static number => (object?)number),
        Gen.Bool.Select(static _ => (object?)SharedObject));

    /// <summary>Provides one entry per scope shape; the generator picks an index into this table.</summary>
    internal static readonly IReadOnlyList<ScopeShape> Shapes =
    [
        new(static spec => spec.Text, static spec => Single(DefaultKey, spec.Text, spec.Text is not null)),
        new(static _ => null, static _ => []),
        new(static spec => (spec.Key, spec.Text), static spec => Single(spec.Key, spec.Text ?? string.Empty)),
        new(static spec => (spec.Key, spec.Number), static spec => Single(spec.Key, Invariant(spec.Number))),
        new(static spec => (spec.Key, (long)spec.Number * spec.Number), static spec => Single(spec.Key, Invariant((long)spec.Number * spec.Number))),
        new(static spec => (spec.Key, Fraction(spec.Number)), static spec => Single(spec.Key, Invariant(Fraction(spec.Number)))),
        new(static spec => (spec.Key, DecimalFraction(spec.Number)), static spec => Single(spec.Key, Invariant(DecimalFraction(spec.Number)))),
        new(static spec => (spec.Key, (short)spec.Number), static spec => Single(spec.Key, Invariant((short)spec.Number))),
        new(static spec => (spec.Key, (byte)spec.Number), static spec => Single(spec.Key, Invariant((byte)spec.Number))),
        new(static spec => (spec.Key, SingleFraction(spec.Number)), static spec => Single(spec.Key, Invariant(SingleFraction(spec.Number)))),
        new(static spec => (spec.Key, (object?)spec.Number), static spec => Single(spec.Key, Invariant(spec.Number))),
        new(static spec => (spec.Key, (object?)null), static spec => Single(spec.Key, string.Empty)),
        new(static spec => (spec.Key, int.IsEvenInteger(spec.Number)), static spec => Single(DefaultKey, $"({spec.Key}, {BoolText(spec.Number)})")),
        new(static spec => (spec.Key, int.Abs(spec.Number), int.Abs(spec.Number)), static spec => Single(DefaultKey, TripleText(spec))),
        new(static spec => StringPairArray(spec.Pairs), static spec => Many(spec.Pairs, static pair => pair.Text)),
        new(static spec => ObjectPairList(spec.Pairs, ObjectText), static spec => Many(spec.Pairs, ConvertedText)),
        new(static spec => ObjectPairList(spec.Pairs, ObjectNumber), static spec => Many(spec.Pairs, NumberText)),
        new(static spec => ObjectPairList(spec.Pairs, ObjectFraction).ToArray(), static spec => Many(spec.Pairs, FractionText)),
        new(static spec => new LazyPairs<string>(StringPairList(spec.Pairs)), static spec => Many(spec.Pairs, static pair => pair.Text)),
        new(static spec => new LazyPairs<object?>(ObjectPairList(spec.Pairs, ObjectNumber)), static spec => Many(spec.Pairs, NumberText)),
        new(static spec => ToDictionary(spec.Pairs), static spec => Many(Deduplicate(spec.Pairs), ConvertedText)),
        new(static spec => NumberList(spec.Pairs), static _ => []),
        new(static spec => NumberDictionary(spec.Pairs), static _ => []),
        new(static spec => new Printable(spec.Text ?? string.Empty), static spec => Single(DefaultKey, spec.Text ?? string.Empty)),
        new(static spec => spec.Number, static spec => Single(DefaultKey, Invariant(spec.Number))),
        new(static spec => Fraction(spec.Number), static spec => Single(DefaultKey, Invariant(Fraction(spec.Number)))),
        new(static spec => int.IsEvenInteger(spec.Number), static spec => Single(DefaultKey, BoolText(spec.Number))),
        new(static spec => new KeyValuePair<string, string>(spec.Key, spec.Text ?? string.Empty), static spec => Single(DefaultKey, $"[{spec.Key}, {spec.Text}]")),
    ];

    /// <summary>Generates a scope specification.</summary>
    internal static readonly Gen<ScopeSpec> Specs = Gen.Select(
        Gen.Int[0, Shapes.Count - 1],
        Keys,
        Texts,
        Gen.Int[-9, 9],
        Gen.Select(Keys, Texts, Gen.Int[-9, 9], static (key, text, number) => new PairSpec(key, text, number)).List[0, 3],
        static (shape, key, text, number, pairs) => new ScopeSpec(shape, key, text, number, pairs));

    /// <summary>The divisor that turns a whole number into a fraction every binary floating point type holds exactly.</summary>
    private const double FractionDivisor = 8.0;

    /// <summary>The decimal form of <see cref="FractionDivisor"/>.</summary>
    private const decimal DecimalFractionDivisor = 8M;

    /// <summary>The single precision form of <see cref="FractionDivisor"/>.</summary>
    private const float SingleFractionDivisor = 8F;

    /// <summary>Builds the scope object a specification describes.</summary>
    /// <param name="spec">The specification.</param>
    /// <returns>The scope object, which may be null.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static object? Build(ScopeSpec spec) => Shapes[spec.Shape].Build(spec);

    /// <summary>Builds the scope objects of a list of specifications.</summary>
    /// <param name="specs">The specifications in order.</param>
    /// <returns>The scope objects in the same order.</returns>
    internal static List<object?> BuildAll(List<ScopeSpec> specs)
    {
        var scopes = new List<object?>(specs.Count);
        foreach (var spec in specs)
        {
            scopes.Add(Build(spec));
        }

        return scopes;
    }

    /// <summary>Computes the value each property must hold after a sequence of scopes was added.</summary>
    /// <param name="specs">The scopes in the order they are begun.</param>
    /// <returns>The expected property values by name.</returns>
    internal static Dictionary<string, object?> ExpectedProperties(List<ScopeSpec> specs)
    {
        var appends = new Dictionary<string, List<string?>>(StringComparer.Ordinal);
        foreach (var spec in specs)
        {
            foreach (var append in Shapes[spec.Shape].Expect(spec))
            {
                var values = CollectionsMarshal.GetValueRefOrAddDefault(appends, append.Key, out _) ??= [];
                values.Add(append.Value);
            }
        }

        var result = new Dictionary<string, object?>(StringComparer.Ordinal);
        foreach (var pair in appends)
        {
            result[pair.Key] = Join(pair.Value);
        }

        return result;
    }

    /// <summary>Joins the values added to one property: leading empty values are replaced, later ones are joined with a single space.</summary>
    /// <param name="values">The values added in order.</param>
    /// <returns>The final value of the property.</returns>
    internal static string? Join(List<string?> values)
    {
        var firstFilled = values.FindIndex(static value => !string.IsNullOrEmpty(value));
        return firstFilled < 0 ? values[^1] : string.Join(' ', values.GetRange(firstFilled, values.Count - firstFilled));
    }

    /// <summary>Formats a number the way the invariant culture does.</summary>
    /// <param name="value">The value to format.</param>
    /// <returns>The invariant text.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static string Invariant(IFormattable value) => value.ToString(null, CultureInfo.InvariantCulture);

    /// <summary>Creates a culture whose number formatting differs from the invariant culture in every visible way.</summary>
    /// <returns>The culture.</returns>
    internal static CultureInfo CreateUnusualCulture()
    {
        var culture = (CultureInfo)CultureInfo.InvariantCulture.Clone();
        culture.NumberFormat.NumberDecimalSeparator = ",";
        culture.NumberFormat.NegativeSign = "~";
        culture.NumberFormat.PositiveSign = "#";
        return culture;
    }

    /// <summary>Turns a whole number into a double fraction.</summary>
    /// <param name="number">The whole number.</param>
    /// <returns>The fraction.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static double Fraction(int number) => number / FractionDivisor;

    /// <summary>Turns a whole number into a decimal fraction.</summary>
    /// <param name="number">The whole number.</param>
    /// <returns>The fraction.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static decimal DecimalFraction(int number) => number / DecimalFractionDivisor;

    /// <summary>Turns a whole number into a single precision fraction.</summary>
    /// <param name="number">The whole number.</param>
    /// <returns>The fraction.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static float SingleFraction(int number) => number / SingleFractionDivisor;

    /// <summary>Gives the text a three-part tuple scope falls back to; the number is not negative because the tuple text uses the current culture for its parts.</summary>
    /// <param name="spec">The scope specification.</param>
    /// <returns>The tuple text.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static string TripleText(ScopeSpec spec) => $"({spec.Key}, {Invariant(int.Abs(spec.Number))}, {Invariant(int.Abs(spec.Number))})";

    /// <summary>Gives the text of a boolean chosen by whether a number is even.</summary>
    /// <param name="number">The number.</param>
    /// <returns>"True" for an even number, otherwise "False".</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static string BoolText(int number) => int.IsEvenInteger(number) ? "True" : "False";

    /// <summary>Gives the object value of a pair that holds its text.</summary>
    /// <param name="pair">The pair.</param>
    /// <returns>The text.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static object? ObjectText(PairSpec pair) => pair.Text;

    /// <summary>Gives the object value of a pair that holds its number.</summary>
    /// <param name="pair">The pair.</param>
    /// <returns>The boxed number.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static object? ObjectNumber(PairSpec pair) => pair.Number;

    /// <summary>Gives the object value of a pair that holds its number as a fraction.</summary>
    /// <param name="pair">The pair.</param>
    /// <returns>The boxed fraction.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static object? ObjectFraction(PairSpec pair) => Fraction(pair.Number);

    /// <summary>Gives the text an object value holding the pair text converts to; a missing text becomes empty.</summary>
    /// <param name="pair">The pair.</param>
    /// <returns>The converted text.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static string? ConvertedText(PairSpec pair) => pair.Text ?? string.Empty;

    /// <summary>Gives the text of the pair number.</summary>
    /// <param name="pair">The pair.</param>
    /// <returns>The invariant text.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static string? NumberText(PairSpec pair) => Invariant(pair.Number);

    /// <summary>Gives the text of the pair number as a fraction.</summary>
    /// <param name="pair">The pair.</param>
    /// <returns>The invariant text.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static string? FractionText(PairSpec pair) => Invariant(Fraction(pair.Number));

    /// <summary>Creates one expected append.</summary>
    /// <param name="key">The property name.</param>
    /// <param name="value">The appended text.</param>
    /// <param name="applies">false when the scope adds nothing.</param>
    /// <returns>The expected appends.</returns>
    private static List<Append> Single(string key, string? value, bool applies = true) => applies ? [new(key, value)] : [];

    /// <summary>Creates the expected appends of a list of pairs.</summary>
    /// <param name="pairs">The pairs in order.</param>
    /// <param name="valueOf">Selects the appended text of a pair.</param>
    /// <returns>The expected appends.</returns>
    private static List<Append> Many(List<PairSpec> pairs, Func<PairSpec, string?> valueOf)
    {
        var appends = new List<Append>(pairs.Count);
        foreach (var pair in pairs)
        {
            appends.Add(new(pair.Key, valueOf(pair)));
        }

        return appends;
    }

    /// <summary>Builds an array of text pairs.</summary>
    /// <param name="pairs">The pairs in order.</param>
    /// <returns>The array.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static KeyValuePair<string, string>[] StringPairArray(List<PairSpec> pairs) => StringPairList(pairs).ToArray();

    /// <summary>Builds a list of text pairs.</summary>
    /// <param name="pairs">The pairs in order.</param>
    /// <returns>The list.</returns>
    private static List<KeyValuePair<string, string>> StringPairList(List<PairSpec> pairs)
    {
        var list = new List<KeyValuePair<string, string>>(pairs.Count);
        foreach (var pair in pairs)
        {
            list.Add(new(pair.Key, pair.Text!));
        }

        return list;
    }

    /// <summary>Builds a list of object pairs.</summary>
    /// <param name="pairs">The pairs in order.</param>
    /// <param name="valueOf">Selects the object value of a pair.</param>
    /// <returns>The list.</returns>
    private static List<KeyValuePair<string, object?>> ObjectPairList(List<PairSpec> pairs, Func<PairSpec, object?> valueOf)
    {
        var list = new List<KeyValuePair<string, object?>>(pairs.Count);
        foreach (var pair in pairs)
        {
            list.Add(new(pair.Key, valueOf(pair)));
        }

        return list;
    }

    /// <summary>Builds a list of numbers, which is enumerable but holds no pairs.</summary>
    /// <param name="pairs">The pairs whose numbers are used.</param>
    /// <returns>The list.</returns>
    private static List<int> NumberList(List<PairSpec> pairs)
    {
        var list = new List<int>(pairs.Count);
        foreach (var pair in pairs)
        {
            list.Add(pair.Number);
        }

        return list;
    }

    /// <summary>Builds a dictionary of numbers, which is enumerable but holds no supported pairs.</summary>
    /// <param name="pairs">The pairs whose keys and numbers are used.</param>
    /// <returns>The dictionary.</returns>
    private static Dictionary<string, int> NumberDictionary(List<PairSpec> pairs)
    {
        var dictionary = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var pair in pairs)
        {
            dictionary[pair.Key] = pair.Number;
        }

        return dictionary;
    }

    /// <summary>Keeps the first position and the last value of every key.</summary>
    /// <param name="pairs">The pairs in order.</param>
    /// <returns>The pairs a dictionary built from them would enumerate.</returns>
    private static List<PairSpec> Deduplicate(List<PairSpec> pairs)
    {
        var result = new List<PairSpec>();
        foreach (var pair in pairs)
        {
            var index = result.FindIndex(existing => string.Equals(existing.Key, pair.Key, StringComparison.Ordinal));
            if (index < 0)
            {
                result.Add(pair);
            }
            else
            {
                result[index] = pair;
            }
        }

        return result;
    }

    /// <summary>Builds a dictionary scope from pairs, a later pair replacing an earlier one with the same key.</summary>
    /// <param name="pairs">The pairs in order.</param>
    /// <returns>The dictionary.</returns>
    private static Dictionary<string, object?> ToDictionary(List<PairSpec> pairs)
    {
        var dictionary = new Dictionary<string, object?>(StringComparer.Ordinal);
        foreach (var pair in pairs)
        {
            dictionary[pair.Key] = pair.Text;
        }

        return dictionary;
    }

    /// <summary>Describes one value added to a property.</summary>
    /// <param name="Key">The property name.</param>
    /// <param name="Value">The appended text.</param>
    internal readonly record struct Append(string Key, string? Value);

    /// <summary>Provides a sequence of pairs that is neither a list nor a collection.</summary>
    /// <typeparam name="T">The type of the pair values.</typeparam>
    /// <param name="pairs">The pairs to enumerate.</param>
    internal sealed class LazyPairs<T>(List<KeyValuePair<string, T>> pairs) : IEnumerable<KeyValuePair<string, T>>
    {
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IEnumerator<KeyValuePair<string, T>> GetEnumerator() => ((IEnumerable<KeyValuePair<string, T>>)pairs).GetEnumerator();

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }

    /// <summary>Provides a scope whose text form is a known value.</summary>
    /// <param name="text">The text form.</param>
    private sealed class Printable(string text)
    {
        /// <inheritdoc/>
        public override string ToString() => text;
    }

    /// <summary>Describes one scope shape.</summary>
    /// <param name="Build">Builds the scope object from a specification.</param>
    /// <param name="Expect">Lists the appends the scope must cause.</param>
    internal sealed record ScopeShape(Func<ScopeSpec, object?> Build, Func<ScopeSpec, List<Append>> Expect);

    /// <summary>Describes a scope to build.</summary>
    /// <param name="Shape">The index into <see cref="Shapes"/>.</param>
    /// <param name="Key">The key for keyed scopes.</param>
    /// <param name="Text">The text for text scopes, which may be missing.</param>
    /// <param name="Number">The number for numeric scopes.</param>
    /// <param name="Pairs">The pairs for collection scopes.</param>
    internal sealed record ScopeSpec(int Shape, string Key, string? Text, int Number, List<PairSpec> Pairs);

    /// <summary>Describes one key and value of a collection scope.</summary>
    /// <param name="Key">The key.</param>
    /// <param name="Text">The text value, which may be missing.</param>
    /// <param name="Number">The numeric value.</param>
    internal sealed record PairSpec(string Key, string? Text, int Number);
}
