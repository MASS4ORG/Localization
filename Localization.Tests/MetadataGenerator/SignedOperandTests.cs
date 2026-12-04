using System.Globalization;
using MASS4.Localization.Formatting.Formatters;

namespace MASS4.Localization.Tests.MetadataGenerator;

/// <summary>CLDR selects using absolute operands while retaining the signed number for rendering.</summary>
public class SignedOperandTests
{
    /// <summary>Signed integers have nonnegative operands, including the minimum Int32.</summary>
    [Theory]
    [InlineData(-1, 1L)]
    [InlineData(-2, 2L)]
    [InlineData(int.MinValue, 2147483648L)]
    public void IntegerOperandsUseMagnitude(int value, long magnitude)
    {
        var context = new PluralContext(value);
        Assert.Equal(magnitude, context.I);
        Assert.Equal(magnitude, context.N);
        Assert.Equal(value, context.Number);
    }

    /// <summary>A fractional argument's integer operand is also unsigned.</summary>
    [Fact]
    public void FractionalIntegerOperandUsesMagnitude()
    {
        var context = new PluralContext(-1.5m);
        Assert.Equal(1, context.I);
        Assert.Equal(-1.5m, context.Number);
    }

    /// <summary>Negative one follows English one rules without losing its rendering sign.</summary>
    [Fact]
    public void NegativeOneSelectsOne()
    {
        var formatter = new MessageFormatter();
        var output = formatter.FormatMessage("{n, plural, one {# file} other {# files}}",
            new Dictionary<string, object?> { ["n"] = -1 }, CultureInfo.GetCultureInfo("en"));
        Assert.Equal("-1 file", output);
    }
}
