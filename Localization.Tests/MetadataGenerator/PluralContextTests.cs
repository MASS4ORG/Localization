using System.Globalization;
using MASS4.Localization.Formatting.Formatters;

namespace MASS4.Localization.Tests.MetadataGenerator;

public class PluralContextTests
{
    [Theory]
    [InlineData("-12312.213213", "12312.213213")]
    [InlineData("12312.213213", "12312.213213")]
    [InlineData("-12312", "12312")]
    [InlineData("12312", "12312")]
    [InlineData("0", "0")]
    public void ParsesN(string s, string expectedN)
    {
        var ctx = new PluralContext(s);

        Assert.Equal(decimal.Parse(expectedN, CultureInfo.InvariantCulture), ctx.N);
    }

    [Theory]
    [InlineData("-12312.213213", 12312)]
    [InlineData("12312.213213", 12312)]
    [InlineData("-12312", 12312)]
    [InlineData("12312", 12312)]
    [InlineData("0", 0)]
    public void ParsesI(string s, double expectedI)
    {
        var ctx = new PluralContext(s);

        Assert.Equal((decimal)expectedI, ctx.I);
    }

    [Theory]
    [InlineData("-12312.213213", 6)]
    [InlineData("12312.213213", 6)]
    [InlineData("12312.2132130", 7)]
    [InlineData("-12312", 0)]
    [InlineData("12312", 0)]
    [InlineData("0", 0)]
    public void ParsesV(string s, double expectedV)
    {
        var ctx = new PluralContext(s);

        Assert.Equal(expectedV, ctx.V);
    }

    [Theory]
    [InlineData("-12312.213213", 6)]
    [InlineData("12312.213213", 6)]
    [InlineData("12312.2132130", 6)]
    [InlineData("-12312", 0)]
    [InlineData("12312", 0)]
    [InlineData("0", 0)]
    public void ParsesW(string s, double expectedW)
    {
        var ctx = new PluralContext(s);

        Assert.Equal(expectedW, ctx.W);
    }

    [Theory]
    [InlineData("-12312.213213", 213213)]
    [InlineData("12312.213213", 213213)]
    [InlineData("12312.2132130", 2132130)]
    [InlineData("-12312", 0)]
    [InlineData("12312", 0)]
    [InlineData("0", 0)]
    public void ParsesF(string s, double expectedF)
    {
        var ctx = new PluralContext(s);

        Assert.Equal((decimal)expectedF, ctx.F);
    }

    [Theory]
    [InlineData("-12312.213213", 213213)]
    [InlineData("12312.213213", 213213)]
    [InlineData("12312.2132130", 213213)]
    [InlineData("-12312", 0)]
    [InlineData("12312", 0)]
    [InlineData("0", 0)]
    public void ParsesT(string s, double expectedT)
    {
        var ctx = new PluralContext(s);

        Assert.Equal((decimal)expectedT, ctx.T);
    }


    /// <summary>
    /// Exponents not supported yet
    /// </summary>
    [Theory]
    [InlineData("-12312.213213", 0)]
    [InlineData("12312.213213", 0)]
    [InlineData("12312.2132130", 0)]
    [InlineData("-12312", 0)]
    [InlineData("12312", 0)]
    [InlineData("0", 0)]
    public void ParsesCAndE(string s, double expectedC)
    {
        var ctx = new PluralContext(s);

        Assert.Equal(expectedC, ctx.C);
        Assert.Equal(expectedC, ctx.E);
    }
}
