namespace MASS4.Attributes;

/// <summary>Display metadata for the local legacy contender's string entries.</summary>
[AttributeUsage(AttributeTargets.Property)]
sealed class TextAreaAttribute(int minLines, int maxLines) : Attribute
{
    public int MinLines { get; } = minLines;
    public int MaxLines { get; } = maxLines;
}
