// MessageFormat for .NET
// - MessageFormatter_using_real_parser_Tests.cs
// 
// Author: Jeff Hansen <jeff@jeffijoe.com>
// Copyright (C) Jeff Hansen 2015. All rights reserved.

using MASS4.Localization.Formatting;
using MASS4.Localization.Parsing;
using MASS4.Localization.Tests.TestHelpers;

namespace MASS4.Localization.Tests;

/// <summary>
/// The message formatter_using_real_parser_ tests.
/// </summary>
public class MessageFormatterUsingRealParserTests
{
    #region Fields

    /// <summary>
    /// The output helper.
    /// </summary>
    readonly ITestOutputHelper _outputHelper;

    #endregion

    #region Constructors and Destructors

    /// <summary>
    /// Initializes a new instance of the <see cref="MessageFormatterUsingRealParserTests"/> class.
    /// </summary>
    /// <param name="outputHelper">
    /// The output helper.
    /// </param>
    public MessageFormatterUsingRealParserTests(ITestOutputHelper outputHelper)
    {
        _outputHelper = outputHelper;
    }

    #endregion

    #region Public Methods and Operators

    /// <summary>
    /// The format message_using_real_parser_and_library_mock.
    /// </summary>
    /// <param name="source">
    /// The source.
    /// </param>
    /// <param name="expected">
    /// The expected.
    /// </param>
    [Theory]
    [InlineData(@"Hi, I'm {name}, and it's still {name, fake, whatever

i do what i want

still inside braces

bad boiis bad boiis

whatchu gonna do?

whatchu gonna do when dey come for youu?

}, ok?", "Hi, I'm Jeff, and it's still Jeff, ok?")]
    public void FormatMessageUsingRealParserAndLibraryMock(string source, string expected)
    {
        var library = new FormatterLibrary();
        var dummyFormatter = new FakeFormatter(canFormat: true, formatResult: "Jeff");
        library.Add(dummyFormatter);
        var subject = new MessageFormatter(
            new PatternParser(new LiteralParser()),
            library,
            false);

        var args = new Dictionary<string, object?>();
        args.Add("name", "Jeff");

        // Warm up
        Benchmark.Start("Warm-up", _outputHelper);
        subject.FormatMessage(source, args);
        Benchmark.End(_outputHelper);

        Benchmark.Start("Aaaand a few after warm-up", _outputHelper);
        for (var i = 0; i < 1000; i++)
        {
            subject.FormatMessage(source, args);
        }

        Benchmark.End(_outputHelper);

        Assert.Equal(expected, subject.FormatMessage(source, args));
    }

    #endregion
}
