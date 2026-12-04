namespace MASS4.Localization.Formatting.Formatters;

/// <summary>The CLDR plural rule family used to pick a plural category.</summary>
public enum PluralType
{
    /// <summary>Counting rules used by <c>plural</c>, such as "1 file" and "2 files".</summary>
    Cardinal,

    /// <summary>Ranking rules used by <c>selectordinal</c>, such as "1st" and "2nd".</summary>
    Ordinal,
}
