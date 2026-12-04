namespace MASS4.LocalizationComparison;

/// <summary>A corpus file: a description and its cases, in the order they are reported.</summary>
/// <typeparam name="TCase">The case shape the file holds.</typeparam>
public sealed class CorpusFile<TCase>
{
    /// <summary>What the file covers and where its cases came from.</summary>
    public string? Description { get; set; }

    /// <summary>Where <c>reference</c> expectations came from, when the file carries any.</summary>
    public string? ReferenceSource { get; set; }

    /// <summary>The cases.</summary>
    public List<TCase> Cases { get; set; } = [];
}

/// <summary>Fields every corpus case shares: identity and an optional expected reference.</summary>
public abstract class CorpusCase
{
    /// <summary>Unique, stable case identifier within its file.</summary>
    public string Id { get; set; } = string.Empty;

    /// <summary>Where the pattern is used or why it was added.</summary>
    public string? Origin { get; set; }

    /// <summary>The output an ICU MessageFormat 1 / CLDR-correct implementation produces, when it differs in
    /// kind.</summary>
    public string? Reference { get; set; }

    /// <summary>The reference category this case documents, such as <c>F1</c>.</summary>
    public string? Finding { get; set; }

    /// <summary>Free-form classification used to filter reports.</summary>
    public List<string>? Tags { get; set; }

    /// <summary>The thread culture during the call; invariant when absent.</summary>
    public string? Culture { get; set; }
}

/// <summary>One message formatted once: pattern, locale, plural count, named values and the thread culture.</summary>
public sealed class FormatCase : CorpusCase
{
    /// <summary>The locale whose plural rules the formatter applies.</summary>
    public string Locale { get; set; } = "en";

    /// <summary>The raw message pattern.</summary>
    public string Message { get; set; } = string.Empty;

    /// <summary>The plural count as decimal text, so trailing zeros (visible fraction digits) survive.</summary>
    public string? Count { get; set; }

    /// <summary>Named values; see <see cref="CorpusValues"/> for the typed-value encoding.</summary>
    public Dictionary<string, JsonElement>? Values { get; set; }
}

/// <summary>One plural-category lookup: locale, number and cardinal or ordinal kind.</summary>
public sealed class PluralCase : CorpusCase
{
    /// <summary>The BCP-47 locale.</summary>
    public string Locale { get; set; } = "en";

    /// <summary>The number as decimal text, so visible fraction digits survive.</summary>
    public string Number { get; set; } = "0";

    /// <summary><c>cardinal</c> or <c>ordinal</c>.</summary>
    public string Kind { get; set; } = "cardinal";
}

/// <summary>A string-table entry in a <see cref="PipelineCase"/>.</summary>
public sealed class PipelineEntry
{
    /// <summary>The key.</summary>
    public string Key { get; set; } = string.Empty;

    /// <summary>The English source.</summary>
    public string Source { get; set; } = string.Empty;

    /// <summary>The translation, if any.</summary>
    public string? Translation { get; set; }

    /// <summary>Per-category plural variants keyed by lower-case CLDR category name.</summary>
    public Dictionary<string, string>? Plurals { get; set; }
}
