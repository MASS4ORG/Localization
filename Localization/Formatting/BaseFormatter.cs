// MessageFormat for .NET
// - BaseFormatter.cs
// Author: Jeff Hansen <jeff@jeffijoe.com>
// Copyright (C) Jeff Hansen 2014. All rights reserved.

using System.Text;
using MASS4.Localization.Parsing;

namespace MASS4.Localization.Formatting;

/// <summary>
///     Base formatter with helpers for extracting data from the formatter request.
/// </summary>
public abstract class BaseFormatter
{
    #region Constants

    /// <summary>
    ///     The other.
    /// </summary>
    protected const string OtherKey = "other";

    #endregion

    #region Methods

    /// <summary>
    ///     Parses the arguments.
    /// </summary>
    /// <param name="request">
    ///     The request.
    /// </param>
    /// <returns>
    ///     The <see cref="ParsedArguments" />.
    /// </returns>
    protected internal ParsedArguments ParseArguments(FormatterRequest request)
    {
        var extensions = ParseExtensions(request, out var index);
        var keyedBlocks = ParseKeyedBlocks(request, index);
        return new ParsedArguments(keyedBlocks, extensions);
    }

    /// <summary>
    ///     Parses the extensions.
    /// </summary>
    /// <param name="request">The request.</param>
    /// <param name="index">The index.</param>
    /// <returns>The formatter extensions.</returns>
    protected internal IEnumerable<FormatterExtension> ParseExtensions(FormatterRequest request, out int index)
    {
        var result = new List<FormatterExtension>();
        if (request.FormatterArguments == null)
        {
            index = -1;
            return [];
        }

        var length = request.FormatterArguments.Length;
        index = 0;
        const char colon = ':';
        const char openBrace = '{';
        var foundExtension = false;

        var extension = StringBuilderPool.Get();
        var value = StringBuilderPool.Get();
        try
        {
            for (var i = 0; i < length; i++)
            {
                var c = request.FormatterArguments[i];

                // Whitespace is tolerated at the beginning.
                var isWhiteSpace = char.IsWhiteSpace(c);
                if (isWhiteSpace)
                {
                    if (HandleExtensionWhitespace(result, extension, value, ref index, ref foundExtension, i))
                    {
                        continue;
                    }

                    break;
                }

                if (c == colon)
                {
                    foundExtension = true;
                    continue;
                }

                if (foundExtension)
                {
                    value.Append(c);
                    continue;
                }

                if (c == openBrace)
                {
                    // It's not an extension.
                    break;
                }

                extension.Append(c);
            }

            return result;
        }
        finally
        {
            StringBuilderPool.Return(extension);
            StringBuilderPool.Return(value);
        }
    }

    static bool HandleExtensionWhitespace(List<FormatterExtension> result, StringBuilder extension,
        StringBuilder value, ref int index, ref bool foundExtension, int currentIndex)
    {
        if (value.Length > 0)
        {
            foundExtension = false;
            result.Add(new FormatterExtension(extension.ToString(), value.ToString()));
            extension.Clear();
            value.Clear();
            index = currentIndex;
            return true;
        }

        return extension.Length == 0;
    }

    /// <summary>
    ///     Parses the keyed blocks.
    /// </summary>
    /// <param name="request">
    ///     The request.
    /// </param>
    /// <param name="startIndex">
    ///     The start index.
    /// </param>
    /// <returns>
    ///     The keyed blocks.
    /// </returns>
    protected internal IEnumerable<KeyedBlock> ParseKeyedBlocks(FormatterRequest request, int startIndex)
    {
        var result = new List<KeyedBlock>();
        var braceBalance = 0;
        var foundWhitespaceAfterKey = false;
        var insideEscapeSequence = false;
        if (request.FormatterArguments == null)
        {
            return [];
        }

        var key = StringBuilderPool.Get();
        var block = StringBuilderPool.Get();

        try
        {
            for (var i = startIndex; i < request.FormatterArguments.Length; i++)
            {
                var c = request.FormatterArguments[i];
                if (c == '\'')
                {
                    HandleEscape(request.FormatterArguments, i, block, braceBalance, ref insideEscapeSequence,
                        out var consumedNextCharacter);
                    if (consumedNextCharacter)
                    {
                        i++;
                    }

                    continue;
                }

                ProcessCharacter(request.FormatterArguments, c, key, block, result, ref braceBalance,
                    insideEscapeSequence, ref foundWhitespaceAfterKey);
            }

            if (insideEscapeSequence)
            {
                throw new MalformedLiteralException(
                    "There is an unclosed escape sequence.",
                    0,
                    0,
                    request.FormatterArguments);
            }

            if (braceBalance > 0)
            {
                throw new MalformedLiteralException(
                    "There are more open braces than there are close braces.",
                    0,
                    0,
                    request.FormatterArguments);
            }

            return result;
        }
        finally
        {
            StringBuilderPool.Return(key);
            StringBuilderPool.Return(block);
        }
    }

    static void HandleEscape(string arguments, int index, StringBuilder block, int braceBalance,
        ref bool insideEscapeSequence, out bool consumedNextCharacter)
    {
        const char escape = '\'';
        consumedNextCharacter = false;
        EnsureInsideBlock(arguments, braceBalance);

        if (index == arguments.Length - 1)
        {
            HandleTrailingEscape(block, ref insideEscapeSequence);
            return;
        }

        var next = arguments[index + 1];
        if (next == escape)
        {
            block.Append(escape);
            block.Append(escape);
            consumedNextCharacter = true;
        }
        else if (insideEscapeSequence)
        {
            block.Append(escape);
            insideEscapeSequence = false;
        }
        else if (next is '{' or '}' or '#')
        {
            block.Append(escape);
            block.Append(next);
            insideEscapeSequence = true;
            consumedNextCharacter = true;
        }
        else
        {
            block.Append(escape);
        }
    }

    static void EnsureInsideBlock(string arguments, int braceBalance)
    {
        if (braceBalance == 0)
        {
            throw new MalformedLiteralException("Expected a key, but found start of a escape sequence.",
                0, 0, arguments);
        }
    }

    static void ProcessCharacter(string arguments, char character, StringBuilder key, StringBuilder block,
        List<KeyedBlock> result, ref int braceBalance, bool insideEscapeSequence,
        ref bool foundWhitespaceAfterKey)
    {
        if (insideEscapeSequence)
        {
            block.Append(character);
            return;
        }

        if (character == '{')
        {
            OpenBlock(arguments, key, block, ref braceBalance);
            return;
        }

        if (character == '}' && CloseBlock(arguments, key, block, result, ref braceBalance,
                ref foundWhitespaceAfterKey))
        {
            return;
        }

        if (braceBalance > 0)
        {
            block.Append(character);
        }
        else if (!char.IsWhiteSpace(character))
        {
            AppendKeyCharacter(arguments, key, character, foundWhitespaceAfterKey);
        }
        else if (key.Length > 0)
        {
            foundWhitespaceAfterKey = true;
        }
    }

    static void HandleTrailingEscape(StringBuilder block, ref bool insideEscapeSequence)
    {
        if (!insideEscapeSequence)
        {
            block.Append('\'');
        }

        insideEscapeSequence = false;
    }

    static void OpenBlock(string arguments, StringBuilder key, StringBuilder block, ref int braceBalance)
    {
        if (key.Length == 0)
        {
            throw new MalformedLiteralException("Expected a key, but found start of a new block.", 0, 0, arguments);
        }

        if (++braceBalance > 1)
        {
            block.Append('{');
        }
    }

    static bool CloseBlock(string arguments, StringBuilder key, StringBuilder block, List<KeyedBlock> result,
        ref int braceBalance, ref bool foundWhitespaceAfterKey)
    {
        if (key.Length == 0)
        {
            throw new MalformedLiteralException("Expected a key, but found end of a block.", 0, 0, arguments);
        }

        if (braceBalance == 0)
        {
            throw new MalformedLiteralException(
                "Found end of a block, but no block has been started, or the block has already been closed. " +
                "This could indicate an unescaped brace somewhere.", 0, 0, arguments);
        }

        if (--braceBalance != 0)
        {
            return false;
        }

        result.Add(new KeyedBlock(key.ToString(), block.ToString()));
        block.Clear();
        key.Clear();
        foundWhitespaceAfterKey = false;
        return true;
    }

    static void AppendKeyCharacter(string arguments, StringBuilder key, char character, bool foundWhitespaceAfterKey)
    {
        if (foundWhitespaceAfterKey)
        {
            throw new MalformedLiteralException(
                "Any whitespace after a key should be followed by the beginning of a block.", 0, 0, arguments);
        }

        key.Append(character);
    }

    #endregion
}
