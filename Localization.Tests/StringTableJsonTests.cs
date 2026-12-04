using System.Text.Json;

namespace MASS4.Localization.Tests;

/// <summary>Persisted tables keep ICU patterns, translator metadata and distinct absence states.</summary>
public class StringTableJsonTests
{
    /// <summary>JSON round trips preserve patterns and empty/null semantics.</summary>
    [Fact]
    public void RoundTripPreservesEntries()
    {
        var table = new StringTable("zh");
        table.Add(new StringTableEntry { Key = "empty", Source = "source", Translation = "", Note = "note", State = "review" });
        table.Add(new StringTableEntry { Key = "null", Source = "{count, plural, other {#}}" });
        var result = StringTableJson.Load(StringTableJson.Save(table));
        Assert.Equal("zh", result.Locale);
        Assert.Equal(table.Entries, result.Entries);
        var context = new LocaleService("zh");
        context.AddTable(result);
        Assert.Equal("", context.Translate("empty"));
    }

    /// <summary>Existing capitalized property spelling remains readable, with default workflow state.</summary>
    [Fact]
    public void ReadsCaseInsensitivePropertiesAndComments()
    {
        var table = StringTableJson.Load("""
            { /* table */ "Locale":"pt-BR", "Entries":[{"Key":"k","Source":"source"}] }
            """);
        Assert.Equal("new", Assert.Single(table.Entries).State);
        Assert.Empty(StringTableJson.Load("{\"locale\":\"zh\"}").Entries);
    }

    /// <summary>Malformed documents and unsupported plural dictionaries cannot silently discard translations.</summary>
    [Theory]
    [InlineData("null")]
    [InlineData("{}")]
    [InlineData("{\"locale\":\"zh\",\"entries\":null}")]
    [InlineData("{\"locale\":\"zh\",\"entries\":[null]}")]
    [InlineData("{\"locale\":\"zh\",\"entries\":[{\"key\":\"k\"}]}")]
    [InlineData("{\"locale\":\"zh\",\"entries\":[{\"source\":\"s\"}]}")]
    [InlineData("{\"locale\":\"zh\",\"entries\":[{\"key\":\"k\",\"source\":\"s\",\"plurals\":{}}]}")]
    public void RejectsInvalidOrUnsupportedData(string json) =>
        Assert.Throws<JsonException>(() => StringTableJson.Load(json));

    /// <summary>Save writes the current interchange format version.</summary>
    [Fact]
    public void SaveWritesCurrentFormatVersion()
    {
        var json = StringTableJson.Save(new StringTable("zh"));
        Assert.Contains("\"formatVersion\": 1", json);
    }

    /// <summary>Legacy tables without a version and tables with version one load.</summary>
    [Theory]
    [InlineData("{\"locale\":\"zh\"}")]
    [InlineData("{\"formatVersion\":1,\"locale\":\"zh\"}")]
    public void ReadsLegacyAndCurrentFormat(string json) =>
        Assert.Equal("zh", StringTableJson.Load(json).Locale);

    /// <summary>Null, zero, negative and future format versions are rejected.</summary>
    [Theory]
    [InlineData("{\"formatVersion\":null,\"locale\":\"zh\"}")]
    [InlineData("{\"formatVersion\":0,\"locale\":\"zh\"}")]
    [InlineData("{\"formatVersion\":-1,\"locale\":\"zh\"}")]
    [InlineData("{\"formatVersion\":2,\"locale\":\"zh\"}")]
    public void RejectsUnsupportedFormatVersion(string json) =>
        Assert.Throws<JsonException>(() => StringTableJson.Load(json));

    /// <summary>Omitted translation remains a null translation.</summary>
    [Fact]
    public void ReadsOmittedTranslation()
    {
        var json = "{\"locale\":\"zh\",\"entries\":[{\"key\":\"k\",\"source\":\"source\"}]}";
        Assert.Null(Assert.Single(StringTableJson.Load(json).Entries).Translation);
    }
}
