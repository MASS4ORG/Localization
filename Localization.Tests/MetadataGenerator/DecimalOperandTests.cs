using System.Globalization;
using MASS4.Localization.Formatting.Formatters;

namespace MASS4.Localization.Tests.MetadataGenerator;

/// <summary>Visible scale and full decimal precision survive the plural operand pipeline.</summary>
public class DecimalOperandTests
{
    /// <summary>Zero-only fractions retain v without parsing an empty trimmed fraction.</summary>
    [Theory]
    [InlineData("0.0", 1, 0)]
    [InlineData("1.00", 2, 0)]
    [InlineData("1.50", 2, 1)]
    [InlineData("2.0", 1, 0)]
    public void FractionsRetainScale(string text, int visible, int trimmed)
    {
        var context = new PluralContext(decimal.Parse(text, CultureInfo.InvariantCulture));
        Assert.Equal(visible, context.V);
        Assert.Equal(trimmed, context.W);
    }

    /// <summary>A fraction wider than Int64 remains exact.</summary>
    [Fact]
    public void LongFractionIsExact()
    {
        var context = new PluralContext(0.1234567890123456789012345678m);
        Assert.Equal(28, context.V);
        Assert.Equal(1234567890123456789012345678m, context.F);
    }

    /// <summary>Large adjacent integers are not collapsed through double conversion.</summary>
    [Fact]
    public void AdjacentLargeIntegersSelectExactly()
    {
        var formatter = new MessageFormatter();
        const string pattern = "{n, plural, =9007199254740993 {exact} other {other}}";
        var culture = CultureInfo.InvariantCulture;
        Assert.Equal("exact", formatter.FormatMessage(pattern,
            new Dictionary<string, object?> { ["n"] = 9007199254740993m }, culture));
        Assert.Equal("other", formatter.FormatMessage(pattern,
            new Dictionary<string, object?> { ["n"] = 9007199254740992m }, culture));
    }
}
