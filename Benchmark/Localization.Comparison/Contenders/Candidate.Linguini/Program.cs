using MASS4.LocalizationComparison.Candidates;

var linguini = new LinguiniCandidate();
return await GateRunner.RunAsync(new GateCandidate("linguini", "Linguini.Bundle 0.11.0")
{
    Formatter = linguini,
    Plurals = linguini,
}, args);
