using System.Globalization;
using MASS4.Localization.Formatting;

namespace MASS4.Localization.Tests.Formatting.Formatters;

public class DateFormatterTests
{
    static readonly CultureInfo En = CultureInfo.GetCultureInfo("en");

    [Theory]
    [InlineData("en-US", "1994-09-06T15:00:00Z", "9/6/1994")]
    [InlineData("da-DK", "1994-09-06T15:00:00Z", "06.09.1994")]
    public void DateFormatterShort(string locale, string dateStr, string expected)
    {
        var mf = new MessageFormatter();
        var actual = mf.FormatMessage("{value, date}", new
        {
            value = DateTimeOffset.Parse(dateStr)
        }, CultureInfo.GetCultureInfo(locale));

        Assert.Equal(expected, actual);
    }

    [Theory]
    [InlineData("en-US", "1994-09-06T15:00:00Z", "Tuesday, September 6, 1994")]
    [InlineData("da-DK", "1994-09-06T15:00:00Z", "tirsdag den 6. september 1994")]
    public void DateFormatterFull(string locale, string dateStr, string expected)
    {
        var mf = new MessageFormatter();
        var actual = mf.FormatMessage("{value, date, full}", new
        {
            value = DateTimeOffset.Parse(dateStr)
        }, CultureInfo.GetCultureInfo(locale));

        Assert.Equal(expected, actual);
    }

    [Fact]
    public void DateFormatterUnsupportedStyle()
    {
        var mf = new MessageFormatter();
        Assert.Throws<UnsupportedFormatStyleException>(
            () => mf.FormatMessage("{value, date, long}", new
            {
                value = DateTimeOffset.UtcNow
            }));
    }

    [Fact]
    public void DateFormatterCustom()
    {
        var formatter = new CustomValueFormatters
        {
            Date = (culture, value, _, out formatted) =>
            {
                // This is just a test, you probably shouldn't be doing this in real workloads.
                formatted = ((FormattableString)$"{value:MMMM d 'in the year' yyyy}").ToString(culture);
                return true;
            }
        };
        var mf = new MessageFormatter(customValueFormatter: formatter);
        var actual = mf.FormatMessage("{value, date, long}", new
        {
            value = DateTimeOffset.Parse("1994-09-06T15:00:00Z")
        }, En);

        Assert.Equal("September 6 in the year 1994", actual);
    }
}
