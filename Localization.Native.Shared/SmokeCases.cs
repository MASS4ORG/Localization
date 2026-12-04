namespace MASS4.Localization.Native;

/// <summary>Message patterns used for native parity and allocation validation.</summary>
public static class SmokeCases
{
    const string Files = "{count, plural, one {# file} other {# files}}";
    const string Nested = "{gender, select, female {{name} sent you {count, plural, one {a message} other {# messages}}} other {{name} sent you {count, plural, one {a message} other {# messages}}}}";

    /// <summary>Examples covering interpolation, plurals, nesting, ordinals and numbers.</summary>
    public static IReadOnlyList<SmokeCase> All { get; } =
    [
        new("simple", "en", "Open {name}", new() { ["name"] = "Main.scene" }),
        new("plural-en", "en", Files, new() { ["count"] = 1 }),
        new("plural-ar-few", "ar", "{count, plural, zero {zero} one {one} two {two} few {few} many {many} other {other}}", new() { ["count"] = 103 }),
        new("plural-pl-fraction", "pl", "{count, plural, one {# plik} few {# pliki} many {# plików} other {# pliku}}", new() { ["count"] = 1.5m }),
        new("plural-ru-many", "ru", "{count, plural, one {# файл} few {# файла} many {# файлов} other {# файла}}", new() { ["count"] = 11 }),
        new("plural-ptBR-zero", "pt-BR", "{count, plural, one {# arquivo} other {# arquivos}}", new() { ["count"] = 0 }),
        new("nested", "en", Nested, new() { ["gender"] = "female", ["name"] = "Ana", ["count"] = 3 }),
        new("ordinal", "en", "{n, selectordinal, one {#st} two {#nd} few {#rd} other {#th}} place", new() { ["n"] = 22 }),
        new("number", "pt-BR", "{amount, number} pontos", new() { ["amount"] = 1234.5m }),
    ];

    /// <summary>Dynamic and static messages for allocation measurements.</summary>
    public static IReadOnlyList<SmokeCase> PerTick { get; } =
    [
        new("tick-plural", "en", Files, new() { ["count"] = 0 }),
        new("tick-score", "en", "Score: {score}", new() { ["score"] = 0 }),
        new("tick-static", "en", "Paused", []),
        new("tick-nested", "en", Nested, new() { ["gender"] = "female", ["name"] = "Ana", ["count"] = 0 }),
    ];
}
