// MessageFormat for .NET
// - Pluralizer.cs
// Author: Jeff Hansen <jeff@jeffijoe.com>
// Copyright (C) Jeff Hansen 2014. All rights reserved.
namespace MASS4.Localization.Formatting.Formatters;

/// <summary>
///     Given the specified number, determines what plural form is being used.
/// </summary>
/// <param name="n">The number used to determine the pluralization rule..</param>
/// <returns>The plural form to use.</returns>
public delegate string Pluralizer(decimal n);

/// <summary>
///     Given the specified number context, determines what plural form is being used.
/// </summary>
/// <param name="context">The context of the number used to determine the pluralization rule..</param>
/// <returns>The plural form to use.</returns>
delegate string ContextPluralizer(PluralContext context);
