namespace MASS4.LocalizationComparison;

/// <summary>Runs one candidate through the correctness gate and writes <c>results/&lt;name&gt;.json</c>.</summary>
public static class GateRunner
{
    /// <summary>The corpus file holding the engine's messages.</summary>
    public const string EngineFile = "format-engine.json";

    /// <summary>The corpus file holding the i18n edge cases.</summary>
    public const string EdgeFile = "format-edge.json";

    /// <summary>Runs the gate and writes the results file.</summary>
    /// <param name="candidate">The candidate.</param>
    /// <param name="args">Optionally the results directory; defaults to an ignored local results directory.</param>
    /// <param name="output">Where the summary is written; standard output when <c>null</c>.</param>
    /// <returns>The process exit code.</returns>
    public static async Task<int> RunAsync(GateCandidate candidate, string[] args, TextWriter? output = null)
    {
        output ??= Console.Out;
        var corpusDirectory = CorpusJson.DefaultDirectory;
        var results = await EvaluateAsync(candidate, Corpus.Load(corpusDirectory), corpusDirectory);
        var directory = args.Length > 0 ? Path.GetFullPath(args[0]) : DefaultResultsDirectory();
        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, candidate.Name + ".json");
        File.WriteAllText(path, JsonSerializer.Serialize(results, CorpusJson.ReadOptions) + "\n");
        output.Write(Summarize(results));
        output.WriteLine($"wrote {path}");
        return 0;
    }

    /// <summary>Runs every axis the candidate has over the corpus.</summary>
    /// <param name="candidate">The candidate.</param>
    /// <param name="corpus">The corpus.</param>
    /// <param name="corpusDirectory">The corpus directory, for the native-syntax files.</param>
    /// <returns>The results.</returns>
    public static async Task<GateResults> EvaluateAsync(GateCandidate candidate, Corpus corpus, string corpusDirectory)
    {
        var formatter = candidate.Formatter;
        var native = LoadNative(formatter, corpusDirectory);
        var (edge, engine) = FormatCases(formatter, native, corpus);
        var pluralLookup = candidate.Plurals ?? FormatterPluralLookup(candidate.Name, formatter);
        var plurals = pluralLookup is null
            ? null
            : GateScoring.Plurals(pluralLookup, corpus, candidate.PluralOutputIsLabel);
        var axisB = candidate.Backend is null ? null : await AxisBRequirements.RunAsync(candidate.Backend);
        var pipeline = candidate.Pipeline is null ? null : Pipeline(candidate.Pipeline, corpus);
        var gate = Criteria(formatter, edge, plurals, engine);
        return new GateResults(candidate.Name, candidate.Package, formatter?.Syntax, candidate.Notes, gate,
            formatter is null ? null : gate.Any(static criterion => criterion.Eliminating && !criterion.Passed),
            edge, engine, plurals?.Summary, axisB, pipeline);
    }

    static (IReadOnlyList<EdgeResult>? Edge, EngineSummary? Engine) FormatCases(IFormatterCandidate? formatter,
        NativeFile? native, Corpus corpus) => formatter is null
        ? (null, null)
        : (corpus.FormatFiles[EdgeFile].Cases.Select(item => Edge(formatter, native, item)).ToList(),
            Engine(formatter, corpus.FormatFiles[EngineFile].Cases));

    static IReadOnlyList<Criterion> Criteria(IFormatterCandidate? formatter, IReadOnlyList<EdgeResult>? edge,
        PluralScore? plurals, EngineSummary? engine) =>
        formatter is null ? [] : GateScoring.Criteria(edge!, plurals?.Outcomes ?? [], engine!);

    static NativeFile? LoadNative(IFormatterCandidate? formatter, string directory) =>
        formatter is null || formatter.Syntax == NativeSyntax.Icu ? null : NativeSyntax.Load(directory, formatter.Syntax);

    static IPluralCandidate? FormatterPluralLookup(string name, IFormatterCandidate? formatter) => formatter switch
    {
        null => null,
        { Syntax: NativeSyntax.Icu } => new FormatterPlurals(formatter),
        _ => throw new InvalidOperationException(
            $"{name}: a non-ICU formatter must expose its plural lookup."),
    };

    /// <summary>A short text summary of a run.</summary>
    /// <param name="results">The results.</param>
    /// <returns>One line per criterion and requirement.</returns>
    public static string Summarize(GateResults results)
    {
        var text = new StringBuilder().Append(CultureInfo.InvariantCulture, $"{results.Candidate} ({results.Package})");
        text.AppendLine(results.Eliminated switch
        {
            true => ": ELIMINATED",
            false => ": passes the gate",
            null => string.Empty,
        });
        AppendCriteria(text, results.Gate);

        if (results.Plurals is { } plurals)
        {
            text.AppendLine(CultureInfo.InvariantCulture,
                $"  plurals: cardinal {plurals.CardinalMet}/{plurals.CardinalTotal}, " +
                $"ordinal {plurals.OrdinalMet}/{plurals.OrdinalTotal}");
        }

        if (results.Engine is { } engine)
        {
            text.AppendLine(CultureInfo.InvariantCulture,
                $"  engine: {engine.Unchanged} unchanged, {engine.Rewritten} rewritten, " +
                $"{engine.Met}/{engine.Total} as intended");
        }

        foreach (var requirement in results.AxisB ?? [])
        {
            text.AppendLine(CultureInfo.InvariantCulture,
                $"  {requirement.Id} {(requirement.Passed ? "pass" : "FAIL")} {requirement.Title}");
        }

        if (results.Pipeline is { } pipeline)
        {
            text.AppendLine(CultureInfo.InvariantCulture,
                $"  pipeline: reference {pipeline.Met}/{pipeline.WithReference}");
        }

        return text.ToString();
    }

    static void AppendCriteria(StringBuilder text, IReadOnlyList<Criterion> criteria)
    {
        foreach (var criterion in criteria)
        {
            var verdict = criterion.Passed ? "pass" : criterion.Eliminating ? "FAIL" : "miss";
            text.AppendLine(CultureInfo.InvariantCulture,
                $"  {criterion.Id} {verdict} {criterion.Met}/{criterion.Total} {criterion.Title}");
        }

    }

    /// <summary>
    /// Formats one edge case. ICU candidates get the corpus message; others get their <c>corpus/native/</c> entry,
    /// where a missing id is an authoring error and <c>null</c> is <see cref="Outcome.Inexpressible"/>. The count is
    /// also offered as the <c>count</c> value, as a call site passing one argument bag would.
    /// </summary>
    /// <param name="formatter">The formatter.</param>
    /// <param name="native">The native corpus, or <c>null</c> for ICU.</param>
    /// <param name="item">The case.</param>
    /// <returns>The result.</returns>
    public static EdgeResult Edge(IFormatterCandidate formatter, NativeFile? native, FormatCase item)
    {
        var count = CorpusValues.ParseCount(item.Count);
        string? pattern = null;
        string actual;
        if (native is null)
        {
            actual = DifferentialHarness.InCulture(item.Culture, () =>
                formatter.Format(item.Message, item.Locale, count, WithCount(CorpusValues.Decode(item.Values), count)));
        }
        else if (!native.Cases.TryGetValue(item.Id, out var entry))
        {
            throw new InvalidDataException($"Native corpus '{formatter.Syntax}' has no entry for '{item.Id}'.");
        }
        else if (entry is null)
        {
            actual = Outcome.Inexpressible;
        }
        else
        {
            pattern = entry.Pattern ?? string.Join(" | ",
                entry.Variants?.Select(static pair => $"{pair.Key}: {pair.Value}") ?? []);
            var values = WithCount(CorpusValues.Decode(entry.Values ?? item.Values), count);
            actual = DifferentialHarness.InCulture(item.Culture,
                () => FormatNative(formatter, entry, item.Locale, count, values));
        }

        var text = NativeSyntax.StripIsolation(actual);
        return new EdgeResult(item.Id, item.Locale, item.Tags ?? [], item.Finding, pattern, actual, item.Reference,
            item.Reference is null ? null : text == item.Reference, text != actual);
    }

    /// <summary>Renders the engine messages in the candidate's syntax and compares them with the call sites'
    /// intent.</summary>
    /// <param name="formatter">The formatter.</param>
    /// <param name="cases">The engine cases.</param>
    /// <returns>Migration accounting and intent results.</returns>
    public static EngineSummary Engine(IFormatterCandidate formatter, IReadOnlyList<FormatCase> cases)
    {
        var unchanged = 0;
        var met = 0;
        var failures = new List<string>();
        foreach (var item in cases)
        {
            var (entry, values) = NativeSyntax.ConvertPlain(formatter.Syntax, item.Message);
            if (NativeSyntax.Body(formatter.Syntax, entry.Pattern!) == item.Message)
            {
                unchanged++;
            }

            var actual = DifferentialHarness.InCulture(item.Culture,
                () => FormatNative(formatter, entry, item.Locale, null, values));
            var intent = NativeSyntax.Intent(item.Message);
            if (NativeSyntax.StripIsolation(actual) == intent)
            {
                met++;
            }
            else
            {
                failures.Add($"{item.Id}: «{actual}» ≠ «{intent}»");
            }
        }

        return new EngineSummary(cases.Count, unchanged, cases.Count - unchanged, met, failures);
    }

    /// <summary>Resolves the locale lookup cases and scores it against the references.</summary>
    /// <param name="backend">The locale resolver.</param>
    /// <param name="corpus">The corpus.</param>
    /// <returns>The summary.</returns>
    public static PipelineSummary Pipeline(IBackendCandidate backend, Corpus corpus)
    {
        var report = DifferentialHarness.Run(backend, corpus);
        var withReference = report.Results.Count(static result => result.Case.Reference is not null);
        var failures = report.ReferenceFailures.Select(static result =>
            $"{result.Case.Id}: «{result.Actual}» ≠ «{result.Case.Reference}»").ToList();
        return new PipelineSummary(report.Results.Count, withReference, withReference - failures.Count, failures);
    }

    static string FormatNative(IFormatterCandidate formatter, NativeEntry entry, string locale, decimal? count,
        IReadOnlyDictionary<string, object?>? values) =>
        formatter is INativeFormatterCandidate native
            ? native.Format(entry, locale, count, values)
            : formatter.Format(entry.Pattern ?? throw new InvalidDataException("A pattern formatter needs a pattern."),
                locale, count, values);

    static Dictionary<string, object?>? WithCount(Dictionary<string, object?>? values, decimal? count)
    {
        if (count is null)
        {
            return values;
        }

        values ??= [];
        values.TryAdd("count", count);
        return values;
    }

    static string DefaultResultsDirectory()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory);
            directory is not null;
            directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "Localization.slnx")))
            {
                return Path.Combine(directory.FullName, ".local", "comparison", Guid.NewGuid().ToString("N"));
            }
        }

        throw new DirectoryNotFoundException(
            "No Localization.slnx above the runner; pass the results directory.");
    }
}
