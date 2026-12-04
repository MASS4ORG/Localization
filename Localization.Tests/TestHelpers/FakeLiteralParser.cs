using System.Text;
using MASS4.Localization.Parsing;

namespace MASS4.Localization.Tests.TestHelpers;

/// <summary>
///     Fake literal parser.
/// </summary>
class FakeLiteralParser : ILiteralParser
{
    /// <summary>
    ///     The literal to return.
    /// </summary>
    readonly Literal _literal;

    /// <summary>
    ///     Initializes a new instance of the <see cref="FakeLiteralParser"/> class.
    /// </summary>
    /// <param name="literal"></param>
    public FakeLiteralParser(Literal literal)
    {
        _literal = literal;
    }

    /// <inheritdoc />
    public IEnumerable<Literal> ParseLiterals(StringBuilder sb)
    {
        yield return _literal;
    }

    /// <summary>
    ///     Creates a fake literal parser that returns a single literal with
    ///     the specified inner text.
    /// </summary>
    /// <param name="innerText"></param>
    /// <returns></returns>
    public static ILiteralParser Of(string innerText) =>
        new FakeLiteralParser(new Literal(0, innerText.Length, 1, 1, innerText));
}
