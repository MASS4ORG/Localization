using System.Globalization;
using MASS4.Localization.Formatting;

namespace MASS4.Localization.Tests.Formatting.Formatters;

public class NumberFormatterTests
{
    static readonly CultureInfo En = CultureInfo.GetCultureInfo("en");

    [Theory]
    [InlineData(69, "69")]
    [InlineData(69.420, "69.42")]
    [InlineData(123_456.789, "123,456.789")]
    [InlineData(1234567.1234567, "1,234,567.123")]
    public void NumberFormatterDefault(decimal number, string expected)
    {
        var mf = new MessageFormatter();
        // NOTE: The whitespace at the end is on purpose to cover whitespace tolerance in parsing.
        var actual = mf.FormatMessage("{value, number }", new
        {
            value = number
        }, En);

        Assert.Equal(expected, actual);
    }

    [Theory]
    [InlineData(69, "69.0000")]
    [InlineData(69.420, "69.4200")]
    public void NumberFormatterDecimalCustomFormat(decimal number, string expected)
    {
        var formatters = new CustomValueFormatters
        {
            Number = (culture, value, style, out formatted) =>
            {
                formatted = string.Format(culture, $"{{0:{style}}}", value);
                return true;
            }
        };
        var mf = new MessageFormatter(customValueFormatter: formatters);

        var actual = mf.FormatMessage("{value, number, 0.0000}", new
        {
            value = number
        }, En);

        Assert.Equal(expected, actual);
    }

    [Theory]
    [InlineData(0.2, "20%")]
    [InlineData(1.2, "120%")]
    [InlineData(1234567.1234567, "123,456,712%")]
    public void NumberFormatterPercent(decimal number, string expected)
    {
        var mf = new MessageFormatter();

        // NOTE: The inconsistent whitespace in the pattern is to cover whitespace tolerance in parsing.
        var actual = mf.FormatMessage("{value, number,percent}", new
        {
            value = number
        }, En);

        Assert.Equal(expected, actual);
    }

    [Theory]
    [InlineData(0.2, "0")]
    [InlineData(1.2, "1")]
    [InlineData(2.7, "3")]
    [InlineData("2.7", "3")]
    [InlineData("a string", "a string")]
    [InlineData(true, "True")]
    public void NumberFormatterInteger(object? value, string expected)
    {
        var mf = new MessageFormatter();
        var actual = mf.FormatMessage("{value, number, integer}", new
        {
            value
        }, En);

        Assert.Equal(expected, actual);
    }

    [Theory]
    [InlineData("en-US", 20, "$20.00")]
    [InlineData("en-US", 99.99, "$99.99")]
    [InlineData("da-DK", 99.99, "99,99 kr.")]
    public void NumberFormatterCurrency(string locale, decimal number, string expected)
    {
        var mf = new MessageFormatter();

        // NOTE: The inconsistent whitespace in the pattern is to cover whitespace tolerance in parsing.
        var actual = mf.FormatMessage("{value, number, currency }", new
        {
            value = number
        }, CultureInfo.GetCultureInfo(locale));

        Assert.Equal(expected, actual);
    }

    [Fact]
    public void NumberFormatterThrowsIfStyleIsNotSupported()
    {
        const decimal number = 12.34m;
        var mf = new MessageFormatter();
        var ex = Assert.Throws<UnsupportedFormatStyleException>(() =>
            mf.FormatMessage($"{{value, number, wow}}",
                new
                {
                    value = number
                }, En));
        Assert.Equal("value", ex.Variable);
        Assert.Equal("number", ex.Format);
        Assert.Equal("wow", ex.Style);
    }

    [Fact]
    public void NumberFormatterBadInputFallsBackToRegularFormat()
    {
        var mf = new MessageFormatter();

        {
            var actual = mf.FormatMessage($"{{value, number, currency}}", new
            {
                value = "a lot of money"
            }, En);

            Assert.Equal("a lot of money", actual);
        }

        {
            var actual = mf.FormatMessage($"{{value, number, integer}}", new
            {
                value = "a lot of money"
            }, En);

            Assert.Equal("a lot of money", actual);
        }

        {
            var actual = mf.FormatMessage($"{{value, number, integer}}", new
            {
                value = true
            }, En);

            Assert.Equal("True", actual);
        }
    }
}
