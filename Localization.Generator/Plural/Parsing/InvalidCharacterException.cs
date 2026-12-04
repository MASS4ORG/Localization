using System;

namespace MASS4.Localization.Generator.Plural.Parsing;

public class InvalidCharacterException : FormatException
{
    public InvalidCharacterException(char character) : base($"Invalid format, do not recognise character '{character}'")
    {
    }
}
