using System.Text;

namespace MASS4.Localization.Native;

/// <summary>A formatter for smoke and allocation probes.</summary>
public interface ISmokeFormatter
{
    /// <summary>Formats a pattern; implementations cache whatever the library lets a game build once.</summary>
    /// <param name="pattern">The ICU MessageFormat pattern.</param>
    /// <param name="locale">The message locale.</param>
    /// <param name="values">Named values.</param>
    /// <returns>The formatted text.</returns>
    string Format(string pattern, string locale, IReadOnlyDictionary<string, object?> values);
}

/// <summary>A named message with its explicit locale and values.</summary>
public sealed record SmokeCase(string Id, string Locale, string Pattern, Dictionary<string, object?> Values);

/// <summary>
/// Command line: <c>smoke</c> prints one line per smoke case, compared between JIT and NativeAOT builds;
/// <c>alloc</c> prints allocated bytes and time per call for per-tick patterns.
/// </summary>
public static class HardgateHost
{
    const int Warmup = 10_000;
    const int Iterations = 200_000;

    /// <summary>Runs one command.</summary>
    /// <param name="formatter">The formatter.</param>
    /// <param name="args">The command.</param>
    /// <returns>The process exit code.</returns>
    public static int Run(ISmokeFormatter formatter, string[] args)
    {
        Console.OutputEncoding = new UTF8Encoding(false);
        switch (args)
        {
            case ["smoke"]:
                foreach (var item in SmokeCases.All)
                {
                    Console.WriteLine($"{item.Id}\t{Escape(Attempt(formatter, item))}");
                }

                return 0;
            case ["alloc"]:
                foreach (var item in SmokeCases.PerTick)
                {
                    Console.WriteLine(Measure(formatter, item));
                }

                return 0;
            default:
                Console.Error.WriteLine("usage: Hardgate.<Name> (smoke | alloc)");
                return 1;
        }
    }

    static string Attempt(ISmokeFormatter formatter, SmokeCase item)
    {
        try
        {
            return formatter.Format(item.Pattern, item.Locale, item.Values);
        }
        catch (Exception exception)
        {
            return $"<error:{exception.GetType().Name}>";
        }
    }

    // The tick counter changes the count every call, as a HUD would; the values dictionary is reused.
    static string Measure(ISmokeFormatter formatter, SmokeCase item)
    {
        var pattern = item.Pattern;
        var values = new Dictionary<string, object?>(item.Values);
        var counted = values.ContainsKey("count") ? "count" : values.ContainsKey("score") ? "score" : null;
        for (var tick = 0; tick < Warmup; tick++)
        {
            Tick(formatter, pattern, item.Locale, values, counted, tick);
        }

        var bytes = GC.GetAllocatedBytesForCurrentThread();
        var clock = Stopwatch.StartNew();
        for (var tick = 0; tick < Iterations; tick++)
        {
            Tick(formatter, pattern, item.Locale, values, counted, tick);
        }

        clock.Stop();
        var allocated = (GC.GetAllocatedBytesForCurrentThread() - bytes) / (double)Iterations;
        var nanoseconds = clock.Elapsed.TotalNanoseconds / Iterations;
        return FormattableString.Invariant($"{item.Id}\t{allocated:F0} B/call\t{nanoseconds:F0} ns/call");
    }

    static void Tick(ISmokeFormatter formatter, string pattern, string locale, Dictionary<string, object?> values,
        string? counted, int tick)
    {
        if (counted is not null)
        {
            values[counted] = tick % 100;
        }

        _ = formatter.Format(pattern, locale, values);
    }

    static string Escape(string text) => text.Replace("\n", "\\n", StringComparison.Ordinal);
}
