using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Xml.Linq;

var root = Directory.GetCurrentDirectory();
var manifest = JsonNode.Parse(File.ReadAllText(Path.Combine(root, "cldr-manifest.json")))!;
var rules = new Dictionary<(string Kind, string Locale), List<(string Category, string Rule)>>();
var samples = 0;
foreach (var file in manifest["files"]!.AsArray())
{
    var path = Path.Combine(root, file!["path"]!.GetValue<string>());
    var hash = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path))).ToLowerInvariant();
    if (hash != file["sha256"]!.GetValue<string>())
    {
        throw new InvalidDataException($"CLDR hash differs: {path}");
    }

    var document = XDocument.Load(path);
    foreach (var group in document.Descendants("pluralRules"))
    {
        var kind = group.Parent!.Attribute("type")!.Value;
        var entries = group.Elements("pluralRule")
            .Select(rule => (Category: rule.Attribute("count")!.Value, Rule: rule.Value.Split('@')[0].Trim()))
            .ToList();
        foreach (var locale in group.Attribute("locales")!.Value.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            rules[(kind, locale)] = entries;
        }

        foreach (var rule in group.Elements("pluralRule"))
        {
            var category = rule.Attribute("count")!.Value;
            var annotations = rule.Value.Split('@').Skip(1);
            foreach (var annotation in annotations)
            {
                foreach (Match match in Regex.Matches(annotation, @"(?<![\w.])\d+(?:\.\d+)?(?:c\d+)?"))
                {
                    if (match.Value.Contains('c'))
                    {
                        continue;
                    }

                    var actual = Select(entries, match.Value);
                    if (actual != category)
                    {
                        throw new InvalidDataException($"CLDR sample {kind} {match.Value}: {actual} != {category}");
                    }

                    samples++;
                }
            }
        }
    }
}

var corpusPath = Path.Combine(root, "Localization.Tests/corpus/plurals.json");
var corpus = JsonNode.Parse(File.ReadAllText(corpusPath))!;
var changes = 0;
foreach (var item in corpus["cases"]!.AsArray())
{
    var locale = item!["locale"]!.GetValue<string>().Replace('-', '_');
    var kind = item["kind"]!.GetValue<string>();
    while (!rules.ContainsKey((kind, locale)) && locale.Contains('_'))
    {
        locale = locale[..locale.LastIndexOf('_')];
    }

    var entries = rules.GetValueOrDefault((kind, locale)) ?? [("other", "")];
    var category = Select(entries, item["number"]!.GetValue<string>());
    if (category != item["reference"]!.GetValue<string>())
    {
        Console.WriteLine($"{item["id"]}: {item["reference"]} -> {category}");
        changes++;
    }

    item["reference"] = category;
}

corpus["referenceSource"] = "CLDR 48.1 release-48-1; independent textual rule interpreter tools/RegeneratePluralReferences.cs; cldr-manifest.json hashes";
var options = new JsonSerializerOptions
{
    WriteIndented = true,
    NewLine = "\n",
    Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
};
WriteIfChanged(corpusPath, corpus.ToJsonString(options) + "\n");
Console.WriteLine($"Validated {samples} ordinary CLDR sample points; regenerated {corpus["cases"]!.AsArray().Count} references, {changes} version deltas.");

var referenceDocuments = new Dictionary<string, XDocument>();
foreach (var file in manifest["referenceFiles"]!.AsArray())
{
    var path = Path.Combine(root, file!["path"]!.GetValue<string>());
    var hash = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path))).ToLowerInvariant();
    if (hash != file["sha256"]!.GetValue<string>())
    {
        throw new InvalidDataException($"CLDR reference hash differs: {path}");
    }

    referenceDocuments[Path.GetFileNameWithoutExtension(path)] = XDocument.Load(path);
}

var shortPattern = referenceDocuments["en"].Descendants("calendar")
    .Single(calendar => (string?)calendar.Attribute("type") == "gregorian")
    .Descendants("dateFormatLength").Single(length => (string?)length.Attribute("type") == "short")
    .Descendants("pattern").Single().Value;
var frenchGroup = referenceDocuments["fr"].Descendants("symbols")
    .Single(symbols => (string?)symbols.Attribute("numberSystem") == "latn").Element("group")!.Value;
var edgePath = Path.Combine(root, "Localization.Tests/corpus/format-edge.json");
var edge = JsonNode.Parse(File.ReadAllText(edgePath))!;
foreach (var item in edge["cases"]!.AsArray())
{
    if (item!["id"]!.GetValue<string>() == "fr.plural.million")
    {
        item["reference"] = "1" + frenchGroup + "000" + frenchGroup + "000 de fichiers";
    }
    else if (item["id"]!.GetValue<string>() == "en.date.short")
    {
        var date = DateTime.Parse(item["values"]!["when"]!["value"]!.GetValue<string>(),
            CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
        item["reference"] = "Saved " + date.ToString(shortPattern, CultureInfo.InvariantCulture);
    }
}

WriteIfChanged(edgePath, edge.ToJsonString(options) + "\n");
Console.WriteLine("Re-derived English short-date and French grouping references from pinned CLDR 48.1 XML.");

static void WriteIfChanged(string path, string text)
{
    if (File.ReadAllText(path) != text)
    {
        File.WriteAllText(path, text, new UTF8Encoding(false));
    }
}

static string Select(List<(string Category, string Rule)> entries, string text)
{
    var absolute = text.TrimStart('-', '+');
    var number = decimal.Parse(absolute, CultureInfo.InvariantCulture);
    var fraction = absolute.Contains('.') ? absolute[(absolute.IndexOf('.') + 1)..] : "";
    var trimmed = fraction.TrimEnd('0');
    var operands = new Dictionary<char, decimal>
    {
        ['n'] = number,
        ['i'] = decimal.Truncate(number),
        ['v'] = fraction.Length,
        ['w'] = trimmed.Length,
        ['f'] = fraction.Length == 0 ? 0 : decimal.Parse(fraction, CultureInfo.InvariantCulture),
        ['t'] = trimmed.Length == 0 ? 0 : decimal.Parse(trimmed, CultureInfo.InvariantCulture),
        ['c'] = 0,
        ['e'] = 0,
    };

    foreach (var (category, rule) in entries)
    {
        if (rule.Length == 0 || rule.Split(" or ").Any(or => or.Split(" and ").All(and => Relation(and, operands))))
        {
            return category;
        }
    }

    return "other";
}

static bool Relation(string text, Dictionary<char, decimal> operands)
{
    var match = Regex.Match(text.Trim(), @"^([nivwftce])(?:\s*%\s*(\d+))?\s*(!=|=)\s*(.+)$");
    if (!match.Success)
    {
        throw new InvalidDataException($"Unsupported CLDR relation: {text}");
    }

    var value = operands[match.Groups[1].Value[0]];
    if (match.Groups[2].Success)
    {
        value %= decimal.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture);
    }

    var contains = value == decimal.Truncate(value) && match.Groups[4].Value.Split(',').Any(range =>
    {
        var bounds = range.Trim().Split("..");
        var lower = decimal.Parse(bounds[0], CultureInfo.InvariantCulture);
        var upper = decimal.Parse(bounds[^1], CultureInfo.InvariantCulture);
        return value >= lower && value <= upper;
    });
    return match.Groups[3].Value == "=" ? contains : !contains;
}
