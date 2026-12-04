namespace MASS4.LocalizationComparison;

/// <summary>
/// One key resolved end to end the way engine call sites do it: tables are loaded, a locale is selected, the key is
/// translated, and the result is optionally passed through
/// <see cref="string.Format(IFormatProvider, string, object[])"/>.
/// </summary>
public sealed class PipelineCase : CorpusCase
{
    /// <summary>Tables to load, keyed by locale.</summary>
    public Dictionary<string, List<PipelineEntry>> Tables { get; set; } = [];

    /// <summary>The service's default locale.</summary>
    public string DefaultLocale { get; set; } = "en";

    /// <summary>The locale selected before translating.</summary>
    public string ActiveLocale { get; set; } = "en";

    /// <summary>The key looked up.</summary>
    public string Key { get; set; } = string.Empty;

    /// <summary>The fallback passed to <c>Translate</c>; call sites that pass the source pass it here.</summary>
    public string? Fallback { get; set; }

    /// <summary>The plural count as decimal text.</summary>
    public string? Count { get; set; }

    /// <summary>Positional arguments a call site applies with <c>string.Format</c> after translating.</summary>
    public List<string>? FormatArgs { get; set; }
}
