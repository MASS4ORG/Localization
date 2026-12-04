namespace MASS4.LocalizationComparison;

/// <summary>One case run against one candidate.</summary>
/// <param name="File">The corpus file name.</param>
/// <param name="Case">The case.</param>
/// <param name="Actual">The candidate's output or outcome marker.</param>
public sealed record CaseResult(string File, CorpusCase Case, string Actual)
{
    /// <summary>Whether the candidate meets the reference output; <c>null</c> when the case has none.</summary>
    public bool? MatchesReference => Case.Reference is null ? null : Actual == Case.Reference;
}

/// <summary>Every result of one candidate over a corpus.</summary>
/// <param name="Candidate">The candidate's report name.</param>
/// <param name="Results">The per-case results, in corpus order.</param>
public sealed record DifferentialReport(string Candidate, IReadOnlyList<CaseResult> Results)
{
    /// <summary>Cases with a reference the candidate does not meet.</summary>
    public IEnumerable<CaseResult> ReferenceFailures => Results.Where(static result =>
        result.MatchesReference == false);

    /// <summary>A one-line summary followed by one line per failing case.</summary>
    /// <param name="limit">The most failing cases to list.</param>
    /// <returns>The summary text.</returns>
    public string Summarize(int limit = 20)
    {
        var drift = ReferenceFailures.ToList();
        var withReference = Results.Count(static result => result.Case.Reference is not null);
        var text = new StringBuilder()
            .Append(CultureInfo.InvariantCulture, $"{Candidate}: {Results.Count} cases, {drift.Count} reference mismatches, ")
            .Append(CultureInfo.InvariantCulture,
                $"reference {withReference - ReferenceFailures.Count()}/{withReference}")
            .AppendLine();
        foreach (var result in drift.Take(limit))
        {
            text.Append(CultureInfo.InvariantCulture,
                $"  {result.File}#{result.Case.Id}: expected «{result.Case.Reference}» got «{result.Actual}»")
                .AppendLine();
        }

        return text.ToString();
    }
}

/// <summary>Runs candidates over the corpus and compares them with the references.</summary>
public static class DifferentialHarness
{
    /// <summary>Formats every case with a formatter candidate.</summary>
    /// <param name="candidate">The candidate.</param>
    /// <param name="corpus">The corpus.</param>
    /// <returns>The report.</returns>
    public static DifferentialReport Run(IFormatterCandidate candidate, Corpus corpus) =>
        new(candidate.Name, [.. corpus.Formats.Select(item => new CaseResult(item.File, item.Case, Evaluate(candidate,
            item.Case)))]);

    /// <summary>Looks up every plural case with a plural candidate.</summary>
    /// <param name="candidate">The candidate.</param>
    /// <param name="corpus">The corpus.</param>
    /// <returns>The report.</returns>
    public static DifferentialReport Run(IPluralCandidate candidate, Corpus corpus) =>
        new(candidate.Name, [.. corpus.Plurals.Select(item => new CaseResult(item.File, item.Case, Evaluate(candidate,
            item.Case)))]);

    /// <summary>Resolves every pipeline case with a backend candidate.</summary>
    /// <param name="candidate">The candidate.</param>
    /// <param name="corpus">The corpus.</param>
    /// <returns>The report.</returns>
    public static DifferentialReport Run(IBackendCandidate candidate, Corpus corpus) =>
        new(candidate.Name, [.. corpus.Pipelines.Select(item => new CaseResult(item.File, item.Case, Evaluate(candidate,
            item.Case)))]);

    /// <summary>Formats one case under its thread culture.</summary>
    /// <param name="candidate">The candidate.</param>
    /// <param name="format">The case.</param>
    /// <returns>The output or outcome marker.</returns>
    public static string Evaluate(IFormatterCandidate candidate, FormatCase format) =>
        InCulture(format.Culture, () => candidate.Format(
            format.Message, format.Locale, CorpusValues.ParseCount(format.Count), CorpusValues.Decode(format.Values)));

    /// <summary>Looks up one plural case under its thread culture.</summary>
    /// <param name="candidate">The candidate.</param>
    /// <param name="plural">The case.</param>
    /// <returns>The category or outcome marker.</returns>
    public static string Evaluate(IPluralCandidate candidate, PluralCase plural) =>
        InCulture(plural.Culture, () => candidate.Category(
            plural.Locale, CorpusValues.ParseCount(plural.Number)!.Value, plural.Kind == "ordinal"));

    /// <summary>Resolves one pipeline case under its thread culture.</summary>
    /// <param name="candidate">The candidate.</param>
    /// <param name="pipeline">The case.</param>
    /// <returns>The displayed text or outcome marker.</returns>
    public static string Evaluate(IBackendCandidate candidate, PipelineCase pipeline) =>
        InCulture(pipeline.Culture, () => candidate.Resolve(pipeline));

    /// <summary>Runs a call under a thread culture, recording exceptions as <see cref="Outcome.Error"/>
    /// markers.</summary>
    /// <param name="culture">The culture name; invariant when <c>null</c>.</param>
    /// <param name="run">The call.</param>
    /// <returns>The call's output or the error marker.</returns>
    public static string InCulture(string? culture, Func<string> run)
    {
        var previous = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = culture is null ? CultureInfo.InvariantCulture
            : CultureInfo.GetCultureInfo(culture);
        try
        {
            return run();
        }
        catch (Exception exception)
        {
            return Outcome.Error(exception);
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }
}
