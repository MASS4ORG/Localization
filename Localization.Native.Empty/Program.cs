using MASS4.Localization.Native;

return HardgateHost.Run(new Identity(), args);

/// <summary>Returns the pattern unchanged; the size and allocation floor of the host itself.</summary>
sealed class Identity : ISmokeFormatter
{
    /// <inheritdoc/>
    public string Format(string pattern, string locale, IReadOnlyDictionary<string, object?> values) => pattern;
}
