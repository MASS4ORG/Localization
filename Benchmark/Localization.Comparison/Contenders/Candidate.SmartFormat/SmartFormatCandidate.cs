using SmartFormat;
using SmartFormat.Utilities;

namespace MASS4.LocalizationComparison.Candidates;

/// <summary>SmartFormat: the default formatter with the message locale as format provider and the values as one
/// dictionary.</summary>
public sealed class SmartFormatCandidate : IFormatterCandidate, IPluralCandidate
{
    readonly SmartFormatter formatter = Smart.CreateDefaultSmartFormat();

    // A translator supplies as many forms as the language has CLDR categories; DualOneOther reads that count.
    readonly Dictionary<string, int> formsPerLocale = Corpus.Load(CorpusJson.DefaultDirectory).Plurals
        .Where(static item => item.Case.Kind == "cardinal")
        .GroupBy(static item => item.Case.Locale)
        .ToDictionary(static group => group.Key,
            static group => group.Select(static item => item.Case.Reference).Distinct().Count());

    /// <inheritdoc cref="IFormatterCandidate.Name"/>
    public string Name => "smartformat";

    /// <inheritdoc/>
    public string Syntax => NativeSyntax.SmartFormat;

    /// <inheritdoc/>
    public string Format(string message, string locale, decimal? count, IReadOnlyDictionary<string, object?>? values) =>
        formatter.Format(CultureInfo.GetCultureInfo(locale), message,
            new Dictionary<string, object?>(values ?? new Dictionary<string, object?>()));

    /// <summary>The form index SmartFormat's rule picks; scored through the label mapping.</summary>
    /// <param name="locale">The locale.</param>
    /// <param name="number">The number.</param>
    /// <param name="ordinal">Whether ordinal rules apply; SmartFormat has none.</param>
    /// <returns>The form index as text.</returns>
    public string Category(string locale, decimal number, bool ordinal) =>
        ordinal
            ? Outcome.Unsupported
            : PluralRules.GetPluralRule(CultureInfo.GetCultureInfo(locale).TwoLetterISOLanguageName)(number,
                formsPerLocale[locale])
                .ToString(CultureInfo.InvariantCulture);
}
