using MASS4.LocalizationComparison.Candidates;

const string Package = "I18Next.Net 2.0.0 + I18Next.Net.ICU 2.0.0";

await GateRunner.RunAsync(new GateCandidate("i18next-net", Package + " (MessageFormat resolved unpinned)")
{
    Formatter = new I18NextIcuFormatter("i18next-net"),
    Backend = new I18NextBackend(),
}, args);

foreach (var (suffix, reading, isLabel, note) in new[]
{
    ("v3", I18NextPluralReading.TranslatorV3, true,
        "JSON v3 (the default): legacy i18next numeric rule sets returning suffix labels, scored through the best " +
        "label → category mapping per locale."),
    ("v4", I18NextPluralReading.TranslatorV4, false,
        "JSON v4: hand-written integer category rules; the translator converts the count with Convert.ChangeType(…, " +
        "int), so fractions round."),
    ("cldr", I18NextPluralReading.StaticDecimal, false,
        "Static GetPluralCategory(string, decimal): CLDR 47 rules for counts with visible fraction digits, integer " +
        "rules otherwise; the translator never calls it."),
})
{
    var name = "i18next-net-plurals-" + suffix;
    await GateRunner.RunAsync(new GateCandidate(name, Package)
    {
        Plurals = new I18NextPlurals(name, reading),
        PluralOutputIsLabel = isLabel,
        Notes = [note],
    }, args);
}

return 0;
