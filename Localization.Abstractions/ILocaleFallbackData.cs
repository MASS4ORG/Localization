namespace MASS4.Localization;

/// <summary>Versioned locale mappings supplied by a selected CLDR data profile.</summary>
public interface ILocaleFallbackData
{
    /// <summary>The pinned CLDR release.</summary>
    string Version { get; }

    /// <summary>Looks up an explicit parent, including root when inheritance must stop.</summary>
    string? GetParent(string locale);

    /// <summary>Looks up the likely locale for an exact normalized language/script/region key.</summary>
    string? GetLikelyLocale(string locale);
}
