using MASS4.Localization.Formatting;
using MASS4.Localization.Formatting.Formatters;
using MASS4.Localization.Parsing;

namespace MASS4.Localization.Tests.MetadataGenerator;

public class GeneratedPluralRulesTests
{
    [Theory]
    [InlineData(0, "днів")]
    [InlineData(1, "день")]
    [InlineData(101, "день")]
    [InlineData(102, "дні")]
    [InlineData(105, "днів")]
    public void UkPluralizerTests(double n, string expected)
    {
        var subject = new PluralFormatter();
        var args = new Dictionary<string, object> { { "test", n } };
        var arguments =
            new ParsedArguments(
                new[]
                {
                    new KeyedBlock("one", "день"),
                    new KeyedBlock("few", "дні"),
                    new KeyedBlock("many", "днів"),
                    new KeyedBlock("other", "дня")
                },
                new FormatterExtension[0]);
        var request = new FormatterRequest(new Literal(1, 1, 1, 1, ""), "test", PluralFormatter.PluralFunction, null);
        var actual = subject.Pluralize("uk", PluralRulesMetadata.TryGetCardinalRuleByLocale, subject.CardinalPluralizers, arguments, new PluralContext(Convert.ToDecimal(args[request.Variable])), 0);
        Assert.Equal(expected, actual);
    }

    [Theory]
    [InlineData(0, "дней")]
    [InlineData(1, "день")]
    [InlineData(101, "день")]
    [InlineData(102, "дня")]
    [InlineData(105, "дней")]
    public void RuPluralizerTests(double n, string expected)
    {
        var subject = new PluralFormatter();
        var args = new Dictionary<string, object> { { "test", n } };
        var arguments =
            new ParsedArguments(
                new[]
                {
                    new KeyedBlock("one", "день"),
                    new KeyedBlock("few", "дня"),
                    new KeyedBlock("many", "дней"),
                    new KeyedBlock("other", "дня")
                },
                new FormatterExtension[0]);
        var request = new FormatterRequest(new Literal(1, 1, 1, 1, ""), "test", PluralFormatter.PluralFunction, null);
        var actual = subject.Pluralize("ru", PluralRulesMetadata.TryGetCardinalRuleByLocale, subject.CardinalPluralizers, arguments, new PluralContext(Convert.ToDecimal(args[request.Variable])), 0);
        Assert.Equal(expected, actual);
    }

    [Theory]
    [InlineData(0, "days")]
    [InlineData(1, "day")]
    [InlineData(101, "days")]
    [InlineData(102, "days")]
    [InlineData(105, "days")]
    public void EnUsCardinalPluralizerTests(double n, string expected)
    {
        var subject = new PluralFormatter();
        var args = new Dictionary<string, object> { { "test", n } };
        var arguments =
            new ParsedArguments(
                new[]
                {
                    // Regression test to ensure 0 does not match 'zero' for English
                    new KeyedBlock("zero", "FAIL"),
                    new KeyedBlock("one", "day"),
                    new KeyedBlock("other", "days")
                },
                new FormatterExtension[0]);
        var request = new FormatterRequest(new Literal(1, 1, 1, 1, ""), "test", PluralFormatter.PluralFunction, null);
        var actual = subject.Pluralize("en_US", PluralRulesMetadata.TryGetCardinalRuleByLocale, subject.CardinalPluralizers, arguments, new PluralContext(Convert.ToDecimal(args[request.Variable])), 0);
        Assert.Equal(expected, actual);
    }

    [Theory]
    [InlineData(0, "0th")]
    [InlineData(1, "1st")]
    [InlineData(2, "2nd")]
    [InlineData(3, "3rd")]
    [InlineData(4, "4th")]
    [InlineData(9, "9th")]
    [InlineData(11, "11th")]
    [InlineData(21, "21st")]
    public void EnUsOrdinalPluralizerTests(double n, string expected)
    {
        var subject = new PluralFormatter();
        var args = new Dictionary<string, object> { { "test", n } };
        var arguments =
            new ParsedArguments(
                new[]
                {
                    new KeyedBlock("one", "#st"),
                    new KeyedBlock("two", "#nd"),
                    new KeyedBlock("few", "#rd"),
                    new KeyedBlock("other", "#th"),
                },
                new FormatterExtension[0]);
        var request = new FormatterRequest(new Literal(1, 1, 1, 1, ""), "test", PluralFormatter.OrdinalFunction, null);
        var pluralized = subject.Pluralize("en-US", PluralRulesMetadata.TryGetOrdinalRuleByLocale, subject.OrdinalPluralizers, arguments, new PluralContext(Convert.ToDecimal(args[request.Variable])), 0);
        var actual = subject.ReplaceNumberLiterals(pluralized, (decimal)n);
        Assert.Equal(expected, actual);
    }

    [Fact]
    public void RootLocaleMatchesRules()
    {
        Assert.True(PluralRulesMetadata.TryGetCardinalRuleByLocale(PluralRulesMetadata.RootLocale, out _));
        Assert.True(PluralRulesMetadata.TryGetOrdinalRuleByLocale(PluralRulesMetadata.RootLocale, out _));
    }

    /// <summary>
    ///     Tests to confirm that separators normalize properly in the data,
    ///     and that language lookups are case insensitive.
    /// </summary>
    [Fact]
    public void FallbackPluralizerTests()
    {
        Assert.True(PluralRulesMetadata.TryGetCardinalRuleByLocale("kok_Latn", out _));
        Assert.True(PluralRulesMetadata.TryGetCardinalRuleByLocale("pt-PT", out _));
        Assert.True(PluralRulesMetadata.TryGetCardinalRuleByLocale("pt-pt", out _));
        Assert.True(PluralRulesMetadata.TryGetCardinalRuleByLocale("PT_PT", out _));
        Assert.True(PluralRulesMetadata.TryGetCardinalRuleByLocale("pT", out _));

        Assert.True(PluralRulesMetadata.TryGetOrdinalRuleByLocale("kok_Latn", out _));
        Assert.False(PluralRulesMetadata.TryGetOrdinalRuleByLocale("pt-PT", out _));
    }
}
