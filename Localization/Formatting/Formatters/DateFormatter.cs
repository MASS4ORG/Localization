using System.Globalization;

namespace MASS4.Localization.Formatting.Formatters;

/// <summary>
///     Formatter for dates.
/// </summary>
public class DateFormatter : BaseValueFormatter, IFormatter
{
    /// <summary>
    ///     Name of this formatter.
    /// </summary>
    const string FormatterName = "date";

    /// <inheritdoc />
    public override bool CanFormat(FormatterRequest request) =>
        request.FormatterName == FormatterName;

    /// <inheritdoc />
    protected override string FormatValue(
        CultureInfo culture,
        CustomValueFormatter? customValueFormatter,
        string variable,
        string style,
        object? value)
    {
        if (customValueFormatter?.TryFormatDate(culture, value, style, out var formatted) == true)
        {
            // When the formatter returns `true`, the string will be set.
            return formatted!;
        }

        return style switch
        {
            "" => string.Format(culture, "{0:d}", value),
            "short" => FormatShort(culture, value),
            "full" => string.Format(culture, "{0:D}", value),
            _ => throw new UnsupportedFormatStyleException(
                variable: variable,
                format: FormatterName,
                style: style)
        };
    }

    static string FormatShort(CultureInfo culture, object? value)
    {
        // CLDR 48.1 English Gregorian short dates use M/d/yy; host short-date defaults may use yyyy.
        var pattern = culture.Name is "en" or "en-US" ? "M/d/yy" : culture.DateTimeFormat.ShortDatePattern;
        return value is IFormattable date ? date.ToString(pattern, culture) : value?.ToString() ?? string.Empty;
    }
}
