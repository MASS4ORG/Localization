using System.Diagnostics;
using System.Text;

if (!File.Exists("Localization.slnx"))
{
    throw new InvalidOperationException("Run from the Localization repository root after PackNuGet.");
}

var feed = Path.GetFullPath(Path.Combine("artifacts", "packages"));
var versions = Directory.GetFiles(feed, "MASS4.Localization.*.nupkg")
    .Select(p => Path.GetFileNameWithoutExtension(p)["MASS4.Localization.".Length..])
    .Where(v => char.IsDigit(v[0]))  // skips MASS4.Localization.Abstractions.* and .Data.Locales.*
    .ToList();
if (versions.Count != 1)
{
    throw new InvalidOperationException($"Expected exactly one MASS4.Localization.<version>.nupkg in {feed}, found {versions.Count}.");
}

var version = versions[0];
foreach (var (tfm, sdk) in new[] { ("net10.0", "10.0.100"), ("net11.0", "11.0.100") })
{
    var dir = Path.Combine(Path.GetTempPath(), "verify-packages-" + Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(dir);
    File.WriteAllText(Path.Combine(dir, "global.json"),
        $$$"""{"sdk":{"version":"{{{sdk}}}","rollForward":"latestFeature"}}""");
    File.WriteAllText(Path.Combine(dir, "nuget.config"), $"""
        <configuration>
          <packageSources>
            <clear />
            <add key="local" value="{feed}" />
            <add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
          </packageSources>
          <packageSourceMapping>
            <packageSource key="local"><package pattern="MASS4.*" /></packageSource>
            <packageSource key="nuget.org"><package pattern="*" /></packageSource>
          </packageSourceMapping>
        </configuration>
        """);
    File.WriteAllText(Path.Combine(dir, "Consumer.csproj"), $"""
        <Project Sdk="Microsoft.NET.Sdk">
          <PropertyGroup>
            <OutputType>Exe</OutputType>
            <TargetFramework>{tfm}</TargetFramework>
            <Nullable>enable</Nullable>
            <ImplicitUsings>enable</ImplicitUsings>
            <TreatWarningsAsErrors>true</TreatWarningsAsErrors>
          </PropertyGroup>
          <ItemGroup>
            <PackageReference Include="MASS4.Localization" Version="[{version}]" />
            <PackageReference Include="MASS4.Localization.Data.Locales" Version="[{version}]" />
          </ItemGroup>
        </Project>
        """);
    File.WriteAllText(Path.Combine(dir, "Program.cs"), """
        using System.Globalization;
        using MASS4.Localization;

        var text = new MessageFormatter().FormatMessage(
            "{count, plural, one {# file} other {# files}}",
            new Dictionary<string, object?> { ["count"] = 2 },
            CultureInfo.GetCultureInfo("en"));
        Console.WriteLine($"{text}|{new CldrLocaleData().Version}");
        """);

    var output = await Run("dotnet", ["run", "--project", dir], dir);
    if (output.Trim() != "2 files|48.1")
    {
        throw new InvalidOperationException($"{tfm}: unexpected output '{output.Trim()}'.");
    }

    Console.WriteLine($"{tfm} (SDK {sdk}): OK, MASS4.Localization {version} -> {output.Trim()}");
    Directory.Delete(dir, true);
}

static async Task<string> Run(string executable, string[] arguments, string workingDirectory)
{
    var start = new ProcessStartInfo(executable)
    {
        WorkingDirectory = workingDirectory,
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

    // A package cached by an earlier run has the same version and would hide a broken one.
    start.Environment["NUGET_PACKAGES"] = Path.Combine(workingDirectory, "packages");
    start.Environment["UseSharedCompilation"] = "false"; // the compiler server would lock files being deleted
    start.Environment["MSBUILDDISABLENODEREUSE"] = "1";
    start.Environment["DOTNET_CLI_UI_LANGUAGE"] = "en-US";
    start.Environment["DOTNET_NOLOGO"] = "1";
    using var process = Process.Start(start) ?? throw new InvalidOperationException("Cannot start dotnet.");
    var stdout = process.StandardOutput.ReadToEndAsync();
    var stderr = process.StandardError.ReadToEndAsync();
    await process.WaitForExitAsync();
    var text = await stdout;
    var errors = await stderr;
    if (process.ExitCode != 0)
    {
        throw new InvalidOperationException($"{executable} exited {process.ExitCode} in {workingDirectory}.\n{text}{errors}");
    }

    return text;
}
