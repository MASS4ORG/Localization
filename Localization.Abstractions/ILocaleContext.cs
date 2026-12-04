namespace MASS4.Localization;

/// <summary>The active locale and resolved text shared by independent consumers.</summary>
public interface ILocaleContext
{
    /// <summary>The locale currently in force.</summary>
    string ActiveLocale { get; }

    /// <summary>Opaque cache-invalidation token; changes with locale, fallback policy or catalogs and wraps modulo 2^32.</summary>
    /// <remarks>Compare for inequality within one context. It does not identify a transactional snapshot.</remarks>
    uint Generation { get; }

    /// <summary>Raised after the active locale changes, with the new locale.</summary>
    event Action<string>? LocaleChanged;

    /// <summary>Switches the active locale and reports whether it changed.</summary>
    bool SetLocale(string locale);

    /// <summary>Resolves a key to display text, using the caller's fallback when unknown.</summary>
    string Translate(string key, string? fallback = null, decimal? count = null);

    /// <summary>Resolves authored text that also serves as its own fallback.</summary>
    string TranslateSource(string source, decimal? count = null);
}
