using System.Text.Json;
using System.Text.Json.Serialization;

namespace MASS4.Localization;

/// <summary>Source-generated JSON interchange for ICU message tables, preserving null and empty translations.</summary>
public static partial class StringTableJson
{
    const int CurrentFormatVersion = 1;
    static readonly TableJsonContext Context = new(new JsonSerializerOptions
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
    });

    /// <summary>Loads an explicitly tagged table; unsupported fields, including category dictionaries, fail explicitly.</summary>
    public static StringTable Load(string json)
    {
        ArgumentNullException.ThrowIfNull(json);
        var dto = JsonSerializer.Deserialize(json, Context.TableDto)
            ?? throw new JsonException("A string table must be an object.");
        if (dto.FormatVersion != CurrentFormatVersion)
        {
            throw new JsonException($"Unsupported string table format version: {dto.FormatVersion}.");
        }
        var table = new StringTable(dto.Locale ?? throw new JsonException("A string table requires a locale."));
        foreach (var entry in dto.Entries ?? throw new JsonException("Entries cannot be null."))
        {
            table.Add(ReadEntry(entry));
        }

        return table;
    }

    static StringTableEntry ReadEntry(EntryDto? entry)
    {
        if (entry?.Key is null || entry.Source is null)
        {
            throw new JsonException("A string table entry requires key and source text.");
        }

        return new StringTableEntry
        {
            Key = entry.Key,
            Source = entry.Source,
            Translation = entry.Translation,
            Note = entry.Note,
            State = entry.State ?? "new",
        };
    }

    /// <summary>Serializes message patterns and translator metadata without collapsing absence states.</summary>
    public static string Save(StringTable table)
    {
        ArgumentNullException.ThrowIfNull(table);
        var dto = new TableDto
        {
            FormatVersion = CurrentFormatVersion,
            Locale = table.Locale,
            Entries = [.. table.Entries.Select(entry => new EntryDto
            {
                Key = entry.Key,
                Source = entry.Source,
                Translation = entry.Translation,
                Note = entry.Note,
                State = entry.State,
            })],
        };
        return JsonSerializer.Serialize(dto, Context.TableDto);
    }

    [JsonSerializable(typeof(TableDto))]
    sealed partial class TableJsonContext : JsonSerializerContext;

    sealed class TableDto
    {
        public int FormatVersion { get; set; } = CurrentFormatVersion;
        public string? Locale { get; set; }
        public EntryDto?[]? Entries { get; set; } = [];
    }

    sealed class EntryDto
    {
        public string? Key { get; set; }
        public string? Source { get; set; }
        public string? Translation { get; set; }
        public string? Note { get; set; }
        public string? State { get; set; }
    }
}
