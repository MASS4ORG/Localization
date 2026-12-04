namespace MASS4.Localization;

/// <summary>A locale-tagged builder for stable, case-sensitive localization keys.</summary>
public sealed class StringTable
{
    readonly Dictionary<string, StringTableEntry> _entries = new(StringComparer.Ordinal);

    /// <summary>Creates a table for an explicit locale.</summary>
    public StringTable(string locale) => Locale = LocaleTag.Normalize(locale);

    /// <summary>The locale whose translations this table contains.</summary>
    public string Locale { get; }

    /// <summary>The authored entries in insertion order.</summary>
    public IReadOnlyCollection<StringTableEntry> Entries => _entries.Values;

    /// <summary>Adds or replaces an immutable entry by its exact key.</summary>
    public void Add(StringTableEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        ArgumentException.ThrowIfNullOrWhiteSpace(entry.Key);
        ArgumentNullException.ThrowIfNull(entry.Source);
        _entries[entry.Key] = entry;
    }
}

/// <summary>One message pattern, with translation absence distinct from an intentionally empty translation.</summary>
public sealed record StringTableEntry
{
    /// <summary>The stable case-sensitive identifier.</summary>
    public string Key { get; init; } = string.Empty;
    /// <summary>The authored message in the configured project source locale.</summary>
    public string Source { get; init; } = string.Empty;
    /// <summary>The translated pattern; null means untranslated and empty means intentionally empty.</summary>
    public string? Translation { get; init; }
    /// <summary>Translator context.</summary>
    public string? Note { get; init; }
    /// <summary>Translator workflow metadata, independent of runtime absence/empty policies.</summary>
    public string State { get; init; } = "new";
}
