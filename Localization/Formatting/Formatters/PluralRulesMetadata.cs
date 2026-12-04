namespace MASS4.Localization.Formatting.Formatters;

[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
static partial class PluralRulesMetadata
{
    public static partial bool TryGetCardinalRuleByLocale(string locale, out ContextPluralizer? contextPluralizer);

    public static partial bool TryGetOrdinalRuleByLocale(string locale, out ContextPluralizer? contextPluralizer);

    public static partial bool TryCardinalCategoriesByLocale(string locale, out IReadOnlyList<string>? categories);

    public static partial bool TryOrdinalCategoriesByLocale(string locale, out IReadOnlyList<string>? categories);
}
