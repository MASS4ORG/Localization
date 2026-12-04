using System.Globalization;
using MASS4.Localization.Formatting.Formatters;

namespace MASS4.Localization.Tests;

/// <summary>The exact decimal API rejects silent approximation and retains scale through arithmetic.</summary>
public class MessageNumberTests
{
    /// <summary>Ordinary decimal text round-trips with its visible fractional digits.</summary>
    [Theory]
    [InlineData("0.00", 2)]
    [InlineData("-1.50", 2)]
    [InlineData("123", 0)]
    [InlineData("+1.0", 1)]
    public void ParseRetainsScale(string text, int scale)
    {
        var number = MessageNumber.Parse(text);
        Assert.Equal(scale, number.Scale);
        Assert.Equal(decimal.Parse(text, CultureInfo.InvariantCulture), number.Value);
        Assert.Equal(text.TrimStart('+'), number.ToString());
    }

    /// <summary>Unsupported or inexact text fails instead of being rounded or reinterpreted.</summary>
    [Theory]
    [InlineData("")]
    [InlineData(".5")]
    [InlineData("1.")]
    [InlineData("1.2.3")]
    [InlineData("1e2")]
    [InlineData("NaN")]
    [InlineData(" 1")]
    [InlineData("1,000")]
    [InlineData("0.00000000000000000000000000001")]
    [InlineData("9.1234567890123456789012345678")]
    [InlineData("79228162514264337593543950336")]
    public void ParseRejectsInexactText(string text) =>
        Assert.Throws<FormatException>(() => MessageNumber.Parse(text));

    /// <summary>Decimal boundaries and 64-bit integral values retain their exact operands.</summary>
    [Fact]
    public void BoundariesAreExact()
    {
        Assert.Equal(decimal.MaxValue, new PluralContext(decimal.MinValue).I);
        Assert.Equal(decimal.MaxValue, new PluralContext(decimal.MaxValue).I);
        Assert.Equal(9223372036854775808m, new PluralContext(MessageNumber.FromValue(long.MinValue)).I);
        Assert.Equal(18446744073709551615m, MessageNumber.FromValue(ulong.MaxValue).Value);
        Assert.Equal(0.5m, new PluralContext(0.5d).N);
    }

    /// <summary>Floating inputs enter once through exact round-trip text and reject non-finite/underflow cases.</summary>
    [Fact]
    public void FloatingInputsHaveExplicitLimits()
    {
        Assert.Equal(0.5m, MessageNumber.FromValue(0.5d).Value);
        Assert.Equal(0.5m, MessageNumber.FromValue(0.5f).Value);
        Assert.Equal(100000000000000000000m, MessageNumber.FromValue(1e20d).Value);
        Assert.Equal(0.0000001m, MessageNumber.FromValue(1e-7d).Value);
        Assert.Throws<FormatException>(() => MessageNumber.FromValue(double.NaN));
        Assert.Throws<FormatException>(() => MessageNumber.FromValue(double.PositiveInfinity));
        Assert.Throws<FormatException>(() => MessageNumber.FromValue(1e-30d));
        Assert.Throws<ArgumentException>(() => MessageNumber.FromValue(true));
    }

    /// <summary>Cache keys distinguish visible representations with different CLDR behavior.</summary>
    [Fact]
    public void EqualityIncludesVisibleScale()
    {
        var plain = MessageNumber.Parse("1");
        var scaled = MessageNumber.Parse("1.0");
        Assert.True(plain != scaled);
        Assert.False(plain == scaled);
        Assert.False(plain.Equals((object)scaled));
        Assert.Equal(2, new HashSet<MessageNumber> { plain, scaled }.Count);
        Assert.Equal(plain, MessageNumber.Parse("+1"));
    }

    /// <summary>Offsets preserve scale and fail explicitly if decimal arithmetic would round.</summary>
    [Fact]
    public void OffsetsRetainScale()
    {
        var number = MessageNumber.Parse("2.00").Subtract(1);
        Assert.Equal(1.00m, number.Value);
        Assert.Equal(2, number.Scale);
        Assert.Throws<OverflowException>(() => new MessageNumber(decimal.MaxValue).Subtract(0.1m));
        Assert.Throws<OverflowException>(() => new MessageNumber(decimal.MinValue).Subtract(1));
    }

    /// <summary>Explicit exact numbers work as dictionary arguments without culture-dependent parsing.</summary>
    [Fact]
    public void ExplicitNumberWorksInMessages()
    {
        var formatter = new MessageFormatter();
        var values = new Dictionary<string, object?> { ["n"] = MessageNumber.Parse("1.00") };
        var output = formatter.FormatMessage("{n, plural, one {one} other {other}}", values,
            CultureInfo.GetCultureInfo("en"));
        Assert.Equal("other", output);
        Assert.Equal("1,00", ((IFormattable)(MessageNumber)values["n"]!).ToString(null,
            CultureInfo.GetCultureInfo("pt-BR")));
    }
}
