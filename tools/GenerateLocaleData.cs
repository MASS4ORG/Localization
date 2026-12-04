using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Xml.Linq;

var root = Directory.GetCurrentDirectory();
var referenceDirectory = Path.Combine(root, "data/cldr/48.1");
Directory.CreateDirectory(referenceDirectory);
var manifestPath = Path.Combine(root, "cldr-manifest.json");
var manifest = JsonNode.Parse(File.ReadAllText(manifestPath))!;
var pinned = manifest["localeFiles"] as JsonArray;
var sources = new JsonArray();
foreach (var name in new[] { "supplementalData.xml", "likelySubtags.xml" })
{
    var relative = "data/cldr/48.1/" + name;
    var path = Path.Combine(root, relative);
    var hash = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path))).ToLowerInvariant();
    var existing = pinned?.FirstOrDefault(item => item!["path"]!.GetValue<string>() == relative);
    if (existing is null || existing["sha256"]!.GetValue<string>() != hash)
    {
        throw new InvalidDataException("CLDR locale source changed: " + name);
    }

    sources.Add((JsonNode)new JsonObject { ["path"] = relative, ["sha256"] = hash });
}

var parents = XDocument.Load(Path.Combine(referenceDirectory, "supplementalData.xml"))
    .Descendants("parentLocales").Single(element => element.Attribute("component") is null)
    .Elements("parentLocale").SelectMany(element =>
        element.Attribute("locales")!.Value.Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Select(locale => (From: locale, To: element.Attribute("parent")!.Value))).ToList();
var likely = XDocument.Load(Path.Combine(referenceDirectory, "likelySubtags.xml"))
    .Descendants("likelySubtag")
    .Select(element => (From: element.Attribute("from")!.Value, To: element.Attribute("to")!.Value)).ToList();
var output = Path.Combine(root, "Localization.Data.Locales/locale-data.bin");
using var buffer = new MemoryStream();
using (var writer = new BinaryWriter(buffer, new UTF8Encoding(false), leaveOpen: true))
{
    writer.Write("48.1");
    WriteMaps(writer, parents);
    WriteMaps(writer, likely);
}
var generated = buffer.ToArray();
var resourceHash = Convert.ToHexString(SHA256.HashData(generated)).ToLowerInvariant();
if (resourceHash != manifest["localeResourceSha256"]!.GetValue<string>())
{
    throw new InvalidDataException("Generated locale resource differs from its pinned hash.");
}

if (!File.Exists(output) || !File.ReadAllBytes(output).AsSpan().SequenceEqual(generated))
{
    File.WriteAllBytes(output, generated);
}
manifest["localeFiles"] = sources;
manifest["localeResourceSha256"] = resourceHash;
var manifestText = manifest.ToJsonString(new JsonSerializerOptions { WriteIndented = true, NewLine = "\n" }) + "\n";
if (File.ReadAllText(manifestPath) != manifestText)
{
    File.WriteAllText(manifestPath, manifestText, new UTF8Encoding(false));
}
Console.WriteLine($"CLDR 48.1: {parents.Count} parent mappings, {likely.Count} likely-subtag mappings.");

static void WriteMaps(BinaryWriter writer, IReadOnlyCollection<(string From, string To)> values)
{
    writer.Write(values.Count);
    foreach (var value in values.OrderBy(value => value.From, StringComparer.Ordinal))
    {
        writer.Write(value.From.Replace('_', '-'));
        writer.Write(value.To.Replace('_', '-'));
    }
}
