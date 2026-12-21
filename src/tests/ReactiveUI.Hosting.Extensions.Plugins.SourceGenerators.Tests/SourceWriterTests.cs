// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;

namespace ReactiveUI.Hosting.Extensions.Plugins.SourceGenerators.Tests;

/// <summary>Tests for <see cref="SourceWriter"/>, which writes the generated sources.</summary>
public class SourceWriterTests
{
    /// <summary>The starting capacity of every writer under test.</summary>
    private const int Capacity = 16;

    /// <summary>A negative number, whose minus sign some cultures write differently.</summary>
    private const int NegativeNumber = -1234;

    /// <summary>Verifies that blocks indent their lines by four spaces a level, blank lines stay empty, and text joins on one line.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Write_NestedBlocks_IndentsEachLevel()
    {
        var writer = new SourceWriter(Capacity)
            .Line("namespace A")
            .OpenBlock()
            .Summary("Text.")
            .Append("class ").Append("B").EndLine()
            .OpenBlock()
            .BlankLine()
            .Line("int C;")
            .CloseBlock()
            .CloseBlock();

        await Assert.That(writer.Level).IsEqualTo(0);
        await Assert.That(writer.ToString()).IsEqualTo("namespace A\n{\n    /// <summary>Text.</summary>\n    class B\n    {\n\n        int C;\n    }\n}\n");
    }

    /// <summary>Verifies that numbers are written the same in every culture.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Append_Number_IgnoresCurrentCulture()
    {
        var previous = CultureInfo.CurrentCulture;
        try
        {
            // This culture writes the minus sign as U+2212.
            CultureInfo.CurrentCulture = new("sv-SE");

            await Assert.That(new SourceWriter(Capacity).Append(NegativeNumber).ToString()).IsEqualTo("-1234");
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }
}
