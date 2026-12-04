using System.Collections.Concurrent;
using System.Collections.Frozen;

namespace MASS4.Localization;

/// <summary>Validated per-locale snapshots; table mutation cannot alter an already loaded context.</summary>
sealed class LocaleCatalog(MessageFormatter formatter)
{
    readonly ConcurrentDictionary<string, FrozenDictionary<string, CatalogMessage>> _tables =
        new(StringComparer.OrdinalIgnoreCase);

    internal bool HasTables => !_tables.IsEmpty;
    internal IReadOnlyCollection<string> Locales => _tables.Keys.ToArray();

    internal void Add(StringTable table)
    {
        var snapshot = table.Entries.ToFrozenDictionary(entry => entry.Key, entry =>
            new CatalogMessage(entry.Key, formatter.Prepare(entry.Source),
                entry.Translation is null ? null : formatter.Prepare(entry.Translation)), StringComparer.Ordinal);
        _tables[table.Locale] = snapshot;
    }

    internal void Clear() => _tables.Clear();

    internal CatalogMessage? Find(string locale, string key) =>
        _tables.TryGetValue(locale, out var table) ? table.GetValueOrDefault(key) : null;
}

sealed record CatalogMessage(string Key, PreparedMessage Source, PreparedMessage? Translation);
sealed record ResolvedMessage(PreparedMessage Pattern, string Locale);
