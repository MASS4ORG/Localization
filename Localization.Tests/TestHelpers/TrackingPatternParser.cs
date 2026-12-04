using System.Text;
using MASS4.Localization.Parsing;

namespace MASS4.Localization.Tests.TestHelpers;

/// <summary>
///     Tracks the amount of times Parse is called.
/// </summary>
class TrackingPatternParser : IPatternParser
{
    /// <summary>
    ///     The real parser.
    /// </summary>
    readonly PatternParser _parser;

    /// <summary>
    ///     Initializes a new instance of the <see cref="TrackingPatternParser"/> class.
    /// </summary>
    public TrackingPatternParser()
    {
        _parser = new PatternParser();
    }

    /// <summary>
    ///     The amount of times Parse was called.
    /// </summary>
    public int ParseCount { get; private set; }

    /// <inheritdoc />
    public IFormatterRequestCollection Parse(StringBuilder source)
    {
        ParseCount++;
        return _parser.Parse(source);
    }
}
