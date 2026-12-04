namespace MASS4.LocalizationComparison;

/// <summary>One plural lookup scored against CLDR.</summary>
/// <param name="Id">The case id.</param>
/// <param name="Locale">The locale.</param>
/// <param name="Kind"><c>cardinal</c> or <c>ordinal</c>.</param>
/// <param name="Actual">The category, or the mapped category when the candidate returns labels.</param>
/// <param name="Reference">The CLDR category.</param>
/// <param name="Met">Whether they are equal.</param>
public sealed record PluralOutcome(string Id, string Locale, string Kind, string Actual, string Reference, bool Met);

/// <summary>Plural results: the written summary plus the per-case outcomes the criteria filter.</summary>
/// <param name="Summary">The summary.</param>
/// <param name="Outcomes">Every case.</param>
public sealed record PluralScore(PluralSummary Summary, IReadOnlyList<PluralOutcome> Outcomes);

/// <summary>Reads plural categories through a formatter, for libraries with no category API of their own.</summary>
/// <param name="formatter">An ICU formatter.</param>
public sealed class FormatterPlurals(IFormatterCandidate formatter) : IPluralCandidate
{
    const string Branches = "zero {zero} one {one} two {two} few {few} many {many} other {other}}";

    /// <inheritdoc/>
    public string Name => formatter.Name;

    /// <inheritdoc/>
    public string Category(string locale, decimal number, bool ordinal) =>
        formatter.Format(ordinal ? "{n, selectordinal, " + Branches : "{n, plural, " + Branches, locale, null,
            new Dictionary<string, object?> { ["n"] = number }).Trim();
}

/// <summary>Scores plural lookups and derives the correctness criteria.</summary>
public static class GateScoring
{
    /// <summary>The locales whose cardinals (G1) and plural edge cases (G3) eliminate.</summary>
    public static readonly IReadOnlySet<string> GateLocales =
        new HashSet<string>(["ar", "pl", "ru", "ja", "pt-BR", "pt-PT"], StringComparer.OrdinalIgnoreCase);

    /// <summary>Looks up every plural case and compares it with CLDR.</summary>
    /// <param name="candidate">The plural lookup.</param>
    /// <param name="corpus">The corpus.</param>
    /// <param name="outputIsLabel">
    /// Whether the lookup returns form labels; each label is then mapped, per locale and kind, to the CLDR category it
    /// most often stands for, which is the most favourable reading the labels allow.
    /// </param>
    /// <returns>The score.</returns>
    public static PluralScore Plurals(IPluralCandidate candidate, Corpus corpus, bool outputIsLabel)
    {
        var raw = corpus.Plurals
            .Select(item => (item.Case, Actual: DifferentialHarness.Evaluate(candidate, item.Case)))
            .ToList();
        var mapping = outputIsLabel ? LabelMapping(raw) : null;
        var outcomes = raw.Select(pair =>
        {
            var actual = mapping is null ? pair.Actual : mapping.GetValueOrDefault(LabelKey(pair.Case, pair.Actual),
                pair.Actual);
            var reference = pair.Case.Reference ?? string.Empty;
            return new PluralOutcome(pair.Case.Id, pair.Case.Locale, pair.Case.Kind, actual, reference,
                actual == reference);
        }).ToList();

        var cardinals = outcomes.Where(static outcome => outcome.Kind == "cardinal").ToList();
        var ordinals = outcomes.Where(static outcome => outcome.Kind == "ordinal").ToList();
        var summary = new PluralSummary(cardinals.Count, cardinals.Count(static outcome => outcome.Met),
            ordinals.Count, ordinals.Count(static outcome => outcome.Met),
            [.. outcomes.Where(static outcome => !outcome.Met).Select(Describe)], mapping);
        return new PluralScore(summary, outcomes);
    }

    /// <summary>The correctness criteria; G1–G5 eliminate, G6, G7 and engine intent are recorded only.</summary>
    /// <param name="edge">The edge results.</param>
    /// <param name="plurals">The plural outcomes.</param>
    /// <param name="engine">The engine results.</param>
    /// <returns>The criteria in id order.</returns>
    public static IReadOnlyList<Criterion> Criteria(IReadOnlyList<EdgeResult> edge,
        IReadOnlyList<PluralOutcome> plurals,
        EngineSummary engine) =>
    [
        FromPlurals("G1", "CLDR cardinals for ar, pl, ru, ja, pt-BR, pt-PT",
            plurals.Where(static outcome => outcome.Kind == "cardinal" && GateLocales.Contains(outcome.Locale))),
        FromPlurals("G2", "CLDR ordinals, every locale", plurals.Where(static outcome => outcome.Kind == "ordinal")),
        FromEdge("G3", "plural and nested edge cases in en and the G1 locales", true,
            edge.Where(static result => HasAny(result, "plural",
                "nested") && (result.Locale == "en" || GateLocales.Contains(result.Locale)))),
        FromEdge("G4", "select, nesting, offset, exact, escape, syntax, # and named arguments", true,
            edge.Where(static result => HasAny(result, "select", "nested", "offset", "exact", "escape", "syntax",
                "hash", "named"))),
        FromEdge("G5", "number, date and ordinal formatting", true,
            edge.Where(static result => HasAny(result, "number", "date", "ordinal"))),
        FromEdge("G6", "RTL messages; MF1 defines no isolation, so recorded only", false,
            edge.Where(static result => HasAny(result, "rtl"))),
        FromEdge("G7", "robustness: simple, malformed and thread-culture cases", false,
            edge.Where(static result => HasAny(result, "simple", "malformed", "culture"))),
        new("E", "engine messages rendered as the call site intends", false, engine.Total, engine.Met, engine.Failures),
    ];

    static Criterion FromPlurals(string id, string title, IEnumerable<PluralOutcome> outcomes)
    {
        var list = outcomes.ToList();
        return new Criterion(id, title, true, list.Count, list.Count(static outcome => outcome.Met),
            [.. list.Where(static outcome => !outcome.Met).Select(Describe)]);
    }

    static Criterion FromEdge(string id, string title, bool eliminating, IEnumerable<EdgeResult> results)
    {
        var scored = results.Where(static result => result.Met is not null).ToList();
        return new Criterion(id, title, eliminating, scored.Count, scored.Count(static result => result.Met == true),
            [.. scored.Where(static result => result.Met == false).Select(static result =>
                $"{result.Id}: «{result.Actual}» ≠ «{result.Reference}»")]);
    }

    static bool HasAny(EdgeResult result, params string[] tags) => result.Tags.Any(tags.Contains);

    static string Describe(PluralOutcome outcome) => $"{outcome.Id}: {outcome.Actual} ≠ {outcome.Reference}";

    static string LabelKey(PluralCase plural, string label) => $"{plural.Locale}/{plural.Kind}/{label}";

    // Outcome markers (unsupported, errors) are never labels, so they stay unmapped and count as misses.
    static Dictionary<string, string> LabelMapping(IEnumerable<(PluralCase Case, string Actual)> raw) =>
        raw.Where(static pair => !pair.Actual.StartsWith('<'))
            .GroupBy(static pair => LabelKey(pair.Case, pair.Actual))
            .ToDictionary(static group => group.Key, static group => group
                .GroupBy(static pair => pair.Case.Reference ?? string.Empty)
                .OrderByDescending(static categories => categories.Count())
                .ThenBy(static categories => categories.Key, StringComparer.Ordinal)
                .First().Key);
}
