// MessageFormat for .NET
// - MessageFormatter_full_integration_tests.cs
//
// Author: Jeff Hansen <jeff@jeffijoe.com>
// Copyright (C) Jeff Hansen 2015. All rights reserved.

using System.Globalization;

namespace MASS4.Localization.Tests;

/// <summary>
/// Issue cases.
/// </summary>
public class MessageFormatterIssues
{
    static readonly CultureInfo En = CultureInfo.GetCultureInfo("en");

    [Fact]
    public void Issue13BadEscapingOnPoundSymbol()
    {
        var plural = @"{num_guests, plural, offset:1, other {# {host} invites # people to their party.}}";
        var broken = @"{num_guests, plural, offset:1, other {{host} invites # people to their party.}}";

        var mf = new MessageFormatter();
        var vars = new { num_guests = "5", host = "Mary" };
        Assert.Equal("Mary invites 4 people to their party.", mf.FormatMessage(broken, vars));
        Assert.Equal("4 Mary invites 4 people to their party.", mf.FormatMessage(plural, vars));
    }

    [Fact]
    public void Issue27WhiteSpaceInIdentifiersIsIgnored()
    {
        var subject = new MessageFormatter(false);
        var result = subject.FormatMessage("{ count, plural , one {1 thing} other {# things} }", new
        {
            count = 2
        });

        Assert.Equal("2 things", result);
    }

    [Fact]
    public void Issue31IDictionaryInterfaceSupport()
    {
        var subject = new MessageFormatter();

        IDictionary<string, object> idict = new Dictionary<string, object>
        {
            ["string"] = "value"
        };

        IDictionary<string, object?> idictNullable = new Dictionary<string, object?>
        {
            ["string"] = "value"
        };

        Assert.Equal("value", subject.FormatMessage("{string}", idict, En));
        Assert.Equal("value", subject.FormatMessage("{string}", idictNullable!, En));
    }

    [Fact]
    public void Issue34NewlinesAreStripped()
    {
        var subject = new MessageFormatter();

        const string expected = "Single text which will not change.\nSummary:\nAccepted\nData:\n-X\n-Y\n-Z";

        var result = subject.FormatMessage(
            "Single text which will not change.\nSummary:{acceptedData, select, NONE {} other {\nAccepted\nData:{acceptedData}}}",
            new
            {
                acceptedData = "\n-X\n-Y\n-Z"
            }, En);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void Issue45UrlShouldNotBeParsedAsExtension()
    {
        var subject = new MessageFormatter();

        IDictionary<string, object> dict = new Dictionary<string, object>
        {
            ["cond"] = "foo"
        };

        var result = subject.FormatMessage(
            "{cond, select, foo{https://www.google.com/} other{https://www.bing.com/}}",
            dict, En);
        Assert.Equal("https://www.google.com/", result);
    }
}
