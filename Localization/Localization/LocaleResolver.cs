using System.Collections.Concurrent;
using System.Collections.ObjectModel;

namespace MASS4.Localization;

/// <summary>Resolves a project's locale graph using explicit edges before standard preset inheritance.</summary>
public sealed class LocaleResolver
{
    readonly Dictionary<string, string[]> _edges = new(StringComparer.OrdinalIgnoreCase);
    readonly ConcurrentDictionary<string, ReadOnlyCollection<string>> _cache = new(StringComparer.OrdinalIgnoreCase);
    readonly LocaleFallbackPreset _preset;
    readonly ILocaleFallbackData? _data;

    /// <summary>Snapshots and validates policy, rejecting explicit cycles and missing requested CLDR data.</summary>
    public LocaleResolver(LocaleFallbackOptions options, ILocaleFallbackData? data = null)
    {
        ArgumentNullException.ThrowIfNull(options);
        DefaultLocale = LocaleTag.Normalize(options.DefaultLocale);
        InitialLocale = LocaleTag.Normalize(options.InitialLocale ?? DefaultLocale);
        _preset = options.Preset;
        if (!Enum.IsDefined(_preset))
        {
            throw new ArgumentOutOfRangeException(nameof(options));
        }

        _data = data;
        if (_preset == LocaleFallbackPreset.Cldr && data is null)
        {
            throw new ArgumentException("The CLDR preset requires a versioned locale data provider.", nameof(data));
        }

        foreach (var (locale, targets) in options.Edges)
        {
            _edges.Add(LocaleTag.Normalize(locale), [.. targets.Select(LocaleTag.Normalize)]);
        }

        ValidateCycles();
    }

    /// <summary>The required project fallback/source locale.</summary>
    public string DefaultLocale { get; }

    /// <summary>The configured startup locale, independent of the fallback locale.</summary>
    public string InitialLocale { get; }

    /// <summary>Returns an immutable, deduplicated chain including the configured default's graph.</summary>
    public IReadOnlyList<string> GetFallbackChain(string locale) =>
        _cache.GetOrAdd(LocaleTag.Normalize(locale), BuildChain);

    ReadOnlyCollection<string> BuildChain(string locale)
    {
        var result = new List<string>();
        var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        Visit(locale, result, visited);
        Visit(DefaultLocale, result, visited);
        return result.AsReadOnly();
    }

    void Visit(string locale, List<string> result, HashSet<string> visited)
    {
        var explicitNodes = new List<string>();
        VisitExplicit(locale, explicitNodes, visited);
        result.AddRange(explicitNodes);
        if (_preset == LocaleFallbackPreset.None)
        {
            return;
        }

        foreach (var node in explicitNodes)
        {
            foreach (var parent in PresetLocales(node))
            {
                Visit(parent, result, visited);
            }
        }
    }

    void VisitExplicit(string locale, List<string> result, HashSet<string> visited)
    {
        if (!visited.Add(locale))
        {
            return;
        }

        result.Add(locale);
        if (_edges.TryGetValue(locale, out var targets))
        {
            foreach (var target in targets)
            {
                VisitExplicit(target, result, visited);
            }
        }
    }

    IEnumerable<string> PresetLocales(string locale)
    {
        if (_preset == LocaleFallbackPreset.Cldr)
        {
            var parent = _data!.GetParent(locale);
            if (parent is not null)
            {
                if (!string.Equals(parent, "root", StringComparison.OrdinalIgnoreCase))
                {
                    yield return LocaleTag.Normalize(parent);
                }

                yield break;
            }

            var script = LocaleTag.ScriptParent(locale, _data);
            if (script is not null && !string.Equals(script, locale, StringComparison.OrdinalIgnoreCase))
            {
                yield return LocaleTag.Normalize(script);
            }
        }

        var structural = LocaleTag.Truncate(locale);
        if (structural is not null)
        {
            yield return structural;
        }
    }

    void ValidateCycles()
    {
        var completed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var active = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var locale in _edges.Keys)
        {
            CheckCycle(locale, completed, active);
        }
    }

    void CheckCycle(string locale, HashSet<string> completed, HashSet<string> active)
    {
        if (completed.Contains(locale))
        {
            return;
        }

        if (!active.Add(locale))
        {
            throw new ArgumentException($"Explicit locale fallback cycle at {locale}.");
        }

        if (_edges.TryGetValue(locale, out var targets))
        {
            foreach (var target in targets)
            {
                CheckCycle(target, completed, active);
            }
        }

        active.Remove(locale);
        completed.Add(locale);
    }
}
