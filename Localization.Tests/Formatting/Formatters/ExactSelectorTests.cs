using System.Globalization;

namespace MASS4.Localization.Tests.Formatting.Formatters;

/// <summary>Exact selectors outrank category branches independently of authored branch order.</summary>
public class ExactSelectorTests
{
    /// <summary>Cardinal, ordinal and offset cases check exact selectors against the original signed value.</summary>
    [Theory]
    [InlineData("{n, plural, one {category} =1 {exact} other {other}}", 1)]
    [InlineData("{n, selectordinal, two {category} =22 {exact} other {other}}", 22)]
    [InlineData("{n, plural, offset:1 other {category} =3 {exact}}", 3)]
    public void ExactSelectorPrecedesCategories(string pattern, int value)
    {
        var formatter = new MessageFormatter();
        var actual = formatter.FormatMessage(pattern, new Dictionary<string, object?> { ["n"] = value },
            CultureInfo.GetCultureInfo("en"));
        Assert.Equal("exact", actual);
    }
}
