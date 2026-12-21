// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Numerics;
using ReactiveUI.Hosting.Extensions.Reactive.Plugins;

namespace ReactiveUI.Hosting.Extensions.Tests;

/// <summary>Property tests for <see cref="PluginOrderAttribute"/>.</summary>
public partial class ReactivePluginOrderAttributeTests
{
    /// <summary>Generates int boundaries so range checks are hit on purpose.</summary>
    private static readonly Gen<long> _longWithIntEdges = Gen.Frequency(
        (1, Gen.OneOf(
            (long)int.MinValue,
            (long)int.MinValue - 1,
            (long)int.MaxValue,
            (long)int.MaxValue + 1,
            -1L,
            0L,
            1L)),
        (9, Gen.Long));

    /// <summary>Generates a boxed enum of every underlying type with its numeric value.</summary>
    private static readonly Gen<(object Value, BigInteger Number)> _enumValues = Gen.OneOf(
        Gen.Byte.Select(static v => (Enum.ToObject(NarrowEnumFactory.ByteEnum, v), (BigInteger)v)),
        Gen.SByte.Select(static v => (Enum.ToObject(NarrowEnumFactory.SByteEnum, v), (BigInteger)v)),
        Gen.Short.Select(static v => (Enum.ToObject(NarrowEnumFactory.ShortEnum, v), (BigInteger)v)),
        Gen.UShort.Select(static v => (Enum.ToObject(NarrowEnumFactory.UShortEnum, v), (BigInteger)v)),
        Gen.Int.Select(static v => ((object)(IntOrder)v, (BigInteger)v)),
        Gen.UInt.Select(static v => ((object)(UIntOrder)v, (BigInteger)v)),
        _longWithIntEdges.Select(static v => ((object)(LongOrder)v, (BigInteger)v)),
        Gen.ULong.Select(static v => ((object)(ULongOrder)v, (BigInteger)v)));

    /// <summary>Int-backed order enum.</summary>
    private enum IntOrder
    {
        /// <summary>Placeholder member.</summary>
        None = 0,
    }

    /// <summary>UInt-backed order enum.</summary>
    private enum UIntOrder : uint
    {
        /// <summary>Placeholder member.</summary>
        None = 0,
    }

    /// <summary>Long-backed order enum.</summary>
    private enum LongOrder : long
    {
        /// <summary>Placeholder member.</summary>
        None = 0,
    }

    /// <summary>ULong-backed order enum.</summary>
    private enum ULongOrder : ulong
    {
        /// <summary>Placeholder member.</summary>
        None = 0,
    }

    /// <summary>Verifies that the int constructor stores any value and leaves <see cref="PluginOrderAttribute.EnumValue"/> unset.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task IntConstructor_AnyOrder_IsStoredWithoutEnumValue() =>
        await Assert.That(static () => Gen.Int.Sample(static order =>
        {
            var attribute = new PluginOrderAttribute(order);
            return attribute.Order == order && attribute.EnumValue is null;
        })).ThrowsNothing();

    /// <summary>Verifies that the default constructor orders at zero for every sample, with no enum value.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task DefaultConstructor_Always_OrdersAtZeroWithoutEnumValue() =>
        await Assert.That(static () => Gen.Const(static () => new PluginOrderAttribute()).Sample(static attribute =>
            attribute.Order == 0 && attribute.EnumValue is null)).ThrowsNothing();

    /// <summary>Verifies that an enum of any underlying type converts to its numeric value, or overflows when it does not fit an int.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task EnumConstructor_AnyUnderlyingType_ConvertsOrOverflows() =>
        await Assert.That(static () => _enumValues.Sample(static pair =>
        {
            var fits = pair.Number >= int.MinValue && pair.Number <= int.MaxValue;
            try
            {
                var attribute = new PluginOrderAttribute(pair.Value);
                return fits && attribute.Order == (int)pair.Number && ReferenceEquals(attribute.EnumValue, pair.Value);
            }
            catch (OverflowException)
            {
                return !fits;
            }
        })).ThrowsNothing();

    /// <summary>Verifies that boxed ints and enums with the same numeric value give the same order.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task EnumConstructor_BoxedIntAndEnumWithSameValue_AgreeOnOrder() =>
        await Assert.That(static () => Gen.Int.Sample(static value =>
        {
            var fromEnum = new PluginOrderAttribute((object)(IntOrder)value);
            var fromBoxedInt = new PluginOrderAttribute((object)value);
            var fromInt = new PluginOrderAttribute(value);
            return fromEnum.Order == value && fromBoxedInt.Order == value && fromInt.Order == value;
        })).ThrowsNothing();

    /// <summary>Verifies that a null enum value orders at zero.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task EnumConstructor_NullValue_OrdersAtZero()
    {
        var attribute = new PluginOrderAttribute((object)null!);

        await Assert.That(attribute.Order).IsEqualTo(0);
        await Assert.That(attribute.EnumValue).IsNull();
    }
}
