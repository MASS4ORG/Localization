using MASS4.LocalizationComparison.Candidates;

var icu = new Icu4nCandidate();
return await GateRunner.RunAsync(new GateCandidate("icu4n", "ICU4N 60.1.0-alpha.440")
{
    Formatter = icu,
    Plurals = icu,
}, args);
