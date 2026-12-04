// MessageFormat for .NET
// - LiteralParser.cs
// Author: Jeff Hansen <jeff@jeffijoe.com>
// Copyright (C) Jeff Hansen 2014. All rights reserved.

using System.Collections;
using System.Text;

namespace MASS4.Localization.Parsing;

/// <summary>
///     Parser for extracting brace matches from a string builder.
/// </summary>
public class LiteralParser : ILiteralParser
{
    #region Public Methods and Operators

    /// <summary>
    ///     Finds the brace matches.
    /// </summary>
    /// <param name="sb">
    ///     The sb.
    /// </param>
    /// <returns>
    ///     The <see cref="IEnumerable" />.
    /// </returns>
    public IEnumerable<Literal> ParseLiterals(StringBuilder sb)
    {
        var result = new List<Literal>();
        var braces = new BraceMatch { Line = 1 };
        var lineNumber = 1;
        var columnNumber = 0;
        var insideEscapeSequence = false;
        var currentEscapeSequenceLineNumber = 0;
        var currentEscapeSequenceColumnNumber = 0;
        var matchTextBuf = StringBuilderPool.Get();
        try
        {
            for (var i = 0; i < sb.Length; i++)
            {
                var c = sb[i];

                if (c == '\r')
                {
                    continue;
                }

                if (c == '\n')
                {
                    lineNumber++;
                    columnNumber = 0;
                }
                else
                {
                    columnNumber++;
                }

                if (c == '\'')
                {
                    HandleEscape(sb, ref i, matchTextBuf, ref insideEscapeSequence,
                        ref currentEscapeSequenceLineNumber, ref currentEscapeSequenceColumnNumber,
                        lineNumber, columnNumber);
                    continue;
                }

                ProcessCharacter(c, i, lineNumber, columnNumber, insideEscapeSequence, ref braces, matchTextBuf, result);
            }

            if (insideEscapeSequence)
            {
                throw new MalformedLiteralException(
                    "There is an unclosed escape sequence.",
                    currentEscapeSequenceLineNumber,
                    currentEscapeSequenceColumnNumber,
                    matchTextBuf.ToString());
            }

            if (braces.Depth != 0)
            {
                throw new UnbalancedBracesException(braces.OpenCount, braces.CloseCount);
            }

            return result;
        }
        finally
        {
            StringBuilderPool.Return(matchTextBuf);
        }
    }

    static void HandleEscape(StringBuilder source, ref int index, StringBuilder match, ref bool insideEscape,
        ref int escapeLine, ref int escapeColumn, int line, int column)
    {
        const char escape = '\'';
        if (index == source.Length - 1)
        {
            if (!insideEscape)
            {
                match.Append(escape);
            }

            insideEscape = false;
            return;
        }

        match.Append(escape);
        var next = source[index + 1];
        if (next == escape)
        {
            match.Append(escape);
            index++;
        }
        else if (insideEscape)
        {
            insideEscape = false;
        }
        else if (next is '{' or '}' or '#')
        {
            match.Append(next);
            insideEscape = true;
            escapeLine = line;
            escapeColumn = column;
            index++;
        }
    }

    static void OpenBrace(int index, int line, int column, ref BraceMatch braces, StringBuilder match)
    {
        braces.OpenCount++;
        if (braces.Depth == 1)
        {
            braces.Start = index;
            braces.Column = column;
            braces.Line = line;
            match.Clear();
        }
    }

    static void CloseBrace(int index, ref BraceMatch braces, StringBuilder match, List<Literal> result)
    {
        braces.CloseCount++;
        if (braces.Depth > 0)
        {
            match.Append('}');
        }

        if (braces.Depth != 0)
        {
            return;
        }

        result.Add(new Literal(braces.Start, index, braces.Line, braces.Column, match.ToString()));
        match.Clear();
        braces.Start = 0;
    }

    static void ProcessCharacter(char character, int index, int line, int column, bool insideEscapeSequence,
        ref BraceMatch braces, StringBuilder match, List<Literal> result)
    {
        if (insideEscapeSequence)
        {
            match.Append(character);
            return;
        }

        if (character == '{')
        {
            OpenBrace(index, line, column, ref braces, match);
        }

        if (character == '}')
        {
            CloseBrace(index, ref braces, match, result);
        }
        else if (index > braces.Start && braces.Depth > 0)
        {
            match.Append(character);
        }
    }

    struct BraceMatch
    {
        internal int OpenCount;
        internal int CloseCount;
        internal int Start;
        internal int Line;
        internal int Column;

        internal readonly int Depth => OpenCount - CloseCount;
    }

    #endregion
}
