namespace MASS4.Localization;

/// <summary>How a present but empty translation is resolved.</summary>
public enum EmptyTranslationPolicy
{
    /// <summary>Renders the intentionally empty translation.</summary>
    Preserve,
    /// <summary>Continues through fallback locales.</summary>
    ContinueFallback,
    /// <summary>Uses the authored source in the project source locale.</summary>
    UseSource,
    /// <summary>Raises a lookup exception.</summary>
    Throw,
}

/// <summary>How a present entry with no translation is resolved.</summary>
public enum UntranslatedEntryPolicy
{
    /// <summary>Continues through fallback locales.</summary>
    ContinueFallback,
    /// <summary>Uses the authored source in the project source locale.</summary>
    UseSource,
    /// <summary>Raises a lookup exception.</summary>
    Throw,
}

/// <summary>How a key with no usable entry is resolved.</summary>
public enum MissingEntryPolicy
{
    /// <summary>Formats the caller's fallback or returns the key when none is supplied.</summary>
    FallbackOrKey,
    /// <summary>Raises a lookup exception, including when the caller supplies fallback text.</summary>
    Throw,
}

/// <summary>Independent policies for missing keys, empty translations and untranslated entries.</summary>
public sealed record CatalogPolicies
{
    /// <summary>The policy for intentionally empty translations.</summary>
    public EmptyTranslationPolicy Empty { get; init; }
    /// <summary>The policy for null translations; workflow State remains translator metadata.</summary>
    public UntranslatedEntryPolicy Untranslated { get; init; }
    /// <summary>The policy when no usable entry resolves.</summary>
    public MissingEntryPolicy Missing { get; init; }
}

/// <summary>The distinct catalog state which caused a lookup to fail.</summary>
public enum LocalizationLookupKind
{
    /// <summary>No usable entry resolves.</summary>
    Missing,
    /// <summary>An entry has an intentionally empty translation.</summary>
    Empty,
    /// <summary>An entry has no translation.</summary>
    Untranslated,
}

/// <summary>A policy-driven lookup failure with its key and locale preserved.</summary>
public sealed class LocalizationLookupException : KeyNotFoundException
{
    /// <summary>Creates a failure for the specified catalog state.</summary>
    public LocalizationLookupException(LocalizationLookupKind kind, string key, string locale)
        : base($"{kind} localization entry '{key}' in '{locale}'.")
    {
        Kind = kind;
        Key = key;
        Locale = locale;
    }

    /// <summary>The catalog state which failed.</summary>
    public LocalizationLookupKind Kind { get; }
    /// <summary>The requested key.</summary>
    public string Key { get; }
    /// <summary>The locale at which the failure was detected.</summary>
    public string Locale { get; }
}
