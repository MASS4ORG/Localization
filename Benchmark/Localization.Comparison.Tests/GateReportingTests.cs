namespace MASS4.LocalizationComparison.Tests;

/// <summary>Scoring and summaries preserve the meaning of candidate results.</summary>
public class GateReportingTests
{
    /// <summary>Summaries distinguish eliminated, passing and absent axes and show each available result.</summary>
    [Theory]
    [InlineData(true, ": ELIMINATED")]
    [InlineData(false, ": passes the gate")]
    [InlineData(null, "")]
    public void SummaryReportsVerdictsAndAvailableAxes(bool? eliminated, string verdict)
    {
        var results = new GateResults("candidate", "package", null, [],
            [new("G1", "passed", true, 1, 1, []), new("G2", "failed", true, 1, 0, []),
                new("G3", "recorded", false, 1, 0, [])], eliminated, null,
            new(3, 2, 1, 2, []), new(4, 3, 2, 1, [], null),
            [new("B1", "passed", true, []), new("B2", "failed", false, [])], new(3, 2, 1, []));

        var summary = GateRunner.Summarize(results);
        Assert.Contains($"candidate (package){verdict}\n", summary.Replace("\r\n", "\n"));
        Assert.Contains("G1 pass 1/1 passed", summary);
        Assert.Contains("G2 FAIL 0/1 failed", summary);
        Assert.Contains("G3 miss 0/1 recorded", summary);
        Assert.Contains("plurals: cardinal 3/4, ordinal 1/2", summary);
        Assert.Contains("engine: 2 unchanged, 1 rewritten, 2/3 as intended", summary);
        Assert.Contains("B1 pass passed", summary);
        Assert.Contains("B2 FAIL failed", summary);
        Assert.Contains("pipeline: reference 1/2", summary);

        var empty = results with { Gate = [], Engine = null, Plurals = null, AxisB = null, Pipeline = null };
        Assert.Equal($"candidate (package){verdict}{Environment.NewLine}", GateRunner.Summarize(empty));
    }

    /// <summary>Labels map per locale and kind by majority, with deterministic ties and unmapped errors.</summary>
    [Fact]
    public void PluralLabelsUseMostFrequentCategoryAndKeepErrors()
    {
        var corpus = new Corpus
        {
            FormatFiles = new Dictionary<string, CorpusFile<FormatCase>>(),
            PipelineFileContent = new(),
            PluralFile = new()
            {
                Cases =
            [
                new() { Id = "one", Number = "1", Reference = "one" },
                new() { Id = "other", Number = "2", Reference = "other" },
                new() { Id = "majority", Number = "3", Reference = "other" },
                new() { Id = "ordinal", Number = "1", Kind = "ordinal", Reference = "one" },
                new() { Id = "locale", Number = "1", Locale = "fr", Reference = "few" },
                new() { Id = "tie-one", Number = "1", Locale = "de", Reference = "one" },
                new() { Id = "tie-other", Number = "2", Locale = "de", Reference = "other" },
                new() { Id = "error", Number = "4", Reference = "other" },
            ]
            },
        };
        var score = GateScoring.Plurals(new Labels(), corpus, true);
        Assert.Equal("other", score.Summary.LabelMapping!["en/cardinal/form"]);
        Assert.Equal("one", score.Summary.LabelMapping["en/ordinal/form"]);
        Assert.Equal("few", score.Summary.LabelMapping["fr/cardinal/form"]);
        Assert.Equal("one", score.Summary.LabelMapping["de/cardinal/form"]);
        Assert.DoesNotContain("en/cardinal/<unsupported>", score.Summary.LabelMapping.Keys);
        Assert.Equal(4, score.Summary.CardinalMet);
        Assert.Equal(1, score.Summary.OrdinalMet);
        Assert.Equal(Outcome.Unsupported, Assert.Single(score.Outcomes, x => x.Id == "error").Actual);
    }

    /// <summary>Native rewrites preserve literal braces and pass positional values in each syntax.</summary>
    [Theory]
    [InlineData(NativeSyntax.Icu, "A {0} {x} {1}")]
    [InlineData(NativeSyntax.Fluent, "msg = A { $p0 } {\"{\"}x{\"}\"} { $p1 }")]
    [InlineData(NativeSyntax.SmartFormat, "A {p0} \\{x\\} {p1}")]
    [InlineData(NativeSyntax.Rosetta, "A {{p0}} {x} {{p1}}")]
    public void ConvertPlainRewritesPlaceholdersAndBraces(string syntax, string expected)
    {
        var (entry, values) = NativeSyntax.ConvertPlain(syntax, "A {0} {x} {1}");
        Assert.Equal(expected, entry.Pattern);
        Assert.Equal(NativeSyntax.FirstArgument, values[syntax == NativeSyntax.Icu ? "0" : "p0"]);
        Assert.Equal(NativeSyntax.SecondArgument, values[syntax == NativeSyntax.Icu ? "1" : "p1"]);
        Assert.Equal(syntax == NativeSyntax.Rosetta ? "get" : null, entry.Call);
    }

    /// <summary>An unknown syntax fails instead of producing an invalid rewrite.</summary>
    [Fact]
    public void ConvertPlainRejectsUnknownSyntax() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => NativeSyntax.ConvertPlain("unknown", "text"));

    /// <summary>A non-ICU candidate must supply an explicit plural lookup.</summary>
    [Fact]
    public async Task NonIcuFormatterRequiresPluralLookup()
    {
        var directory = CorpusJson.DefaultDirectory;
        var candidate = new GateCandidate("test", "test")
        {
            Formatter = new Formatter { Syntax = NativeSyntax.SmartFormat },
        };

        var error = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            GateRunner.EvaluateAsync(candidate, Corpus.Load(directory), directory));

        Assert.Contains("a non-ICU formatter must expose its plural lookup", error.Message);
    }

    /// <summary>Native edge entries distinguish missing, inexpressible and formatted cases.</summary>
    [Fact]
    public void EdgeUsesNativeEntryAndRejectsMissingCases()
    {
        var formatter = new Formatter();
        var item = new FormatCase { Id = "item", Message = "original", Count = "2", Reference = "native" };
        var file = new NativeFile();
        Assert.Throws<InvalidDataException>(() => GateRunner.Edge(formatter, file, item));
        file.Cases[item.Id] = null;
        Assert.Equal(Outcome.Inexpressible, GateRunner.Edge(formatter, file, item).Actual);
        file.Cases[item.Id] = new NativeEntry { Pattern = "native" };
        Assert.True(GateRunner.Edge(formatter, file, item).Met);
        Assert.Equal("original", GateRunner.Edge(formatter, null, item).Actual);
    }

    /// <summary>Pipeline and differential reports count only cases with references and list failures.</summary>
    [Fact]
    public void PipelineReportsReferenceFailures()
    {
        var corpus = new Corpus
        {
            FormatFiles = new Dictionary<string, CorpusFile<FormatCase>>(),
            PluralFile = new(),
            PipelineFileContent = new()
            {
                Cases =
            [
                new() { Id = "pass", Reference = "actual" },
                new() { Id = "fail", Reference = "expected" },
                new() { Id = "unscored" },
            ]
            },
        };
        var backend = new Backend();
        var result = GateRunner.Pipeline(backend, corpus);
        Assert.Equal(3, result.Total);
        Assert.Equal(2, result.WithReference);
        Assert.Equal(1, result.Met);
        Assert.Contains("fail", Assert.Single(result.Failures));
        var report = DifferentialHarness.Run(backend, corpus);
        Assert.Contains("3 cases, 1 reference mismatches, reference 1/2", report.Summarize());
        Assert.Contains("pipeline.json#fail", report.Summarize());
        Assert.DoesNotContain("pipeline.json#fail", report.Summarize(0));
    }

    /// <summary>The runner writes a result and summary into the requested directory.</summary>
    [Fact]
    public async Task RunnerWritesResults()
    {
        var directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        try
        {
            using var output = new StringWriter();
            Assert.Equal(0, await GateRunner.RunAsync(new GateCandidate("empty", "test"), [directory], output));
            Assert.True(File.Exists(Path.Combine(directory, "empty.json")));
            Assert.Contains("empty (test)", output.ToString());
        }
        finally
        {
            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, true);
            }
        }
    }

    /// <summary>The default output directory is found from the built runner's location.</summary>
    [Fact]
    public async Task RunnerFindsDefaultResultsDirectory()
    {
        using var output = new StringWriter();
        Assert.Equal(0, await GateRunner.RunAsync(new GateCandidate("empty", "test"), [], output));
        var path = output.ToString().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)
            .Last()["wrote ".Length..];
        try
        {
            Assert.True(File.Exists(path));
            Assert.Equal("empty.json", Path.GetFileName(path));
        }
        finally
        {
            Directory.Delete(Path.GetDirectoryName(path)!, true);
        }
    }

    sealed class Backend : IBackendCandidate
    {
        public string Name => "backend";
        public string Resolve(PipelineCase pipeline) => "actual";
    }

    sealed class Formatter : IFormatterCandidate
    {
        public string Name => "formatter";
        public string Syntax { get; init; } = NativeSyntax.Icu;
        public string Format(string message, string locale, decimal? count, IReadOnlyDictionary<string, object?>? values) =>
            message;
    }

    sealed class Labels : IPluralCandidate
    {
        public string Name => "labels";
        public string Category(string locale, decimal number, bool ordinal) =>
            number is 4 ? Outcome.Unsupported : "form";
    }
}
