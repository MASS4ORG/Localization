using System.Globalization;

namespace MASS4.Localization;

/// <summary>A pattern validated before use, ready for formatting with explicit values and culture.</summary>
public sealed class PreparedMessage
{
    readonly MessageFormatter _formatter;

    internal PreparedMessage(MessageFormatter formatter, string pattern)
    {
        _formatter = formatter;
        Pattern = pattern;
    }

    /// <summary>The validated authored pattern.</summary>
    public string Pattern { get; }

    /// <summary>Formats the prepared pattern with explicit values and message culture.</summary>
    public string Format(IReadOnlyDictionary<string, object?> values, CultureInfo culture) =>
        _formatter.FormatMessage(Pattern, values, culture);
}
