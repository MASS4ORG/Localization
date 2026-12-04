using MASS4.LocalizationComparison.Candidates;

return await GateRunner.RunAsync(new GateCandidate("messageformat-net", "MessageFormat 8.0.0")
{
    Formatter = new MessageFormatNetCandidate(),
}, args);
