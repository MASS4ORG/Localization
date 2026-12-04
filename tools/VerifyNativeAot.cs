using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

if (!File.Exists("Localization.slnx") || RuntimeInformation.ProcessArchitecture != Architecture.X64)
{
    throw new InvalidOperationException("Run from the Localization repository root on x64.");
}

var rid = OperatingSystem.IsWindows() ? "win-x64" : "linux-x64";
if (!OperatingSystem.IsWindows() && !OperatingSystem.IsLinux())
{
    throw new PlatformNotSupportedException("Native checks currently support Windows and Linux.");
}

var output = Path.GetFullPath(Path.Combine(".local", "native", rid, Guid.NewGuid().ToString("N")));
Directory.CreateDirectory(output);
var commit = (await Run("git", ["rev-parse", "HEAD"])).Trim();
var dirty = (await Run("git", ["status", "--porcelain"])).Length != 0;
var sdk = (await Run("dotnet", ["--version"])).Trim();
var probes = new List<Probe>();
foreach (var name in new[] { "Empty", "Localization", "Localization.Locales" })
{
    var directory = Path.Combine(output, name);
    var nativeDirectory = Path.Combine(directory, "native");
    var jitDirectory = Path.Combine(directory, "jit");
    Directory.CreateDirectory(directory);
    var project = name switch
    {
        "Empty" => "Localization.Native.Empty",
        "Localization" => "Localization.Native.Runtime",
        _ => "Localization.Native.Locales",
    };
    var publish = await Run("dotnet",
        ["publish", project, "-c", "Release", "-r", rid, "-o", nativeDirectory,
            "--artifacts-path", Path.Combine(directory, "artifacts-native"),
            "-p:PublishAot=true", "-p:TrimMode=full", "-p:TrimmerSingleWarn=false",
            "-p:TreatWarningsAsErrors=true", "-p:ILLinkTreatWarningsAsErrors=true",
            "-p:IlcTreatWarningsAsErrors=true", "-p:NoLocalPackages=true", "-m:4", "-nodeReuse:false"],
        Path.Combine(directory, "publish.log"));
    if (Regex.IsMatch(publish, @"warning\s+IL\d+", RegexOptions.IgnoreCase))
    {
        throw new InvalidOperationException("Trim/AOT warning in successful publish.");
    }

    var native = Path.Combine(nativeDirectory, $"Hardgate.{name}" + (OperatingSystem.IsWindows() ? ".exe" : ""));
    if (!File.Exists(native) || new FileInfo(native).Length == 0)
    {
        throw new InvalidOperationException($"Native publish did not produce a nonempty executable: {name}");
    }

    await Run("dotnet", ["build", project, "-c", "Release", "-o", jitDirectory,
        "--artifacts-path", Path.Combine(directory, "artifacts-jit"),
        "-p:PublishAot=false", "-p:NoLocalPackages=true", "-m:4", "-nodeReuse:false"],
        Path.Combine(directory, "build.log"));
    var jit = Path.Combine(jitDirectory, $"Hardgate.{name}.dll");
    var jitSmoke = await Run("dotnet", [jit, "smoke"], Path.Combine(directory, "smoke-jit.txt"));
    var nativeSmoke = await Run(native, ["smoke"], Path.Combine(directory, "smoke-aot.txt"));
    if (jitSmoke != nativeSmoke || nativeSmoke.Contains("<error:", StringComparison.Ordinal))
    {
        throw new InvalidOperationException($"JIT/AOT smoke differs or contains an error: {name}");
    }

    var allocations = await Run(native, ["alloc"], Path.Combine(directory, "alloc-aot.txt"));
    probes.Add(new Probe(name, new FileInfo(native).Length, nativeSmoke, allocations));
}

var report = new Report(rid, sdk, Environment.Version.ToString(), commit, dirty, probes);
var context = new ReportJsonContext(new JsonSerializerOptions { WriteIndented = true, NewLine = "\n" });
var json = JsonSerializer.Serialize(report, context.Report);
await File.WriteAllTextAsync(Path.Combine(output, "report.json"), json + "\n", new UTF8Encoding(false));
Console.WriteLine(json);
Console.WriteLine($"Evidence: {Path.GetRelativePath(Directory.GetCurrentDirectory(), output)}");

static async Task<string> Run(string executable, string[] arguments, string? log = null)
{
    var start = new ProcessStartInfo(executable)
    {
        RedirectStandardOutput = true,
        RedirectStandardError = true,
        StandardOutputEncoding = new UTF8Encoding(false, true),
        StandardErrorEncoding = new UTF8Encoding(false, true),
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
    start.Environment["DOTNET_CLI_UI_LANGUAGE"] = "en-US";
    using var process = Process.Start(start) ?? throw new InvalidOperationException("Cannot start native check command.");
    var stdout = process.StandardOutput.ReadToEndAsync();
    var stderr = process.StandardError.ReadToEndAsync();
    await process.WaitForExitAsync();
    var text = await stdout;
    var errors = await stderr;
    if (log is not null)
    {
        await File.WriteAllTextAsync(log, text + errors, new UTF8Encoding(false));
    }

    if (process.ExitCode != 0)
    {
        throw new InvalidOperationException($"{executable} exited {process.ExitCode}.\n{text}{errors}");
    }

    return text;
}

sealed record Probe(string Name, long NativeBytes, string Smoke, string AotAllocations);
sealed record Report(string Rid, string Sdk, string Runtime, string Commit, bool Dirty, IReadOnlyList<Probe> Probes);

[JsonSerializable(typeof(Report))]
partial class ReportJsonContext : JsonSerializerContext;
