// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;

namespace ReactiveUI.Hosting.Extensions.Plugins.SourceGenerators.CodeGeneration;

/// <summary>Writes generated C# source, indenting each line to the current block depth.</summary>
/// <remarks>Generated source is built as text rather than syntax nodes, as the incremental generators cookbook recommends.</remarks>
internal sealed class SourceWriter
{
    /// <summary>The number of spaces per indent level.</summary>
    internal const int IndentWidth = 4;

    /// <summary>Holds the source written so far.</summary>
    private readonly StringBuilder _builder;

    /// <summary>Whether the next text starts a line and so needs indenting first.</summary>
    private bool _atLineStart = true;

    /// <summary>Initializes a new instance of the <see cref="SourceWriter"/> class.</summary>
    /// <param name="capacity">The expected length of the source.</param>
    internal SourceWriter(int capacity) => _builder = new(capacity);

    /// <summary>Gets the current indent level.</summary>
    internal int Level { get; private set; }

    /// <summary>Gets the source written so far.</summary>
    /// <returns>The source text.</returns>
    public override string ToString() => _builder.ToString();

    /// <summary>Writes text, indenting it first when it starts a line.</summary>
    /// <param name="text">The text, which holds no line break.</param>
    /// <returns>This writer.</returns>
    internal SourceWriter Append(string text)
    {
        WriteIndentAtLineStart();
        _ = _builder.Append(text);
        return this;
    }

    /// <summary>Writes an int in invariant form, indenting it first when it starts a line.</summary>
    /// <param name="value">The value.</param>
    /// <returns>This writer.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal SourceWriter Append(int value) => Append(value.ToString(CultureInfo.InvariantCulture));

    /// <summary>Ends the current line.</summary>
    /// <returns>This writer.</returns>
    internal SourceWriter EndLine()
    {
        _ = _builder.Append('\n');
        _atLineStart = true;
        return this;
    }

    /// <summary>Writes a whole line.</summary>
    /// <param name="text">The line's text.</param>
    /// <returns>This writer.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal SourceWriter Line(string text) => Append(text).EndLine();

    /// <summary>Writes an empty line, with no indent.</summary>
    /// <returns>This writer.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal SourceWriter BlankLine() => EndLine();

    /// <summary>Writes an opening brace and indents the lines after it.</summary>
    /// <returns>This writer.</returns>
    internal SourceWriter OpenBlock()
    {
        _ = Line("{");
        Level++;
        return this;
    }

    /// <summary>Outdents and writes a closing brace.</summary>
    /// <returns>This writer.</returns>
    internal SourceWriter CloseBlock()
    {
        Level--;
        return Line("}");
    }

    /// <summary>Writes a one-line XML documentation summary.</summary>
    /// <param name="text">The summary text, already XML-escaped.</param>
    /// <returns>This writer.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal SourceWriter Summary(string text) => Append("/// <summary>").Append(text).Line("</summary>");

    /// <summary>Writes the indent for the current level when the writer is at the start of a line.</summary>
    private void WriteIndentAtLineStart()
    {
        if (!_atLineStart)
        {
            return;
        }

        _ = _builder.Append(' ', Level * IndentWidth);
        _atLineStart = false;
    }
}
