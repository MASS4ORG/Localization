namespace MASS4.LocalizationComparison;

/// <summary>A candidate as the correctness gate runs it; any axis may be absent.</summary>
/// <param name="Name">The report and results-file name.</param>
/// <param name="Package">The package and version under test.</param>
public sealed record GateCandidate(string Name, string Package)
{
    /// <summary>The axis A formatter.</summary>
    public IFormatterCandidate? Formatter { get; init; }

    /// <summary>The plural-category lookup.</summary>
    public IPluralCandidate? Plurals { get; init; }

    /// <summary>
    /// Whether <see cref="Plurals"/> returns form labels (such as i18next v3 suffixes) instead of CLDR category names;
    /// labels are scored through the best label → category mapping per locale.
    /// </summary>
    public bool PluralOutputIsLabel { get; init; }

    /// <summary>The axis B backend.</summary>
    public IBackendFactory? Backend { get; init; }

    /// <summary>The locale end-to-end resolver, for candidates that use legacy string tables.</summary>
    public IBackendCandidate? Pipeline { get; init; }

    /// <summary>Facts about the run that the numbers alone do not show.</summary>
    public IReadOnlyList<string> Notes { get; init; } = [];
}

/// <summary>One edge case as one candidate formatted it.</summary>
/// <param name="Id">The case id.</param>
/// <param name="Locale">The case locale.</param>
/// <param name="Tags">The case tags.</param>
/// <param name="Finding">The reference category the case documents.</param>
/// <param name="Native">The native-syntax pattern used, when the syntax is not ICU.</param>
/// <param name="Actual">The output or outcome marker.</param>
/// <param name="Reference">The ICU MF1 / CLDR reference, when defined.</param>
/// <param name="Met">Whether the output (bidi isolation removed) equals the reference; <c>null</c> without one.</param>
/// <param name="Isolated">Whether the output carries bidi isolation marks.</param>
public sealed record EdgeResult(string Id, string Locale, IReadOnlyList<string> Tags, string? Finding, string? Native,
    string Actual, string? Reference, bool? Met, bool Isolated);

/// <summary>The engine inventory as one candidate renders it: migration accounting plus intent.</summary>
/// <param name="Total">Engine messages.</param>
/// <param name="Unchanged">Messages whose text is valid in the candidate's syntax as authored.</param>
/// <param name="Rewritten">Messages that needed a mechanical rewrite (escaping, placeholder syntax).</param>
/// <param name="Met">Messages rendered as the call site intends, with its positional arguments.</param>
/// <param name="Failures">The messages not rendered as intended.</param>
public sealed record EngineSummary(int Total, int Unchanged, int Rewritten, int Met, IReadOnlyList<string> Failures);

/// <summary>Plural-category results.</summary>
/// <param name="CardinalTotal">Cardinal cases.</param>
/// <param name="CardinalMet">Cardinal cases equal to CLDR.</param>
/// <param name="OrdinalTotal">Ordinal cases.</param>
/// <param name="OrdinalMet">Ordinal cases equal to CLDR.</param>
/// <param name="Mismatches">Every case differing from CLDR.</param>
/// <param name="LabelMapping">The label → category mapping used when the candidate returns labels.</param>
public sealed record PluralSummary(int CardinalTotal, int CardinalMet, int OrdinalTotal, int OrdinalMet,
    IReadOnlyList<string> Mismatches, IReadOnlyDictionary<string, string>? LabelMapping);

/// <summary>Locale lookup-corpus results for candidates using legacy tables.</summary>
/// <param name="Total">Pipeline cases.</param>
/// <param name="WithReference">Cases with a reference.</param>
/// <param name="Met">Cases meeting it.</param>
/// <param name="Failures">Cases not meeting it.</param>
public sealed record PipelineSummary(int Total, int WithReference, int Met, IReadOnlyList<string> Failures);

/// <summary>One correctness gate criterion.</summary>
/// <param name="Id">The criterion id, such as <c>G1</c>.</param>
/// <param name="Title">What it covers.</param>
/// <param name="Eliminating">Whether failing it eliminates the candidate.</param>
/// <param name="Total">Cases in scope.</param>
/// <param name="Met">Cases met.</param>
/// <param name="Failures">The cases not met.</param>
public sealed record Criterion(string Id, string Title, bool Eliminating, int Total, int Met,
    IReadOnlyList<string> Failures)
{
    /// <summary>Whether every case in scope was met.</summary>
    public bool Passed => Met == Total;
}

/// <summary>Everything one candidate run produced; written to <c>results/&lt;name&gt;.json</c>.</summary>
/// <param name="Candidate">The candidate name.</param>
/// <param name="Package">The package and version.</param>
/// <param name="Syntax">The formatter syntax, when there is a formatter.</param>
/// <param name="Notes">Run notes.</param>
/// <param name="Gate">The correctness criteria.</param>
/// <param name="Eliminated">Whether an eliminating criterion failed; <c>null</c> without a formatter.</param>
/// <param name="Edge">Per-case edge results.</param>
/// <param name="Engine">Engine inventory results.</param>
/// <param name="Plurals">Plural results.</param>
/// <param name="AxisB">Axis B requirement results.</param>
/// <param name="Pipeline">Locale lookup results.</param>
public sealed record GateResults(string Candidate, string Package, string? Syntax, IReadOnlyList<string> Notes,
    IReadOnlyList<Criterion> Gate, bool? Eliminated, IReadOnlyList<EdgeResult>? Edge, EngineSummary? Engine,
    PluralSummary? Plurals, IReadOnlyList<RequirementResult>? AxisB, PipelineSummary? Pipeline);
