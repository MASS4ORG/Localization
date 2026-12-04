namespace MASS4.Localization;

/// <summary>The standard-derived fallback policy selected by a project.</summary>
public enum LocaleFallbackPreset
{
    /// <summary>Uses only explicit edges and the project default.</summary>
    None,

    /// <summary>Uses RFC 4647 truncation after explicit edges.</summary>
    Rfc4647,

    /// <summary>Uses pinned CLDR parent/likely-subtag data and structural inheritance.</summary>
    Cldr,
}

/// <summary>Immutable input for one project's locale graph; no engine-wide default locale exists.</summary>
/// <param name="DefaultLocale">The project's fallback/source locale.</param>
public sealed record LocaleFallbackOptions(string DefaultLocale)
{
    /// <summary>The initial/player locale; defaults to the project fallback locale.</summary>
    public string? InitialLocale { get; init; }

    /// <summary>Ordered explicit fallback edges, visited before preset edges.</summary>
    public IReadOnlyDictionary<string, IReadOnlyList<string>> Edges { get; init; } =
        new Dictionary<string, IReadOnlyList<string>>();

    /// <summary>The standard preset; CLDR requires an explicit data provider.</summary>
    public LocaleFallbackPreset Preset { get; init; } = LocaleFallbackPreset.Rfc4647;
}
