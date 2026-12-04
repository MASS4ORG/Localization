using MASS4.LocalizationComparison.Candidates;

return await GateRunner.RunAsync(new GateCandidate("localization", "MASS4.Localization 0.1.0")
{
    Formatter = new LocalizationCandidate(),
    Backend = new LocalizationBackend(),
}, args);
