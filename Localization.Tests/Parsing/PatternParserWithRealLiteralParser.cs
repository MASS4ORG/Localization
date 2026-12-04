// MessageFormat for .NET
// - PatternParser_with_real_LiteralParser.cs
// 
// Author: Jeff Hansen <jeff@jeffijoe.com>
// Copyright (C) Jeff Hansen 2015. All rights reserved.

using System.Text;

using MASS4.Localization.Parsing;
using MASS4.Localization.Tests.TestHelpers;

namespace MASS4.Localization.Tests.Parsing;

/// <summary>
/// The pattern parser_with_real_ literal parser.
/// </summary>
public class PatternParserWithRealLiteralParser
{
    #region Fields

    /// <summary>
    /// The output helper.
    /// </summary>
    readonly ITestOutputHelper _outputHelper;

    #endregion

    #region Constructors and Destructors

    /// <summary>
    /// Initializes a new instance of the <see cref="PatternParserWithRealLiteralParser"/> class.
    /// </summary>
    /// <param name="outputHelper">
    /// The output helper.
    /// </param>
    public PatternParserWithRealLiteralParser(ITestOutputHelper outputHelper)
    {
        _outputHelper = outputHelper;
    }

    #endregion

    #region Public Methods and Operators

    /// <summary>
    /// The parse.
    /// </summary>
    [Fact]
    public void Parse()
    {
        var subject = new PatternParser(new LiteralParser());

        const string source = @"Hi, {Name, select,
                                male={guy} female={gal}}, you have {count, plural, 
                                zero {no friends}, other {# friends}
                                }";
        Benchmark.Start("First run (warm-up)", _outputHelper);
        subject.Parse(new StringBuilder(source));
        Benchmark.End(_outputHelper);

        Benchmark.Start("Next one (warmed up)", _outputHelper);
        var actual = subject.Parse(new StringBuilder(source));
        Benchmark.End(_outputHelper);
        Assert.Equal(2, actual.Count());
        var formatterParam = actual.First();
        Assert.Equal("Name", formatterParam.Variable);
        Assert.Equal("select", formatterParam.FormatterName);
        Assert.Equal("male={guy} female={gal}", formatterParam.FormatterArguments);

        formatterParam = actual.ElementAt(1);
        Assert.Equal("count", formatterParam.Variable);
        Assert.Equal("plural", formatterParam.FormatterName);
        Assert.Equal("zero {no friends}, other {# friends}", formatterParam.FormatterArguments);
    }

    #endregion
}
