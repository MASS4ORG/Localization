using MASS4.LocalizationComparison.Candidates;

return await GateRunner.RunAsync(new GateCandidate("rh-messageformat", "Rh.MessageFormat 1.2.0")
{
    Formatter = new RhMessageFormatCandidate(),
}, args);
