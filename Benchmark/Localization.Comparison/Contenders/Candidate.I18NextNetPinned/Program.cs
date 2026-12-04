using MASS4.LocalizationComparison.Candidates;

return await GateRunner.RunAsync(new GateCandidate("i18next-net-mf8",
    "I18Next.Net 2.0.0 + I18Next.Net.ICU 2.0.0 + MessageFormat 8.0.0 (pinned)")
{
    Formatter = new I18NextIcuFormatter("i18next-net-mf8"),
}, args);
