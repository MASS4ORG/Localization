# MASS4.Localization

MASS4.Localization formats translated text with named values, plurals and choices. It finds translations through locale fallbacks that you control. Independent locale contexts let an application use several languages at once.

## Example

```csharp
using System.Globalization;
using MASS4.Localization;

var formatter = new MessageFormatter();
var text = formatter.FormatMessage(
    "{count, plural, one {# file} other {# files}}",
    new Dictionary<string, object?> { ["count"] = 2 },
    CultureInfo.GetCultureInfo("en"));
// 2 files
```

## Message formatting

Use named values with `select`, `plural` and `selectordinal` patterns, including nesting, offsets and apostrophe quoting. Basic number, date and time formats use .NET globalization data.

`MessageNumber` and decimal arguments preserve exact values and visible decimal places (0–28), so `1`, `1.0` and `1.00` can select different plural forms. Invariant decimal text rejects rounding, scientific notation and nonfinite values.

`Validate` checks a pattern before use; `Prepare` validates and caches it for repeated formatting. Missing values stay literal and produce diagnostics by default; strict mode throws. Dictionary arguments and prepared messages support NativeAOT; reflection-based object overloads have trimming restrictions.

## Locale catalogs

`LocaleService` loads `StringTable` catalogs, with `StringTableJson` for JSON input. Set the source/default locale separately from the startup locale. Ordered fallback edges take priority over RFC 4647 or optional CLDR presets; cycles are rejected and there is no implicit English fallback.

Missing keys, empty translations and untranslated entries have separate policies. Loaded catalogs are immutable snapshots; translations format in the language that supplies them, while source and caller fallbacks use the source/default language.

`ILocaleContext.Generation` invalidates cached text when the locale, catalogs or fallback policy changes. Compare tokens for inequality within one context; the uint token wraps after 2³² changes. It is not a transactional snapshot: serialize mutations and reads when coherent caching is required. Locale-change events run synchronously on the caller's thread.

## Packages

All packages target .NET 10 and .NET 11.

| Package | Contains |
|---|---|
| `MASS4.Localization` | Message formatting and locale catalogs |
| `MASS4.Localization.Abstractions` | Locale context and data-provider contracts; no package dependencies |
| `MASS4.Localization.Data.Locales` | Optional CLDR 48.1 parent-locale and likely-subtag data |

The runtime and optional data package depend only on Abstractions.

ICU number/date skeletons, independent CLDR number formatting and bidi isolation are not included.

## License

MASS4.Localization includes [messageformat.net](https://github.com/jeffijoe/messageformat.net) v8 by Jeff Hansen from commit [`dae6f0b`](https://github.com/jeffijoe/messageformat.net/commit/dae6f0b05094893f4f5e51ec46a0f0d68ba9ed54), under its retained [MIT license](LICENSE). CLDR-derived material also uses the [Unicode license](LICENSE-UNICODE).
