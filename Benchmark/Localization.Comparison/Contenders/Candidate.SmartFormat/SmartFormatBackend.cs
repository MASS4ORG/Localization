using System.Resources;
using SmartFormat.Utilities;

namespace MASS4.LocalizationComparison.Candidates;

/// <summary>
/// SmartFormat's <see cref="LocalizationProvider"/> over real <c>.resources</c> files, so .NET's own culture-parent
/// fallback is what gets measured; the project default is its <see cref="LocalizationProvider.FallbackCulture"/>.
/// </summary>
public sealed class SmartFormatBackend : IBackendFactory, IDisposable
{
    const string BaseName = "strings";

    readonly DirectoryInfo root = Directory.CreateTempSubdirectory("smartformat-axis-b-");
    readonly List<ResourceManager> managers = [];

    /// <inheritdoc/>
    public string Name => "smartformat";

    /// <summary>Creates a provider; a requested preset maps onto .NET's culture-parent chain, and edges do not
    /// exist.</summary>
    /// <param name="setup">The setup.</param>
    /// <returns>The context.</returns>
    public IBackendContext Create(BackendSetup setup)
    {
        if (setup.Edges is not null)
        {
            throw new NotSupportedException("LocalizationProvider has one FallbackCulture and no per-locale edges");
        }

        var directory = root.CreateSubdirectory(managers.Count.ToString(CultureInfo.InvariantCulture));
        Write(Path.Combine(directory.FullName, BaseName + ".resources"), new Dictionary<string, string>());
        foreach (var (locale, keys) in setup.Tables)
        {
            Write(Path.Combine(directory.FullName, $"{BaseName}.{locale}.resources"), keys);
        }

        var manager = ResourceManager.CreateFileBasedResourceManager(BaseName, directory.FullName, null);
        managers.Add(manager);
        var provider = new LocalizationProvider(true, manager)
        {
            FallbackCulture = CultureInfo.GetCultureInfo(setup.DefaultLocale),
            ReturnNameIfNotFound = true,
        };
        return new Context(provider, CultureInfo.GetCultureInfo(setup.DefaultLocale));
    }

    /// <summary>Releases the resource files and deletes their directory.</summary>
    public void Dispose()
    {
        foreach (var manager in managers)
        {
            manager.ReleaseAllResources();
        }

        root.Delete(recursive: true);
    }

    static void Write(string path, IReadOnlyDictionary<string, string> keys)
    {
        using var writer = new ResourceWriter(path);
        foreach (var (key, text) in keys)
        {
            writer.AddResource(key, text);
        }
    }

    sealed class Context(LocalizationProvider provider, CultureInfo culture) : IBackendContext
    {
        public void SetLocale(string locale) => culture = CultureInfo.GetCultureInfo(locale);

        public string Translate(string key) => provider.GetString(key, culture) ?? key;
    }
}
