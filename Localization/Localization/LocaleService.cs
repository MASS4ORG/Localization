using System.Collections.Concurrent;
using System.Globalization;

namespace MASS4.Localization;

/// <summary>An independent locale context with validated catalogs and configurable fallback/absence policies.</summary>
public sealed class LocaleService : ILocaleContext
{
    static readonly IReadOnlyDictionary<string, object?> EmptyValues = new Dictionary<string, object?>();
    LocaleResolver _resolver;
    readonly MessageFormatter _formatter = new();
    readonly LocaleCatalog _catalog;
    readonly CatalogPolicies _policies;
    readonly ConcurrentDictionary<string, PreparedMessage> _fallbacks = new(StringComparer.Ordinal);
    string _activeLocale;
    int _generation;

    /// <summary>Creates a context with an explicit source/default locale and no tables.</summary>
    public LocaleService(string defaultLocale) : this(new LocaleFallbackOptions(defaultLocale)) { }

    /// <summary>Snapshots the project's locale policy; CLDR data is required only for the CLDR preset.</summary>
    public LocaleService(LocaleFallbackOptions options, ILocaleFallbackData? data = null, CatalogPolicies? policies = null)
    {
        _resolver = new LocaleResolver(options, data);
        _activeLocale = _resolver.InitialLocale;
        _policies = policies ?? new CatalogPolicies();
        ValidatePolicies(_policies);
        _catalog = new LocaleCatalog(_formatter);
        _formatter.Diagnostic += diagnostic => Diagnostic?.Invoke(diagnostic);
    }

    /// <summary>The configured source/fallback locale, independent of the startup locale.</summary>
    public string DefaultLocale => Volatile.Read(ref _resolver).DefaultLocale;
    /// <inheritdoc/>
    public string ActiveLocale => Volatile.Read(ref _activeLocale);
    /// <summary>Changes whenever locale or loaded catalogs change, for retained-text invalidation.</summary>
    public uint Generation => unchecked((uint)Volatile.Read(ref _generation));
    /// <summary>The loaded catalog locales.</summary>
    public IReadOnlyCollection<string> AvailableLocales => _catalog.Locales;
    /// <summary>Whether any catalog has been loaded.</summary>
    public bool HasTables => _catalog.HasTables;
    /// <inheritdoc/>
    public event Action<string>? LocaleChanged;
    /// <summary>Raised for unresolved runtime arguments in this context's messages.</summary>
    public event Action<MessageDiagnostic>? Diagnostic;

    /// <summary>Atomically replaces the fallback policy without replacing this context or its subscriptions.</summary>
    public void ConfigureFallback(LocaleFallbackOptions options, ILocaleFallbackData? data = null)
    {
        var replacement = new LocaleResolver(options, data);
        Interlocked.Exchange(ref _resolver, replacement);
        Interlocked.Increment(ref _generation);
    }

    /// <summary>Validates and atomically replaces the table snapshot for its locale.</summary>
    public void AddTable(StringTable table)
    {
        ArgumentNullException.ThrowIfNull(table);
        _catalog.Add(table);
        Interlocked.Increment(ref _generation);
    }

    /// <summary>Clears all catalogs and invalidates retained text.</summary>
    public void ClearTables()
    {
        _catalog.Clear();
        Interlocked.Increment(ref _generation);
    }

    /// <inheritdoc/>
    public bool SetLocale(string locale)
    {
        var normalized = LocaleTag.Normalize(locale);
        var previous = Interlocked.Exchange(ref _activeLocale, normalized);
        if (string.Equals(previous, normalized, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        Interlocked.Increment(ref _generation);
        LocaleChanged?.Invoke(normalized);
        return true;
    }

    /// <inheritdoc/>
    public string Translate(string key, string? fallback = null, decimal? count = null) =>
        Format(key, count.HasValue ? new Dictionary<string, object?> { ["count"] = count.Value } : EmptyValues, fallback);

    /// <inheritdoc/>
    public string TranslateSource(string source, decimal? count = null) => Translate(source, source, count);

    /// <summary>Resolves a pattern before formatting it in the locale which supplies that pattern.</summary>
    public string Format(string key, IReadOnlyDictionary<string, object?> values, string? fallback = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        ArgumentNullException.ThrowIfNull(values);
        var requested = ActiveLocale;
        var policy = Volatile.Read(ref _resolver);
        var resolved = Resolve(key, requested, policy);
        if (resolved is not null)
        {
            return resolved.Pattern.Format(values, CultureInfo.GetCultureInfo(resolved.Locale));
        }

        return FormatMissing(key, fallback, requested, policy.DefaultLocale, values);
    }

    ResolvedMessage? Resolve(string key, string requested, LocaleResolver policy)
    {
        foreach (var locale in policy.GetFallbackChain(requested))
        {
            var entry = _catalog.Find(locale, key);
            if (entry is not null && SelectEntry(entry, locale, policy.DefaultLocale) is { } resolved)
            {
                return resolved;
            }
        }

        return null;
    }

    ResolvedMessage? SelectEntry(CatalogMessage entry, string locale, string sourceLocale)
    {
        if (entry.Translation is null)
        {
            return SelectUntranslated(entry, locale, sourceLocale);
        }

        if (entry.Translation.Pattern.Length != 0)
        {
            return new ResolvedMessage(entry.Translation, locale);
        }

        return _policies.Empty switch
        {
            EmptyTranslationPolicy.Preserve => new ResolvedMessage(entry.Translation, locale),
            EmptyTranslationPolicy.ContinueFallback => null,
            EmptyTranslationPolicy.UseSource => new ResolvedMessage(entry.Source, sourceLocale),
            _ => throw new LocalizationLookupException(LocalizationLookupKind.Empty, entry.Key, locale),
        };
    }

    ResolvedMessage? SelectUntranslated(CatalogMessage entry, string locale, string sourceLocale) => _policies.Untranslated switch
    {
        UntranslatedEntryPolicy.ContinueFallback => null,
        UntranslatedEntryPolicy.UseSource => new ResolvedMessage(entry.Source, sourceLocale),
        _ => throw new LocalizationLookupException(LocalizationLookupKind.Untranslated, entry.Key, locale),
    };

    string FormatMissing(string key, string? fallback, string requested, string sourceLocale,
        IReadOnlyDictionary<string, object?> values)
    {
        if (_policies.Missing == MissingEntryPolicy.Throw)
        {
            throw new LocalizationLookupException(LocalizationLookupKind.Missing, key, requested);
        }

        return fallback is null ? key
            : _fallbacks.GetOrAdd(fallback, _formatter.Prepare).Format(values, CultureInfo.GetCultureInfo(sourceLocale));
    }

    static void ValidatePolicies(CatalogPolicies policies)
    {
        if (!Enum.IsDefined(policies.Empty) || !Enum.IsDefined(policies.Untranslated) || !Enum.IsDefined(policies.Missing))
        {
            throw new ArgumentOutOfRangeException(nameof(policies));
        }
    }
}
