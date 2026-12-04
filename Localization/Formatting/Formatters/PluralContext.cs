namespace MASS4.Localization.Formatting.Formatters;

/// <summary>Exact CLDR operands derived from the signed decimal value and its visible scale.</summary>
readonly struct PluralContext
{
    static readonly decimal[] PowersOfTen = CreatePowersOfTen();

    public PluralContext(int number) : this(new MessageNumber(number)) { }
    public PluralContext(decimal number) : this(new MessageNumber(number)) { }
    public PluralContext(double number) : this(MessageNumber.FromValue(number)) { }
    public PluralContext(string number) : this(MessageNumber.Parse(number)) { }

    public PluralContext(MessageNumber number)
    {
        Number = number.Value;
        N = Math.Abs(Number);
        I = decimal.Truncate(N);
        V = number.Scale;
        F = (N - I) * PowersOfTen[V];
        var trimmed = F;
        var width = V;
        if (trimmed == 0)
        {
            width = 0;
        }
        else
        {
            while (width > 0 && trimmed % 10 == 0)
            {
                trimmed /= 10;
                width--;
            }
        }

        W = width;
        T = trimmed;
    }

    public decimal Number { get; }
    public decimal N { get; }
    public decimal I { get; }
    public int V { get; }
    public int W { get; }
    public decimal F { get; }
    public decimal T { get; }
    /// <summary>The compact-exponent operand <c>c</c>, always 0, so no rule can select a category through an exponent.</summary>
    public int C => 0;

    /// <summary>The compact-exponent operand <c>e</c>, always 0 like <see cref="C"/>, so <c>many</c> is not reachable through <c>1c6</c>.</summary>
    public int E => 0;

    static decimal[] CreatePowersOfTen()
    {
        var powers = new decimal[29];
        powers[0] = 1;
        for (var index = 1; index < powers.Length; index++)
        {
            powers[index] = powers[index - 1] * 10;
        }

        return powers;
    }
}
