// MessageFormat for .NET
// - VariableFormatterTests.cs
// 
// Author: Jeff Hansen <jeff@jeffijoe.com>
// Copyright (C) Jeff Hansen 2015. All rights reserved.

using System.Globalization;
using MASS4.Localization.Formatting;
using MASS4.Localization.Formatting.Formatters;
using MASS4.Localization.Parsing;
using MASS4.Localization.Tests.TestHelpers;

namespace MASS4.Localization.Tests.Formatting.Formatters;

/// <summary>
///     The variable formatter tests.
/// </summary>
public class VariableFormatterTests
{
    #region Fields

    /// <summary>
    ///     The subject.
    /// </summary>
    readonly VariableFormatter _subject;

    /// <summary>
    ///     The fake message formatter.
    /// </summary>
    readonly IMessageFormatter _formatter;

    #endregion

    #region Constructors and Destructors

    /// <summary>
    ///     Initializes a new instance of the <see cref="VariableFormatterTests" /> class.
    /// </summary>
    public VariableFormatterTests()
    {
        _formatter = new FakeMessageFormatter();
        _subject = new VariableFormatter();
    }

    #endregion

    #region Public Methods and Operators

    /// <summary>
    ///     Verifies that an empty string is returned when the argument is null.
    /// </summary>
    [Fact]
    public void VerifyAnEmptyStringIsReturnedWhenTheArgumentIsNull()
    {
        var req = CreateRequest();
        var args = new Dictionary<string, object?>();

        Assert.Equal(string.Empty, _subject.Format(CultureInfo.GetCultureInfo("en"), req, args, null, _formatter));
    }

    /// <summary>
    ///     Verifies that the value from the given arguments is returned as a string.
    /// </summary>
    [Fact]
    public void VerifyTheValueFromTheGivenArgumentsIsReturnedAsAString()
    {
        var req = CreateRequest();
        var args = new Dictionary<string, object?>();

        Assert.Equal("is good", _subject.Format(CultureInfo.GetCultureInfo("en"), req, args, "is good", _formatter));
    }

    #endregion

    #region Methods

    /// <summary>
    ///     Creates the request.
    /// </summary>
    /// <returns>
    ///     The <see cref="FormatterRequest" />.
    /// </returns>
    static FormatterRequest CreateRequest()
    {
        var req = new FormatterRequest(new Literal(1, 10, 1, 1, ""), "test", null, null);
        return req;
    }

    #endregion
}
