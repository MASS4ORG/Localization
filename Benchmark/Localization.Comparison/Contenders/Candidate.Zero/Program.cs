using MASS4.LocalizationComparison.Candidates;

var zero = new ZeroCandidate();
return await GateRunner.RunAsync(new GateCandidate("candidate-zero",
    "Legacy locale formatter")
{
    Formatter = zero,
    Plurals = zero,
    Backend = zero,
    Pipeline = zero,
}, args);
