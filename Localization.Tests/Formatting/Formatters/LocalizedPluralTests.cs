using System.Globalization;

namespace MASS4.Localization.Tests.Formatting.Formatters;

/// <summary>Plural number rendering follows the message locale, independently of thread culture.</summary>
public class LocalizedPluralTests
{
    /// <summary>Grouping, decimal separators and visible-zero rendering use the selected message's locale.</summary>
    [Theory]
    [InlineData("en", "1234", "1,234 files")]
    [InlineData("pl", "1.5", "1,5 files")]
    [InlineData("pt-BR", "1234.5", "1.234,5 files")]
    [InlineData("en", "1.00", "1 files")]
    public void HashUsesMessageLocale(string locale, string value, string expected)
    {
        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("ja-JP");
            var formatter = new MessageFormatter();
            var actual = formatter.FormatMessage("{n, plural, other {# files}}",
                new Dictionary<string, object?> { ["n"] = MessageNumber.Parse(value) },
                CultureInfo.GetCultureInfo(locale));
            Assert.Equal(expected, actual);
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    /// <summary>Nested select arguments retain literal pound signs while the surrounding plural substitutes.</summary>
    [Fact]
    public void NestedSelectHashRemainsLiteral()
    {
        var formatter = new MessageFormatter();
        var actual = formatter.FormatMessage("{n, plural, other {# {g, select, other {#}}}}",
            new Dictionary<string, object?> { ["n"] = 1234, ["g"] = "other" },
            CultureInfo.GetCultureInfo("en"));
        Assert.Equal("1,234 #", actual);
    }

    /// <summary>English ICU short dates use a two-digit year rather than the host's general short date.</summary>
    [Fact]
    public void EnglishShortDateUsesIcuStyle()
    {
        var formatter = new MessageFormatter();
        var actual = formatter.FormatMessage("Saved {d, date, short}",
            new Dictionary<string, object?> { ["d"] = new DateTime(2026, 10, 30) },
            CultureInfo.GetCultureInfo("en"));
        Assert.Equal("Saved 10/30/26", actual);
    }
}
