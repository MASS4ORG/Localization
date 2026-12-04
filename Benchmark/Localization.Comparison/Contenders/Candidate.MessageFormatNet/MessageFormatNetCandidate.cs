using Jeffijoe.MessageFormat;

namespace MASS4.LocalizationComparison.Candidates;

/// <summary>messageformat.net: ICU MF1 with the message locale as the formatting culture.</summary>
public sealed class MessageFormatNetCandidate : IFormatterCandidate
{
    static readonly IReadOnlyDictionary<string, object?> NoValues = new Dictionary<string, object?>();

    readonly MessageFormatter formatter = new();

    /// <inheritdoc/>
    public string Name => "messageformat-net";

    /// <inheritdoc/>
    public string Format(string message, string locale, decimal? count, IReadOnlyDictionary<string, object?>? values) =>
        formatter.FormatMessage(message, values ?? NoValues, CultureInfo.GetCultureInfo(locale));
}
