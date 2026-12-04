using CheckList = System.Collections.Generic.IReadOnlyList<(string Check, bool Passed, string Observed)>;

namespace MASS4.LocalizationComparison;

/// <summary>A standard-derived fallback preset a backend may offer.</summary>
public enum FallbackPreset
{
    /// <summary>No preset requested.</summary>
    None,

    /// <summary>RFC 4647 lookup: progressively truncate the tag (zh-Hant-TW → zh-Hant → zh).</summary>
    Rfc4647,

    /// <summary>CLDR parent locales plus likely subtags (pt-AO → pt-PT, zh-TW → zh-Hant).</summary>
    Cldr,
}

/// <summary>What one backend context is created with.</summary>
/// <param name="DefaultLocale">The project's default locale.</param>
/// <param name="Tables">Translations: locale → key → text.</param>
public sealed record BackendSetup(string DefaultLocale, IReadOnlyDictionary<string, IReadOnlyDictionary<string,
    string>> Tables)
{
    /// <summary>Explicit per-locale fallback edges: locale → ordered fallbacks.</summary>
    public IReadOnlyDictionary<string, string[]>? Edges { get; init; }

    /// <summary>The standard preset requested.</summary>
    public FallbackPreset Preset { get; init; }
}

/// <summary>
/// One independent localization context. Adapters map a requested preset onto the library's built-in chain when the
/// library has exactly one, and throw <see cref="NotSupportedException"/> for a concept the library does not have.
/// </summary>
public interface IBackendContext
{
    /// <summary>Selects the active locale of this context.</summary>
    /// <param name="locale">The BCP-47 locale.</param>
    void SetLocale(string locale);

    /// <summary>Resolves a key through this context's fallback; returns the key when nothing matches.</summary>
    /// <param name="key">The key.</param>
    /// <returns>The text.</returns>
    string Translate(string key);

    /// <summary>Opens a temporary locale scope, when the library has one.</summary>
    /// <param name="locale">The scoped locale.</param>
    /// <returns>The scope, or <c>null</c> when the library has no scope concept.</returns>
    IDisposable? BeginScope(string locale) => null;
}

/// <summary>Axis B: creates independent backend contexts for the requirement checks.</summary>
public interface IBackendFactory
{
    /// <summary>A short report name.</summary>
    string Name { get; }

    /// <summary>Creates a context.</summary>
    /// <param name="setup">The tables, default, edges and preset.</param>
    /// <returns>The context.</returns>
    IBackendContext Create(BackendSetup setup);
}

/// <summary>The outcome of one axis B requirement.</summary>
/// <param name="Id">The requirement id, such as <c>B1</c>.</param>
/// <param name="Title">What it checks.</param>
/// <param name="Passed">Whether every check held.</param>
/// <param name="Checks">Each check with its observed result.</param>
public sealed record RequirementResult(string Id, string Title, bool Passed, IReadOnlyList<string> Checks);

/// <summary>The codified axis B requirements, run identically against every backend candidate.</summary>
public static class AxisBRequirements
{
    const string Key = "k";

    /// <summary>Runs every requirement.</summary>
    /// <param name="factory">The backend candidate.</param>
    /// <returns>One result per requirement.</returns>
    public static async Task<IReadOnlyList<RequirementResult>> RunAsync(IBackendFactory factory) =>
    [
        Wrap("B1", "two simultaneous localization contexts (Studio shell + edited/played project)",
            () => TwoContexts(factory)),
        await WrapAsync("B2", "locale context survives await", () => SurvivesAwaitAsync(factory)),
        Wrap("B3", "configurable project default, no hidden en", () => ProjectDefault(factory)),
        Wrap("B4", "arbitrary per-locale edge pt-PT → pt-BR", () => Edges(factory)),
        Wrap("B5", "RFC 4647 and CLDR presets, overridable", () => Presets(factory)),
    ];

    static CheckList TwoContexts(IBackendFactory factory)
    {
        var shell = factory.Create(Setup("en", ("en", "shell-en"), ("pt-BR", "shell-pt")));
        shell.SetLocale("pt-BR");
        var project = factory.Create(Setup("de", ("de", "project-de"), ("fr", "project-fr")));
        project.SetLocale("fr");
        var shellAfter = shell.Translate(Key);
        var projectAfter = project.Translate(Key);
        shell.SetLocale("en");
        var projectAfterShellSwitch = project.Translate(Key);
        return
        [
            Check("shell keeps its table and locale after the project context is created", "shell-pt", shellAfter),
            Check("project resolves its own table", "project-fr", projectAfter),
            Check("switching the shell does not switch the project", "project-fr", projectAfterShellSwitch),
        ];
    }

    static async Task<CheckList> SurvivesAwaitAsync(IBackendFactory factory)
    {
        var context = factory.Create(Setup("en", ("en", "en"), ("pt-BR", "pt-BR"), ("fr", "fr")));
        context.SetLocale("pt-BR");
        var (afterAwait, movedThread) = await OnAnotherThreadAsync(() => context.Translate(Key));
        var checks = new List<(string, bool, string)>
        {
            Check($"active locale after an await (thread changed: {movedThread})", "pt-BR", afterAwait),
        };

        var scope = context.BeginScope("fr");
        if (scope is null)
        {
            return checks;
        }

        using (scope)
        {
            var (inScope, scopeMoved) = await OnAnotherThreadAsync(() => context.Translate(Key));
            checks.Add(Check($"scoped locale after an await (thread changed: {scopeMoved})", "fr", inScope));
        }

        return checks;
    }

    static CheckList ProjectDefault(IBackendFactory factory)
    {
        // Each context is read before the next is created, so a process-global backend is judged on B1, not here.
        return
        [
            Check("missing de falls back to the project default zh", "中文",
                Resolve(factory, Setup("zh", ("zh", "中文"), ("en", "English")), "de")),
            Check("an en table is not used unless configured", Key,
                Resolve(factory, Setup("zh", ("en", "English")), "de")),
        ];
    }

    static CheckList Edges(IBackendFactory factory)
    {
        var setup = Setup("en", ("pt-BR", "Arquivo"), ("pt", "pt"), ("en", "File")) with
        {
            Edges = new Dictionary<string, string[]> { ["pt-PT"] = ["pt-BR"] },
        };
        var context = factory.Create(setup);
        context.SetLocale("pt-PT");
        return [Check("pt-PT resolves directly through pt-BR", "Arquivo", context.Translate(Key))];
    }

    static CheckList Presets(IBackendFactory factory)
    {
        var portuguese = Setup("en", ("pt-PT", "PT"), ("pt", "BR"), ("en", "en")) with { Preset = FallbackPreset.Cldr };
        return
        [
            Attempt("RFC 4647: zh-Hant-TW → zh-Hant", "繁", () => Resolve(factory,
                Setup("en", ("zh-Hant", "繁"), ("zh", "zh"), ("en", "en")) with { Preset = FallbackPreset.Rfc4647 },
                "zh-Hant-TW")),
            Attempt("CLDR parent: pt-AO → pt-PT", "PT", () => Resolve(factory, portuguese, "pt-AO")),
            Attempt("CLDR parent: es-AR → es-419", "419", () => Resolve(factory,
                Setup("en", ("es-419", "419"), ("es", "ES"), ("en", "en")) with { Preset = FallbackPreset.Cldr },
                "es-AR")),
            Attempt("CLDR likely subtags: zh-TW → zh-Hant", "繁", () => Resolve(factory,
                Setup("en", ("zh-Hant", "繁"), ("zh-Hans", "简"), ("en", "en")) with { Preset = FallbackPreset.Cldr },
                "zh-TW")),
            Attempt("preset overridden by an edge: pt-AO → pt", "BR", () => Resolve(factory,
                portuguese with { Edges = new Dictionary<string, string[]> { ["pt-AO"] = ["pt"] } }, "pt-AO")),
        ];
    }

    static string Resolve(IBackendFactory factory, BackendSetup setup, string locale)
    {
        var context = factory.Create(setup);
        context.SetLocale(locale);
        return context.Translate(Key);
    }

    static RequirementResult Result(string id, string title, CheckList checks) =>
        new(id, title, checks.All(static c => c.Passed),
            [.. checks.Select(static c => $"{(c.Passed ? "pass" : "FAIL")}: {c.Check} — observed «{c.Observed}»")]);

    static RequirementResult Wrap(string id, string title, Func<CheckList> run)
    {
        try
        {
            return Result(id, title, run());
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            return Result(id, title, [("runs", false, Describe(exception))]);
        }
    }

    static async Task<RequirementResult> WrapAsync(string id, string title,
        Func<Task<CheckList>> run)
    {
        try
        {
            return Result(id, title, await run());
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            return Result(id, title, [("runs", false, Describe(exception))]);
        }
    }

    static (string, bool, string) Attempt(string check, string expected, Func<string> observe)
    {
        try
        {
            return Check(check, expected, observe());
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            return (check, false, Describe(exception));
        }
    }

    static string Describe(Exception exception) =>
        exception is NotSupportedException ? $"<unsupported: {exception.Message}>" : Outcome.Error(exception);

    static (string, bool, string) Check(string check, string expected, string observed) => (check, observed == expected,
        observed);

    // A dedicated thread guarantees the hop an async continuation may take; the execution context (AsyncLocal) flows
    // to it, thread-static state does not.
    static async Task<(string Result, bool MovedThread)> OnAnotherThreadAsync(Func<string> read)
    {
        var before = Environment.CurrentManagedThreadId;
        var result = new TaskCompletionSource<(string, bool)>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                result.SetResult((read(), Environment.CurrentManagedThreadId != before));
            }
            catch (Exception exception)
            {
                result.SetException(exception);
            }
        });
        thread.Start();
        return await result.Task.ConfigureAwait(false);
    }

    static BackendSetup Setup(string defaultLocale, params (string Locale, string Text)[] tables) =>
        new(defaultLocale, tables.ToDictionary(
            static t => t.Locale,
            static t => (IReadOnlyDictionary<string, string>)new Dictionary<string, string> { [Key] = t.Text }));
}
