using System.Globalization;

namespace MASS4.Localization;

/// <summary>A finite decimal value whose visible scale is retained for CLDR plural selection.</summary>
public readonly struct MessageNumber : IFormattable, IEquatable<MessageNumber>
{
    /// <summary>Creates a number without changing its decimal value or scale.</summary>
    public MessageNumber(decimal value) => Value = value;

    /// <summary>The exact signed value, including its stored decimal scale.</summary>
    public decimal Value { get; }

    /// <summary>The count of visible fractional digits, including trailing zeroes.</summary>
    public int Scale
    {
        get
        {
            Span<int> bits = stackalloc int[4];
            decimal.GetBits(Value, bits);
            return (bits[3] >> 16) & 0xff;
        }
    }

    /// <summary>Parses invariant decimal text, rejecting rounding, unsupported notation and excessive scale.</summary>
    public static MessageNumber Parse(ReadOnlySpan<char> text)
    {
        var scale = ValidateNotation(text);
        if (!decimal.TryParse(text, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture, out var value) || new MessageNumber(value).Scale != scale)
        {
            throw new FormatException("A plural number is outside the exact decimal domain.");
        }

        return new MessageNumber(value);
    }

    static int ValidateNotation(ReadOnlySpan<char> text)
    {
        var digits = text;
        if (!digits.IsEmpty && digits[0] is '+' or '-')
        {
            digits = digits[1..];
        }

        var dot = digits.IndexOf('.');
        var scale = dot < 0 ? 0 : digits.Length - dot - 1;
        if (!HasValidShape(digits.Length, dot, scale))
        {
            throw new FormatException("A plural number requires ordinary decimal notation with scale 0–28.");
        }

        ValidateDigits(digits, dot);
        return scale;
    }

    static bool HasValidShape(int length, int dot, int scale) =>
        length != 0 && dot != 0 && dot != length - 1 && scale <= 28;

    static void ValidateDigits(ReadOnlySpan<char> digits, int dot)
    {
        for (var index = 0; index < digits.Length; index++)
        {
            if (index != dot && (digits[index] < '0' || digits[index] > '9'))
            {
                throw new FormatException("A plural number contains unsupported decimal notation.");
            }
        }

    }

    /// <inheritdoc/>
    public override string ToString() => Value.ToString(CultureInfo.InvariantCulture);

    /// <inheritdoc/>
    public string ToString(string? format, IFormatProvider? formatProvider) => Value.ToString(format, formatProvider);

    /// <summary>Compares both numeric value and visible scale.</summary>
    public bool Equals(MessageNumber other) => Value == other.Value && Scale == other.Scale;

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is MessageNumber other && Equals(other);

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(Value, Scale);

    /// <summary>Compares value and visible scale.</summary>
    public static bool operator ==(MessageNumber left, MessageNumber right) => left.Equals(right);

    /// <summary>Reports a difference in value or visible scale.</summary>
    public static bool operator !=(MessageNumber left, MessageNumber right) => !left.Equals(right);

    internal MessageNumber Subtract(decimal offset)
    {
        var result = new MessageNumber(Value - offset);
        if (result.Scale < Math.Max(Scale, new MessageNumber(offset).Scale))
        {
            throw new OverflowException("Plural offset arithmetic would round the decimal representation.");
        }

        return result;
    }

    internal static MessageNumber FromValue(object? value) => value switch
    {
        MessageNumber number => number,
        decimal number => new MessageNumber(number),
        sbyte or byte or short or ushort or int or uint or long or ulong =>
            new MessageNumber(Convert.ToDecimal(value, CultureInfo.InvariantCulture)),
        string text => Parse(text),
        double number => ParseFloating(number.ToString("R", CultureInfo.InvariantCulture)),
        float number => ParseFloating(number.ToString("R", CultureInfo.InvariantCulture)),
        _ => throw new ArgumentException("Plural arguments require a supported numeric value.", nameof(value)),
    };

    static MessageNumber ParseFloating(string text)
    {
        var exponentIndex = text.IndexOfAny(['E', 'e']);
        if (exponentIndex < 0)
        {
            return Parse(text);
        }

        var exponent = int.Parse(text.AsSpan(exponentIndex + 1), CultureInfo.InvariantCulture);
        var mantissa = text[..exponentIndex];
        var sign = mantissa.StartsWith("-", StringComparison.Ordinal) ? "-" : "";
        mantissa = mantissa.TrimStart('-', '+');
        var dot = mantissa.IndexOf('.');
        var decimalIndex = (dot < 0 ? mantissa.Length : dot) + exponent;
        var digits = mantissa.Replace(".", "", StringComparison.Ordinal);
        var expanded = decimalIndex <= 0
            ? "0." + new string('0', -decimalIndex) + digits
            : decimalIndex >= digits.Length
                ? digits + new string('0', decimalIndex - digits.Length)
                : digits.Insert(decimalIndex, ".");
        return Parse(sign + expanded);
    }
}
