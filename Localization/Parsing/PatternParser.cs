// MessageFormat for .NET
// - PatternParser.cs
// Author: Jeff Hansen <jeff@jeffijoe.com>
// Copyright (C) Jeff Hansen 2014. All rights reserved.

#if NET5_0_OR_GREATER
#endif
using System.Text;
using MASS4.Localization.Formatting;
using MASS4.Localization.Helpers;

namespace MASS4.Localization.Parsing;

/// <summary>
///     Parser for extracting formatter patterns.
/// </summary>
public class PatternParser : IPatternParser
{
    #region Fields

    /// <summary>
    ///     The _literal parser.
    /// </summary>
    readonly ILiteralParser _literalParser;

    #endregion

    #region Constructors and Destructors

    /// <summary>
    ///     Initializes a new instance of the <see cref="PatternParser" /> class.
    /// </summary>
    public PatternParser() : this(new LiteralParser())
    {
    }

    /// <summary>
    ///     Initializes a new instance of the <see cref="PatternParser" /> class.
    /// </summary>
    /// <param name="literalParser">
    ///     The literal parser.
    /// </param>
    public PatternParser(ILiteralParser literalParser)
    {
        _literalParser = literalParser;
    }

    #endregion

    #region Public Methods and Operators

    /// <summary>
    ///     Parses the specified source.
    /// </summary>
    /// <param name="source">
    ///     The source.
    /// </param>
    /// <returns>
    ///     The <see cref="IFormatterRequestCollection" />.
    /// </returns>
    public IFormatterRequestCollection Parse(StringBuilder source)
    {
        var literals = _literalParser.ParseLiterals(source).ToArray();
        if (literals.Length == 0)
        {
            return new FormatterRequestCollection();
        }

        var result = new FormatterRequestCollection();
        foreach (var literal in literals)
        {
            // The first token to follow an opening brace will be the variable name.
            var variableName = ReadLiteralSection(literal, 0, false, out var lastIndex)!;

            // The next (if any), is the formatter to use. Null is allowed.
            string? formatterKey = null;

            // The rest of the string is what we pass into the formatter. Can be null.
            string? formatterArgs = null;
            if (variableName.Length != literal.InnerText.Length)
            {
                formatterKey = ReadLiteralSection(literal, lastIndex + 1, true, out lastIndex);
                if (formatterKey != null)
                {
#if NET5_0_OR_GREATER
                    formatterArgs =
                        literal.InnerText.AsSpan(lastIndex + 1, literal.InnerText.Length - lastIndex - 1).Trim()
                            .ToString();
#else
                    formatterArgs =
                        literal.InnerText.Substring(lastIndex + 1, literal.InnerText.Length - lastIndex - 1).Trim();
#endif
                }
            }

            result.Add(new FormatterRequest(literal, variableName, formatterKey, formatterArgs));
        }

        return result;
    }

    #endregion

    #region Methods

    /// <summary>
    ///     Gets the key from the literal.
    /// </summary>
    /// <param name="literal">
    ///     The literal.
    /// </param>
    /// <param name="offset">
    ///     The offset.
    /// </param>
    /// <param name="allowEmptyResult">
    ///     if set to <c>true</c>, allows an empty result, in which case the return value is
    ///     <c>null</c>
    /// </param>
    /// <param name="lastIndex">
    ///     The last index.
    /// </param>
    /// <returns>
    ///     The <see cref="string" />.
    /// </returns>
    /// <exception cref="MalformedLiteralException">
    ///     Parsing the variable key yielded an empty string.
    /// </exception>
    internal static string? ReadLiteralSection(Literal literal, int offset, bool allowEmptyResult,
        out int lastIndex)
    {
        var innerText = literal.InnerText;
        var column = literal.SourceColumnNumber;
        var foundWhitespace = false;
        lastIndex = 0;
        var sb = StringBuilderPool.Get();
        try
        {
            for (var i = offset; i < innerText.Length; i++)
            {
                var c = innerText[i];
                column++;
                lastIndex = i;
                if (c == ',')
                {
                    break;
                }

                AppendLiteralCharacter(literal, innerText, c, column, sb, ref foundWhitespace);
            }

            return ValidateLiteralSection(literal, allowEmptyResult, column, foundWhitespace, sb);
        }
        finally
        {
            StringBuilderPool.Return(sb);
        }
    }

    static void AppendLiteralCharacter(Literal literal, string innerText, char character, int column,
        StringBuilder destination, ref bool foundWhitespace)
    {
        if (char.IsWhiteSpace(character))
        {
            foundWhitespace = true;
        }
        else if (!character.IsAlphaNumeric())
        {
            throw new MalformedLiteralException($"Invalid literal character '{character}'.",
                literal.SourceLineNumber, column, innerText);
        }

        destination.Append(character);
    }

    static string? ValidateLiteralSection(Literal literal, bool allowEmptyResult, int column, bool foundWhitespace,
        StringBuilder section)
    {
        if (section.Length == 0)
        {
            if (allowEmptyResult)
            {
                return null;
            }

            throw new MalformedLiteralException("Parsing the literal yielded an empty string.",
                literal.SourceLineNumber, column);
        }

        if (!foundWhitespace)
        {
            return section.ToString();
        }

        var trimmed = section.TrimWhitespace();
        if (trimmed.Length == 0)
        {
            if (allowEmptyResult)
            {
                return null;
            }

            throw new MalformedLiteralException("Parsing the literal yielded a string that was pure whitespace.",
                literal.SourceLineNumber, column);
        }

        if (trimmed.ContainsWhitespace())
        {
            throw new MalformedLiteralException("Parsed literal must not contain whitespace.", 0, 0,
                trimmed.ToString());
        }

        return section.ToString();
    }

    #endregion
}
