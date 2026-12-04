// MessageFormat for .NET
// - PluralFormatterTests.cs
//
// Author: Jeff Hansen <jeff@jeffijoe.com>
// Copyright (C) Jeff Hansen 2015. All rights reserved.

using MASS4.Localization.Formatting;
using MASS4.Localization.Formatting.Formatters;
using MASS4.Localization.Parsing;

namespace MASS4.Localization.Tests.Formatting.Formatters;

/// <summary>
/// The plural formatter tests.
/// </summary>
public class PluralFormatterTests
{
    #region Public Methods and Operators

    /// <summary>
    /// The pluralize.
    /// </summary>
    /// <param name="n">
    /// The n.
    /// </param>
    /// <param name="expected">
    /// The expected.
    /// </param>
    [Theory]
    [InlineData(0, "nothing")]
    [InlineData(1, "just one")]
    [InlineData(1337, "wow")]
    public void Pluralize(double n, string expected)
    {
        var subject = new PluralFormatter();
        var args = new Dictionary<string, object> { { "test", n } };
        var arguments =
            new ParsedArguments(
                new[]
                {
                    new KeyedBlock("=0", "nothing"),
                    new KeyedBlock("one", "just one"),
                    new KeyedBlock("other", "wow")
                },
                Array.Empty<FormatterExtension>());
        var request = new FormatterRequest(new Literal(1, 1, 1, 1, ""), "test", "plural", null);
        var actual = subject.Pluralize("en", PluralRulesMetadata.TryGetCardinalRuleByLocale, subject.CardinalPluralizers, arguments, new PluralContext(Convert.ToDecimal(args[request.Variable])), 0);
        Assert.Equal(expected, actual);
    }

    /// <summary>
    /// The pluralize_defaults_to_en_locale_when_specified_locale_is_not_found
    /// </summary>
    [Fact]
    public void PluralizeDefaultsToRootLocaleWhenSpecifiedLocaleIsNotFound()
    {
        var subject = new PluralFormatter();
        var args = new Dictionary<string, object> { { "test", 1 } };
        var arguments =
            new ParsedArguments(
                new[]
                {
                    new KeyedBlock("=0", "nothing"),
                    new KeyedBlock("one", "just one"),
                    new KeyedBlock("other", "wow") // Root locale should resolve "1" to "other"
                },
                Array.Empty<FormatterExtension>());
        var request = new FormatterRequest(new Literal(1, 1, 1, 1, ""), "test", "plural", null);
        var actual = subject.Pluralize("unknown", PluralRulesMetadata.TryGetCardinalRuleByLocale, subject.CardinalPluralizers, arguments, new PluralContext(Convert.ToDecimal(args[request.Variable])), 0);
        Assert.Equal("wow", actual);
    }

    /// <summary>
    /// The pluralize_defaults_to_en_locale_when_specified_locale_is_not_found
    /// </summary>
    [Fact]
    public void PluralizeThrowsWhenMissingOtherBlock()
    {
        var subject = new PluralFormatter();
        var args = new Dictionary<string, object> { { "test", 5 } };
        var arguments =
            new ParsedArguments(
                new[]
                {
                    new KeyedBlock("=0", "nothing"),
                    new KeyedBlock("one", "just one")
                },
                Array.Empty<FormatterExtension>());
        var request = new FormatterRequest(new Literal(1, 1, 1, 1, ""), "test", "plural", null);
        Assert.Throws<MessageFormatterException>(() => subject.Pluralize(PluralRulesMetadata.RootLocale, PluralRulesMetadata.TryGetCardinalRuleByLocale, subject.CardinalPluralizers, arguments, new PluralContext(Convert.ToDecimal(args[request.Variable])), 0));
    }

    /// <summary>
    /// The replace number literals.
    /// </summary>
    /// <param name="input">
    /// The input.
    /// </param>
    /// <param name="expected">
    /// The expected.
    /// </param>
    [Theory]
    [InlineData(@"Number '#1' has # results", "Number '#1' has 1337 results")]
    [InlineData(@"Number '#'1 has # results", "Number '#'1 has 1337 results")]
    [InlineData(@"Number '#'# has # results", "Number '#'1337 has 1337 results")]
    [InlineData(@"Number '''#'''# has # results", "Number '''#'''1337 has 1337 results")]
    [InlineData(@"# results", "1337 results")]
    public void ReplaceNumberLiterals(string input, string expected)
    {
        var subject = new PluralFormatter();
        var actual = subject.ReplaceNumberLiterals(input, 1337);
        Assert.Equal(expected.Replace("1337", "1,337", StringComparison.Ordinal), actual);
    }

    #endregion
}
