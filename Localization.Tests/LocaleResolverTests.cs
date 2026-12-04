namespace MASS4.Localization.Tests;

/// <summary>Project locale graphs keep explicit overrides ahead of standards and never inject English.</summary>
public class LocaleResolverTests
{
    /// <summary>Every explicit branch precedes implicit parents, including a second configured edge.</summary>
    [Fact]
    public void ExplicitEdgesPrecedeAllPresetBranches()
    {
        var resolver = new LocaleResolver(new LocaleFallbackOptions("zh")
        {
            Edges = new Dictionary<string, IReadOnlyList<string>> { ["pt-PT"] = ["pt-BR", "fr"] },
        });
        Assert.Equal(new[] { "pt-PT", "pt-BR", "fr", "pt", "zh" }, resolver.GetFallbackChain("pt-PT"));
    }

    /// <summary>RFC lookup removes dangling singleton extensions while preserving script fallback.</summary>
    [Theory]
    [InlineData("zh-Hant-TW", "zh-Hant,zh")]
    [InlineData("de-DE-u-co-phonebk", "de-DE-u-co,de-DE,de")]
    [InlineData("x-private", "")]
    public void RfcLookupHasCorrectBoundaries(string locale, string parents)
    {
        var resolver = new LocaleResolver(new LocaleFallbackOptions(locale));
        var expected = new[] { locale }.Concat(parents.Split(',', StringSplitOptions.RemoveEmptyEntries));
        Assert.Equal(expected, resolver.GetFallbackChain(locale));
    }

    /// <summary>Explicit cycles fail configuration rather than hanging on a missing key.</summary>
    [Fact]
    public void ExplicitCyclesAreRejected()
    {
        var options = new LocaleFallbackOptions("zh")
        {
            Edges = new Dictionary<string, IReadOnlyList<string>> { ["fr"] = ["de"], ["de"] = ["fr"] },
        };
        Assert.Throws<ArgumentException>(() => new LocaleResolver(options));
    }

    /// <summary>Shared destinations are deduplicated without being mistaken for cycles.</summary>
    [Fact]
    public void DiamondEdgesRemainValidAndImmutable()
    {
        var targets = new List<string> { "fr", "de" };
        var resolver = new LocaleResolver(new LocaleFallbackOptions("zh")
        {
            Preset = LocaleFallbackPreset.None,
            Edges = new Dictionary<string, IReadOnlyList<string>>
            {
                ["pt"] = targets,
                ["fr"] = ["it"],
                ["de"] = ["it"],
            },
        });
        targets.Clear();
        Assert.Equal(new[] { "pt", "fr", "it", "de", "zh" }, resolver.GetFallbackChain("pt"));
        Assert.Throws<NotSupportedException>(() => ((IList<string>)resolver.GetFallbackChain("pt")).Add("en"));
    }

    /// <summary>CLDR mappings use the selected versioned profile and can be overridden explicitly.</summary>
    [Fact]
    public void CldrPresetsAndOverridesUsePinnedData()
    {
        var data = new CldrLocaleData();
        Assert.Equal("48.1", data.Version);
        Assert.Equal("pt-PT", data.GetParent("PT_ao"));
        Assert.Equal("zh-Hant-TW", data.GetLikelyLocale("zh-TW"));
        Assert.Null(data.GetParent("zz"));
        var resolver = new LocaleResolver(new LocaleFallbackOptions("zh")
        {
            Preset = LocaleFallbackPreset.Cldr,
            Edges = new Dictionary<string, IReadOnlyList<string>> { ["pt-AO"] = ["pt"] },
        }, data);
        Assert.Equal("pt", resolver.GetFallbackChain("pt-AO")[1]);
        Assert.Contains("zh-Hant", resolver.GetFallbackChain("zh-TW"));
        Assert.Contains("es-419", resolver.GetFallbackChain("es-AR"));
    }

    /// <summary>Missing profiles, malformed tags and invalid preset choices fail explicitly.</summary>
    [Fact]
    public void InvalidConfigurationDoesNotInventDefaults()
    {
        Assert.Throws<ArgumentException>(() => new LocaleResolver(new LocaleFallbackOptions("")));
        Assert.Throws<ArgumentException>(() => new LocaleResolver(new LocaleFallbackOptions("en--US")));
        Assert.Throws<ArgumentException>(() => new LocaleResolver(new LocaleFallbackOptions("en bad")));
        Assert.Throws<ArgumentException>(() => new LocaleResolver(new LocaleFallbackOptions("en-123456789")));
        Assert.Throws<ArgumentException>(() => new LocaleResolver(new LocaleFallbackOptions("zh")
        { Preset = LocaleFallbackPreset.Cldr }));
        Assert.Throws<ArgumentOutOfRangeException>(() => new LocaleResolver(new LocaleFallbackOptions("zh")
        { Preset = (LocaleFallbackPreset)999 }));
    }
}
