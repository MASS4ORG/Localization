# Formatter comparison

Runs Localization, messageformat.net, Rh.MessageFormat, Linguini, SmartFormat, Prowl.Rosetta, I18Next.Net (including its MessageFormat 8 plugin combination), ICU4N and the local legacy formatter. Separate executables keep conflicting dependency versions isolated. Projects are nonpackable and do not affect library package dependencies.

Run all contenders from the repository root:

```sh
dotnet run --project Benchmark/Localization.Comparison -- --all
```

Omit arguments to list names, or pass names to run a subset. The runner builds the comparison solution and writes fresh JSON reports and logs under `.local/comparison/`. Reference mismatches are comparison findings; a nonzero command exit means a build or runner failure.

Formatting and plural references are linked from `Localization.Tests/corpus`; plural data is CLDR 48.1. Alternative-syntax patterns and locale-policy cases are comparison inputs. Library data versions differ, so reference mismatches can reflect data changes as well as implementation limits. ICU4N is included as an additional reference implementation. No dated results or selection narrative is stored here.
