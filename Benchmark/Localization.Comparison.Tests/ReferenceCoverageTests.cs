using MASS4.LocalizationComparison.Candidates;

namespace MASS4.LocalizationComparison.Tests;

/// <summary>Comparison criteria retain real case coverage and exercise the library adapter.</summary>
public class ReferenceCoverageTests
{
    /// <summary>Shared references and semantic classifications produce populated, passing formatter criteria.</summary>
    [Fact]
    public async Task LocalizationPassesPopulatedReferenceCriteria()
    {
        var directory = CorpusJson.DefaultDirectory;
        var results = await GateRunner.EvaluateAsync(new GateCandidate("localization", "MASS4.Localization")
        {
            Formatter = new LocalizationCandidate(),
            Backend = new LocalizationBackend(),
        }, Corpus.Load(directory), directory);
        Assert.Equal(8, results.Gate.Count);
        Assert.All(results.Gate, criterion => Assert.True(criterion.Passed, string.Join("; ", criterion.Failures)));
        Assert.Equal(40, Assert.Single(results.Gate, criterion => criterion.Id == "G3").Total);
        Assert.Equal(24, Assert.Single(results.Gate, criterion => criterion.Id == "G4").Total);
        Assert.Equal(16, Assert.Single(results.Gate, criterion => criterion.Id == "G5").Total);
        Assert.NotNull(results.Plurals);
        Assert.Equal(1088, results.Plurals.CardinalMet);
        Assert.Equal(144, results.Plurals.OrdinalMet);
        Assert.NotNull(results.AxisB);
        Assert.Equal(5, results.AxisB.Count);
        Assert.All(results.AxisB, requirement => Assert.True(requirement.Passed, string.Join("; ", requirement.Checks)));
    }
}
