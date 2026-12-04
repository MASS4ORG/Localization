
namespace MASS4.Localization.Tests;

/// <summary>Locale contexts resolve catalog policy before formatting, without ambient or process-global locale state.</summary>
public class LocaleServiceTests
{
    /// <summary>Project switches update fallback policy while retaining the context and its subscribers.</summary>
    [Fact]
    public void ReconfigurationReplacesPolicyAtomically()
    {
        var context = new LocaleService("en");
        context.AddTable(Table("en", "English"));
        context.AddTable(Table("zh", "Chinese"));
        context.SetLocale("de");
        var generation = context.Generation;
        context.ConfigureFallback(new LocaleFallbackOptions("zh"));
        Assert.Equal("zh", context.DefaultLocale);
        Assert.Equal("de", context.ActiveLocale);
        Assert.NotEqual(generation, context.Generation);
        Assert.Equal("Chinese", context.Translate("k"));
        Assert.Throws<ArgumentException>(() => context.ConfigureFallback(new LocaleFallbackOptions("en")
        {
            Edges = new Dictionary<string, IReadOnlyList<string>> { ["en"] = ["en"] },
        }));
        Assert.Equal("zh", context.DefaultLocale);
        var changes = new List<string>();
        context.LocaleChanged += changes.Add;
        context.SetLocale("zh");
        Assert.Equal(new[] { "zh" }, changes);
    }

    /// <summary>Two contexts retain distinct catalogs/locales across an asynchronous thread hop.</summary>
    [Fact]
    public async Task ContextsSurviveAwaitIndependently()
    {
        var shell = Service("en", "pt-BR");
        var project = Service("zh", "fr");
        shell.AddTable(Table("pt-BR", "shell"));
        project.AddTable(Table("fr", "project"));
        Assert.Equal("pt-BR", shell.ActiveLocale);
        Assert.Equal("fr", project.ActiveLocale);
        var result = await Task.Run(() => (shell.Translate("k"), project.Translate("k")),
            TestContext.Current.CancellationToken);
        Assert.Equal(("shell", "project"), result);
        shell.SetLocale("en");
        Assert.Equal("project", project.Translate("k"));
        Assert.Equal("zh", project.DefaultLocale);
    }


    /// <summary>Absent keys never reach English unless English was explicitly configured.</summary>
    [Fact]
    public void ProjectDefaultIsExplicit()
    {
        var context = Service("zh", "de");
        context.AddTable(Table("en", "English"));
        Assert.Equal("k", context.Translate("k"));
        context.AddTable(Table("zh", "ä¸­æ–‡"));
        Assert.Equal("ä¸­æ–‡", context.Translate("k"));
    }

    /// <summary>Fallback translation and caller fallback both format in the supplying/source locale.</summary>
    [Fact]
    public void ResolutionPrecedesFormatting()
    {
        var context = Service("en", "pl");
        context.AddTable(Table("en", "{count, plural, one {# file} other {# files}}"));
        Assert.Equal("1 file", context.Translate("k", count: 1));
        context.ClearTables();
        Assert.Equal("1 file", context.Translate("missing",
            "{count, plural, one {# file} other {# files}}", 1));
        Assert.Equal("42", context.Format("missing", new Dictionary<string, object?> { ["value"] = 42 }, "{value}"));
        Assert.Equal("source", context.TranslateSource("source"));
    }

    /// <summary>Empty, null and absent translations follow independent policies.</summary>
    [Fact]
    public void AbsenceStatesRemainDistinct()
    {
        var context = Service("en", "fr");
        context.AddTable(Table("en", "fallback"));
        var french = new StringTable("fr");
        french.Add(new StringTableEntry { Key = "k", Source = "source", Translation = "" });
        french.Add(new StringTableEntry { Key = "null", Source = "source" });
        context.AddTable(french);
        Assert.Equal("", context.Translate("k"));
        Assert.Equal("null", context.Translate("null"));
        Assert.Equal("absent", context.Translate("absent"));
        var source = Service("en", "fr", new CatalogPolicies
        { Empty = EmptyTranslationPolicy.UseSource, Untranslated = UntranslatedEntryPolicy.UseSource });
        source.AddTable(french);
        Assert.Equal("source", source.Translate("k"));
        Assert.Equal("source", source.Translate("null"));
        var continued = Service("en", "fr", new CatalogPolicies { Empty = EmptyTranslationPolicy.ContinueFallback });
        continued.AddTable(french);
        continued.AddTable(Table("en", "fallback"));
        Assert.Equal("fallback", continued.Translate("k"));
    }

    /// <summary>Strict policy failures preserve the specific absence kind for callers.</summary>
    [Theory]
    [InlineData(LocalizationLookupKind.Empty)]
    [InlineData(LocalizationLookupKind.Untranslated)]
    [InlineData(LocalizationLookupKind.Missing)]
    public void StrictPoliciesReportTheState(LocalizationLookupKind kind)
    {
        var context = Service("en", "fr", new CatalogPolicies
        {
            Empty = EmptyTranslationPolicy.Throw,
            Untranslated = UntranslatedEntryPolicy.Throw,
            Missing = MissingEntryPolicy.Throw,
        });
        if (kind != LocalizationLookupKind.Missing)
        {
            var table = new StringTable("fr");
            table.Add(new StringTableEntry
            {
                Key = "k",
                Source = "source",
                Translation = kind == LocalizationLookupKind.Empty ? "" : null
            });
            context.AddTable(table);
        }

        var exception = Assert.Throws<LocalizationLookupException>(() => context.Translate("k", "fallback"));
        Assert.Equal(kind, exception.Kind);
        Assert.Equal("k", exception.Key);
        Assert.Equal("fr", exception.Locale);
    }

    /// <summary>Catalog preparation is atomic, case-sensitive and independent of later builder mutation.</summary>
    [Fact]
    public void CatalogsValidateAndSnapshotAtLoad()
    {
        var context = Service("en", "en");
        var table = Table("en", "loaded");
        context.AddTable(table);
        table.Add(new StringTableEntry { Key = "k", Translation = "changed" });
        Assert.Equal("loaded", context.Translate("k"));
        Assert.Equal("K", context.Translate("K"));
        var damaged = Table("en", "{unclosed");
        Assert.Throws<MessageFormatterException>(() => context.AddTable(damaged));
        Assert.Equal("loaded", context.Translate("k"));
        Assert.True(context.HasTables);
        Assert.Equal(new[] { "en" }, context.AvailableLocales);
        var generation = context.Generation;
        context.ClearTables();
        Assert.False(context.HasTables);
        Assert.NotEqual(generation, context.Generation);
    }

    /// <summary>Locale changes and runtime diagnostics remain observable per context.</summary>
    [Fact]
    public void ChangesAndDiagnosticsAreLocal()
    {
        var context = new LocaleService("en");
        var changes = new List<string>();
        var diagnostics = new List<MessageDiagnostic>();
        context.LocaleChanged += changes.Add;
        context.Diagnostic += diagnostics.Add;
        Assert.True(context.SetLocale("PT_br"));
        Assert.False(context.SetLocale("pt-BR"));
        Assert.Equal(new[] { "pt-BR" }, changes);
        Assert.Equal("{name}", context.Translate("missing", "{name}"));
        Assert.Equal("name", Assert.Single(diagnostics).Argument);
        Assert.Throws<ArgumentOutOfRangeException>(() => Service("en", "en",
            new CatalogPolicies { Empty = (EmptyTranslationPolicy)999 }));
        Assert.Throws<ArgumentException>(() => new StringTable("en").Add(new StringTableEntry()));
    }

    /// <summary>Explicit edges precede structural inheritance and CLDR presets remain overridable.</summary>
    [Fact]
    public void ExplicitEdgesOverridePresets()
    {
        var context = new LocaleService(new LocaleFallbackOptions("en")
        {
            InitialLocale = "pt-PT",
            Preset = LocaleFallbackPreset.Rfc4647,
            Edges = new Dictionary<string, IReadOnlyList<string>> { ["pt-PT"] = ["pt-BR"] },
        });
        context.AddTable(Table("pt", "structural"));
        context.AddTable(Table("pt-BR", "explicit"));
        Assert.Equal("explicit", context.Translate("k"));
    }

    static LocaleService Service(string fallback, string initial, CatalogPolicies? policies = null) =>
        new(new LocaleFallbackOptions(fallback) { InitialLocale = initial }, policies: policies);

    static StringTable Table(string locale, string text)
    {
        var table = new StringTable(locale);
        table.Add(new StringTableEntry { Key = "k", Source = text, Translation = text });
        return table;
    }

}
