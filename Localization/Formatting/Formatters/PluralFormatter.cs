// MessageFormat for .NET
// - PluralFormatter.cs
// Author: Jeff Hansen <jeff@jeffijoe.com>
// Copyright (C) Jeff Hansen 2014. All rights reserved.

using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text;
using MASS4.Localization.Helpers;

namespace MASS4.Localization.Formatting.Formatters;

/// <summary>
///     Plural Formatter
/// </summary>
public class PluralFormatter : BaseFormatter, IFormatter
{
    /// <summary>
    ///     ICU MessageFormat function name for "default" pluralization, based on cardinal numbers.
    /// </summary>
    internal const string PluralFunction = "plural";

    /// <summary>
    ///     ICU MessageFormat function name for ordinal pluralization.
    /// </summary>
    internal const string OrdinalFunction = "selectordinal";

    /// <summary>
    ///     Delegate type to try to look up a specific plural rule for a given locale.
    /// </summary>
    internal delegate bool TryGetRuleForLocale(string locale, [NotNullWhen(true)] out ContextPluralizer? contextPluralizer);

    #region Constructors and Destructors

    /// <summary>
    ///     Initializes a new instance of the <see cref="PluralFormatter" /> class.
    /// </summary>
    public PluralFormatter()
    {
        CardinalPluralizers = new Dictionary<string, Pluralizer>();
        OrdinalPluralizers = new Dictionary<string, Pluralizer>();
    }

    #endregion

    #region Public Properties

    /// <summary>
    ///     This formatter requires the input variable to exist.
    /// </summary>
    public bool VariableMustExist => true;

    /// <summary>
    ///     Gets the pluralizers dictionary to use for cardinal numbers. Key is the locale.
    /// </summary>
    /// <value>
    ///     The pluralizers.
    /// </value>
    public IDictionary<string, Pluralizer> CardinalPluralizers { get; }

    /// <summary>
    ///     Gets the pluralizers dictionary to use for ordinal numbers. Key is the locale.
    /// </summary>
    /// <value>
    ///     The ordinal pluralizers.
    /// </value>
    public IDictionary<string, Pluralizer> OrdinalPluralizers { get; }

    #endregion

    #region Public Methods and Operators

    /// <summary>
    ///     Determines whether this instance can format a message based on the specified parameters.
    /// </summary>
    /// <param name="request">
    ///     The parameters.
    /// </param>
    /// <returns>
    ///     The <see cref="bool" />.
    /// </returns>
    public bool CanFormat(FormatterRequest request)
    {
        if (request.FormatterName is null)
        {
            return false;
        }

        return request.FormatterName == PluralFunction || request.FormatterName == OrdinalFunction;
    }

    /// <summary>
    ///     Using the specified parameters and arguments, a formatted string shall be returned.
    ///     The <see cref="IMessageFormatter" /> is being provided as well, to enable
    ///     nested formatting. This is only called if <see cref="CanFormat" /> returns true.
    ///     The args will always contain the <see cref="FormatterRequest.Variable" />.
    /// </summary>
    /// <param name="culture">
    ///     The culture being used. It is up to the formatter what they do with this information.
    /// </param>
    /// <param name="request">
    ///     The parameters.
    /// </param>
    /// <param name="args">
    ///     The arguments.
    /// </param>
    /// <param name="value">The value of <see cref="FormatterRequest.Variable"/> from the given args dictionary. Can be null.</param>
    /// <param name="messageFormatter">
    ///     The message formatter.
    /// </param>
    /// <returns>
    ///     The <see cref="string" />.
    /// </returns>
    /// <exception cref="MessageFormatterException">
    ///     If <paramref name="request"/> does not specify a formatter name supported by <see cref="CanFormat(FormatterRequest)"/>.
    /// </exception>
    public string Format(CultureInfo culture,
        FormatterRequest request,
        IReadOnlyDictionary<string, object?> args,
        object? value,
        IMessageFormatter messageFormatter)
    {
        var arguments = ParseArguments(request);
        decimal offset = 0;
        var offsetExtension = arguments.Extensions.FirstOrDefault(x => x.Extension == "offset");
        if (offsetExtension != null)
        {
            offset = MessageNumber.Parse(offsetExtension.Value.Trim().TrimEnd(',')).Value;
        }

        // Get CLDR plural ruleset from request.
        // CanFormat() should have guaranteed this is valid, but we'll be defensive just in case.
        TryGetRuleForLocale cldrPluralLookup;
        IDictionary<string, Pluralizer> customLookup;
        if (request.FormatterName == PluralFunction)
        {
            cldrPluralLookup = PluralRulesMetadata.TryGetCardinalRuleByLocale;
            customLookup = CardinalPluralizers;
        }
        else if (request.FormatterName == OrdinalFunction)
        {
            cldrPluralLookup = PluralRulesMetadata.TryGetOrdinalRuleByLocale;
            customLookup = OrdinalPluralizers;
        }
        else
        {
            throw new MessageFormatterException($"Unsupported plural formatter name: {request.FormatterName}");
        }

        var locale = culture.Name;
        var ctx = CreatePluralContext(value, offset);
        var pluralized = Pluralize(
            locale,
            cldrPluralLookup,
            customLookup,
            arguments,
            ctx,
            offset);
        var result = ReplaceNumberLiterals(pluralized, ctx.Number, culture);
        var formatted = messageFormatter.FormatMessage(result, args, culture);
        return formatted;
    }

    /// <summary>
    ///     Lists the CLDR plural categories of a locale in canonical order (zero, one, two, few, many, other),
    ///     using the same locale fallback as formatting; useful to validate translator tables.
    ///     Custom pluralizers registered on a formatter instance are not reflected.
    /// </summary>
    /// <remarks>
    ///     The compact-exponent operands <c>c</c> and <c>e</c> are fixed at 0, so a category that CLDR selects through
    ///     an exponent, such as <c>many</c> for <c>1c6</c>, is listed but cannot be selected that way; integers and
    ///     decimals select every category their rules reach.
    /// </remarks>
    /// <param name="locale">A BCP 47 locale such as <c>pt-BR</c>; unknown locales fall back to <c>other</c> only.</param>
    /// <param name="type">The rule family to list.</param>
    /// <returns>A read-only list that always ends with <c>other</c>.</returns>
    public static IReadOnlyList<string> PluralCategories(string locale, PluralType type = PluralType.Cardinal)
    {
        ArgumentNullException.ThrowIfNull(locale);
        foreach (var candidate in LocaleHelper.GetInheritanceChain(locale))
        {
            var found = type == PluralType.Ordinal
                ? PluralRulesMetadata.TryOrdinalCategoriesByLocale(candidate, out var categories)
                : PluralRulesMetadata.TryCardinalCategoriesByLocale(candidate, out categories);
            if (found)
            {
                return categories!;
            }
        }

        return [OtherKey];
    }

    #endregion

    #region Methods

    /// <summary>
    ///     Returns the correct plural block.
    /// </summary>
    /// <param name="locale">
    ///     The locale.
    /// </param>
    /// <param name="cldrPluralLookup">
    ///     Delegate to retrieve a <see cref="ContextPluralizer"/> for a given locale.
    /// </param>
    /// <param name="customLookup">
    ///     Dictionary to retrieve a <see cref="Pluralizer"/> for a given locale, to be evaluated
    ///     before resolving against <paramref name="cldrPluralLookup"/>.
    /// </param>
    /// <param name="arguments">
    ///     The parsed arguments string.
    /// </param>
    /// <param name="context">
    ///     The plural context.
    /// </param>
    /// <param name="offset">
    ///     The offset (already applied in context).
    /// </param>
    /// <returns>
    ///     The <see cref="string" />.
    /// </returns>
    /// <exception cref="MessageFormatterException">
    ///     The 'other' option was not found in pattern, or <paramref name="cldrPluralLookup"/> is missing
    ///     both the provided locale and the CLDR root locale.
    /// </exception>
    [SuppressMessage("StyleCop.CSharp.ReadabilityRules", "SA1126:PrefixCallsCorrectly",
        Justification = "Reviewed. Suppression is OK here.")]
    internal string Pluralize(
        string locale,
        TryGetRuleForLocale cldrPluralLookup,
        IDictionary<string, Pluralizer> customLookup,
        ParsedArguments arguments,
        PluralContext context,
        decimal offset)
    {
        var pluralForm = FindPluralForm(locale, cldrPluralLookup, customLookup, context);
        KeyedBlock? other = null;
        KeyedBlock? selected = null;
        foreach (var keyedBlock in arguments.KeyedBlocks)
        {
            if (IsExactMatch(keyedBlock, context.Number + offset))
            {
                return keyedBlock.BlockText;
            }

            RememberKeyword(keyedBlock, pluralForm, ref other, ref selected);
        }

        if (other == null)
        {
            throw new MessageFormatterException("'other' option not found in pattern.");
        }

        return (selected ?? other).BlockText;
    }

    static string FindPluralForm(string locale, TryGetRuleForLocale lookup,
        IDictionary<string, Pluralizer> customLookup, PluralContext context)
    {
        if (customLookup.TryGetValue(locale, out var pluralizer))
        {
            return pluralizer(context.Number);
        }

        foreach (var candidate in LocaleHelper.GetInheritanceChain(locale))
        {
            if (lookup(candidate, out var rule))
            {
                return rule(context);
            }
        }

        throw new MessageFormatterException($"Could not find locale {locale} in specified plural rule lookup");
    }

    static bool IsExactMatch(KeyedBlock block, decimal original) =>
        block.Key.StartsWith('=') && MessageNumber.Parse(block.Key.AsSpan(1)).Value == original;

    static void RememberKeyword(KeyedBlock block, string pluralForm, ref KeyedBlock? other,
        ref KeyedBlock? selected)
    {
        if (block.Key == OtherKey)
        {
            other = block;
        }

        if (block.Key == pluralForm)
        {
            selected ??= block;
        }
    }

    /// <summary>
    ///     Replaces the number literals with the actual number.
    /// </summary>
    /// <param name="pluralized">
    ///     The pluralized.
    /// </param>
    /// <param name="n">
    ///     The n.
    /// </param>
    /// <returns>
    ///     The <see cref="string" />.
    /// </returns>
    internal string ReplaceNumberLiterals(string pluralized, decimal n, CultureInfo? culture = null)
    {
        var sb = StringBuilderPool.Get();

        try
        {
            var braceBalance = 0;
            var insideEscapeSequence = false;
            for (var i = 0; i < pluralized.Length; i++)
            {
                var c = pluralized[i];
                if (c == '\'')
                {
                    CopyQuote(pluralized, sb, ref i, ref insideEscapeSequence);
                    continue;
                }

                if (insideEscapeSequence)
                {
                    sb.Append(c);
                }
                else
                {
                    CopyUnquoted(sb, c, ref braceBalance, n, culture ?? CultureInfo.InvariantCulture);
                }
            }

            return sb.ToString();
        }
        finally
        {
            StringBuilderPool.Return(sb);
        }
    }

    static void CopyQuote(string text, StringBuilder output, ref int index, ref bool escaped)
    {
        output.Append('\'');
        if (index == text.Length - 1)
        {
            escaped = false;
            return;
        }

        var next = text[index + 1];
        if (next == '\'')
        {
            output.Append(next);
            index++;
            return;
        }

        if (escaped)
        {
            escaped = false;
            return;
        }

        if (next is '{' or '}' or '#')
        {
            output.Append(next);
            escaped = true;
            index++;
        }
    }

    static void CopyUnquoted(StringBuilder output, char character, ref int depth, decimal number, CultureInfo culture)
    {
        if (character == '{')
        {
            depth++;
        }
        else if (character == '}')
        {
            depth--;
        }
        else if (character == '#' && depth == 0)
        {
            output.Append(number.ToString("#,##0.###", culture));
            return;
        }

        output.Append(character);
    }

    /// <summary>
    ///     Creates a <see cref="PluralContext"/> for the specified value.
    /// </summary>
    /// <param name="value"></param>
    /// <param name="offset"></param>
    /// <returns></returns>
    static PluralContext CreatePluralContext(object? value, decimal offset)
    {
        var number = MessageNumber.FromValue(value);
        return new PluralContext(offset == 0 ? number : number.Subtract(offset));
    }

    #endregion
}
