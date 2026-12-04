using MASS4.LocalizationComparison.Candidates;

var rosetta = new RosettaCandidate();
return await GateRunner.RunAsync(new GateCandidate("prowl-rosetta", "Prowl.Rosetta 3.9.3")
{
    Formatter = rosetta,
    Plurals = rosetta,
    Backend = rosetta,
}, args);
