namespace Build;

/// <summary>
/// Defines project-specific settings and feature hooks for the shared MASS4 build.
/// </summary>
sealed partial class Build
{
    const string ProductName = "Localization";
    const string DefaultGithubRepository = "mass4org/Localization";
    const string DefaultGitlabProjectPath = "mass4org/localization";
    const string ReleaseBotEmail = "massa+github@brunomassa.com";
    const string NuGetPackagePrefix = "MASS4.";
    const string PackageAuthors = "Bruno Massa";
    const string PackageProjectUrl = "https://github.com/mass4org/Localization";
    const string PackageRepositoryUrl = "https://github.com/mass4org/Localization.git";
    const string PackageTags = "localization ICU messageformat CLDR";

    const bool DefaultPublishSelfContained = false;
    const bool DefaultPublishSingleFile = false;
    const bool DefaultPublishTrimmed = false;

    const string DefaultConfiguration = "Release";
    const string TestReportArgument = "--report-xunit-trx";

    IEnumerable<Project> ReleaseProjects => PackableProjects;
    IEnumerable<Project> VersionedProjects => PackableProjects;

    AbsolutePath PublishOutput(Project project) => PublishDir / project.Name;
    Dictionary<string, object> MsBuildProperties => [];
    Target[] RestoreDependencies => [];
    Target[] PackDependencies => [Publish];
    Target[] ReleaseCommitDependencies => [UpdateProjectVersions];

    [Parameter("Framework for published release archives (default: net10.0). NuGet packages include all target frameworks.")]
    readonly string PublishFramework = "net10.0";

    partial void ConfigurePublish(Project project, ref DotNetPublishSettings settings) =>
        settings = settings.SetFramework(PublishFramework);
}
