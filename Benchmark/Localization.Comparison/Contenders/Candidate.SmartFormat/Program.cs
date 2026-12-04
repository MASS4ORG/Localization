using MASS4.LocalizationComparison.Candidates;

var smart = new SmartFormatCandidate();
using var backend = new SmartFormatBackend();
return await GateRunner.RunAsync(new GateCandidate("smartformat", "SmartFormat 3.6.2")
{
    Formatter = smart,
    Plurals = smart,
    PluralOutputIsLabel = true,
    Backend = backend,
}, args);
