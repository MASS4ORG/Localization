using Rh.MessageFormat;

namespace MASS4.LocalizationComparison.Candidates;

/// <summary>Rh.MessageFormat: ICU MF1 with CLDR data, one formatter per locale with the default options.</summary>
public sealed class RhMessageFormatCandidate : IFormatterCandidate
{
    static readonly IReadOnlyDictionary<string, object?> NoValues = new Dictionary<string, object?>();

    readonly Dictionary<string, MessageFormatter> formatters = new(StringComparer.Ordinal);

    /// <inheritdoc/>
    public string Name => "rh-messageformat";

    /// <inheritdoc/>
    public string Format(string message, string locale, decimal? count, IReadOnlyDictionary<string, object?>? values)
    {
        if (!formatters.TryGetValue(locale, out var formatter))
        {
            formatter = new MessageFormatter(locale);
            formatters[locale] = formatter;
        }

        return formatter.FormatMessage(message, values ?? NoValues);
    }
}
