using MASS4.Localization;

namespace MASS4.LocalizationComparison.Candidates;

/// <summary>messageformat.net: ICU MF1 with the message locale as the formatting culture.</summary>
public sealed class LocalizationCandidate : IFormatterCandidate
{
    static readonly IReadOnlyDictionary<string, object?> NoValues = new Dictionary<string, object?>();

    readonly MessageFormatter _formatter = new();

    /// <inheritdoc/>
    public string Name => "localization";

    /// <inheritdoc/>
    public string Format(string message, string locale, decimal? count, IReadOnlyDictionary<string, object?>? values) =>
        _formatter.FormatMessage(message, values ?? NoValues, CultureInfo.GetCultureInfo(locale));
}
