namespace MASS4.Localization;

/// <summary>Normalizes tag casing while retaining extensions and structural lookup boundaries.</summary>
static class LocaleTag
{
    internal static string Normalize(string locale)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(locale);
        var parts = locale.Replace('_', '-').Split('-');
        var extension = false;
        for (var index = 0; index < parts.Length; index++)
        {
            ValidatePart(parts[index]);
            extension |= parts[index].Length == 1;
            parts[index] = CanonicalPart(parts[index], index, extension);
        }

        return string.Join('-', parts);
    }

    internal static string? Truncate(string locale)
    {
        var index = locale.LastIndexOf('-');
        if (index < 0)
        {
            return null;
        }

        var parent = locale[..index];
        var last = parent.LastIndexOf('-');
        if (parent.Length - last - 1 == 1)
        {
            parent = last < 0 ? "" : parent[..last];
        }

        return parent.Length == 0 ? null : parent;
    }

    internal static string? ScriptParent(string locale, ILocaleFallbackData data)
    {
        var parts = locale.Split('-');
        if (parts.Length > 1 && parts[1].Length == 4)
        {
            return null;
        }

        var likely = data.GetLikelyLocale(locale) ?? data.GetLikelyLocale(parts[0]);
        if (likely is null)
        {
            return null;
        }

        var expanded = likely.Split('-');
        return expanded.Length >= 2 ? expanded[0] + "-" + expanded[1] : null;
    }

    static void ValidatePart(string part)
    {
        if (part.Length is < 1 or > 8 || !part.All(char.IsAsciiLetterOrDigit))
        {
            throw new ArgumentException("Locale subtags must contain 1–8 ASCII letters or digits.");
        }
    }

    static string CanonicalPart(string part, int index, bool extension)
    {
        if (index == 0 || extension)
        {
            return part.ToLowerInvariant();
        }

        if (part.Length == 4)
        {
            return char.ToUpperInvariant(part[0]) + part[1..].ToLowerInvariant();
        }

        return part.Length == 2 ? part.ToUpperInvariant() : part.ToLowerInvariant();
    }
}
