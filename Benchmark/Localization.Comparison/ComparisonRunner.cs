using System.Diagnostics;
using System.Text;
using System.Text.Json;

namespace MASS4.LocalizationComparison;

/// <summary>Builds isolated contenders and runs each against shared formatting and locale references.</summary>
static class ComparisonRunner
{
    static readonly IReadOnlyDictionary<string, string> Contenders = new Dictionary<string, string>
    {
        ["localization"] = "Localization",
        ["messageformat-net"] = "MessageFormatNet",
        ["rh-messageformat"] = "RhMessageFormat",
        ["linguini"] = "Linguini",
        ["smartformat"] = "SmartFormat",
        ["prowl-rosetta"] = "ProwlRosetta",
        ["i18next-net"] = "I18NextNet",
        ["i18next-net-mf8"] = "I18NextNetPinned",
        ["icu4n"] = "Icu4n",
        ["legacy"] = "Zero",
    };

    /// <summary>Lists available contenders or runs the selected names, with --all selecting every contender.</summary>
    public static async Task<int> RunAsync(string[] args)
    {
        Console.OutputEncoding = new UTF8Encoding(false);
        if (args.Length == 0)
        {
            Console.WriteLine("Usage: dotnet run --project Benchmark/Localization.Comparison -- (--all | names...)");
            Console.WriteLine(string.Join(", ", Contenders.Keys));
            return 0;
        }

        var names = args is ["--all"] ? Contenders.Keys.ToArray() : [.. args.Distinct(StringComparer.Ordinal)];
        if (names.Any(name => !Contenders.ContainsKey(name)))
        {
            Console.Error.WriteLine("Unknown contender; run without arguments to list supported names.");
            return 1;
        }

        var root = FindRoot();
        var project = Path.Combine(root, "Benchmark", "Localization.Comparison");
        var output = Path.Combine(root, ".local", "comparison", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(output);
        var build = await Execute(root, ["build", Path.Combine(project, "Localization.Comparison.slnx"),
            "-c", "Release", "-p:NoLocalPackages=true", "-m:4", "-nodeReuse:false"], Path.Combine(output, "build.log"));
        if (build != 0)
        {
            Console.Error.WriteLine($"Comparison build failed; see {output}");
            return build;
        }

        var failures = 0;
        foreach (var name in names)
        {
            var directory = Path.Combine(project, "Contenders", "Candidate." + Contenders[name]);
            var exit = await Execute(root, ["run", "--project", directory, "-c", "Release", "--no-build",
                "--no-restore", "--", output], Path.Combine(output, name + ".log"));
            Console.WriteLine($"{name}: {(exit == 0 ? "completed" : "runner failed")}");
            failures += exit == 0 ? 0 : 1;
        }

        foreach (var path in Directory.EnumerateFiles(output, "*.json").Order(StringComparer.Ordinal))
        {
            using var document = JsonDocument.Parse(await File.ReadAllTextAsync(path));
            var result = document.RootElement;
            var gates = result.GetProperty("gate").EnumerateArray().ToArray();
            var criteria = gates.Length == 0 ? "no formatter axis" :
                $"{gates.Count(gate => gate.GetProperty("passed").GetBoolean())}/{gates.Length} formatter checks";
            var plurals = result.TryGetProperty("plurals", out var plural)
                ? $"; cardinal {plural.GetProperty("cardinalMet")}/{plural.GetProperty("cardinalTotal")}" +
                  $"; ordinal {plural.GetProperty("ordinalMet")}/{plural.GetProperty("ordinalTotal")}" : "";
            Console.WriteLine($"{result.GetProperty("candidate")}: {criteria}{plurals}");
        }

        Console.WriteLine($"Results: {output}");
        return failures == 0 ? 0 : 1;
    }

    static string FindRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "Localization.slnx")))
            {
                return directory.FullName;
            }
        }

        throw new DirectoryNotFoundException("Run from a Localization source checkout.");
    }

    static async Task<int> Execute(string root, string[] arguments, string log)
    {
        var start = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = root,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        foreach (var argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

        start.Environment["CI"] = "true";
        start.Environment["MSBUILDDISABLENODEREUSE"] = "1";
        start.Environment["DOTNET_CLI_USE_MSBUILD_SERVER"] = "0";
        start.Environment["DOTNET_PROCESSOR_COUNT"] = "4";
        start.Environment["DOTNET_CLI_UI_LANGUAGE"] = "en-US";
        using var process = Process.Start(start) ?? throw new InvalidOperationException("Cannot start contender.");
        var stdout = process.StandardOutput.ReadToEndAsync();
        var stderr = process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();
        await File.WriteAllTextAsync(log, await stdout + await stderr, new UTF8Encoding(false));
        return process.ExitCode;
    }
}
