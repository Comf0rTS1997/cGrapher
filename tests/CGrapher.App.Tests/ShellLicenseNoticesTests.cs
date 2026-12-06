using System.Text.Json;
using System.Text.RegularExpressions;

namespace CGrapher.App.Tests;

/// <summary>Drift guard: THIRD-PARTY-NOTICES.txt names exactly the packages whose files the app redistributes.</summary>
public sealed partial class ShellLicenseNoticesTests
{
    private const string SolutionFileName = "cGrapher.slnx";
    private const string NoticesFileName = "THIRD-PARTY-NOTICES.txt";
    private const string AppAssetsPath = "src/CGrapher.App/obj/project.assets.json";
    private const string PackageType = "package";
    private const string EmptyFolderMarker = "_._";
    private const string RuntimePackInfix = ".Runtime.";
    private const char RuntimeTargetSeparator = '/';
    private const char VersionRangeSeparator = ',';
    private const string VersionRangeBrackets = "[]()";

    // Asset groups whose files are copied next to the app.
    private static readonly string[] shippedAssetGroups = ["runtime", "native", "resource"];

    private readonly string root = FindRepositoryRoot();

    [Fact]
    public void EveryShippedPackageHasANotice()
    {
        var missing = ReadShippedPackages().Except(ReadNoticedPackages(), StringComparer.OrdinalIgnoreCase).Order();

        Assert.Empty(missing);
    }

    [Fact]
    public void EveryNoticedPackageIsStillShipped()
    {
        var stale = ReadNoticedPackages().Except(ReadShippedPackages(), StringComparer.OrdinalIgnoreCase).Order();

        Assert.Empty(stale);
    }

    [GeneratedRegex(@"^Package: (?<id>\S+) (?<version>\S+)$")]
    private static partial Regex PackageLine();

    private static string FindRepositoryRoot()
    {
        for (var folder = new DirectoryInfo(AppContext.BaseDirectory); folder is not null; folder = folder.Parent)
        {
            if (File.Exists(Path.Combine(folder.FullName, SolutionFileName)))
            {
                return folder.FullName;
            }
        }

        throw new DirectoryNotFoundException($"No folder above {AppContext.BaseDirectory} contains {SolutionFileName}.");
    }

    private HashSet<string> ReadNoticedPackages()
    {
        return File.ReadLines(Path.Combine(root, NoticesFileName))
            .Select(line => PackageLine().Match(line))
            .Where(match => match.Success)
            .Select(match => PackageKey(match.Groups["id"].Value, match.Groups["version"].Value))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
    }

    private HashSet<string> ReadShippedPackages()
    {
        var assetsPath = Path.Combine(root, AppAssetsPath);
        Assert.True(File.Exists(assetsPath), $"{assetsPath} is missing; restore the solution first.");
        using var assets = JsonDocument.Parse(File.ReadAllBytes(assetsPath));
        var shipped = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var target in assets.RootElement.GetProperty("targets").EnumerateObject())
        {
            // Only the runtime-specific targets list the files a runtime-specific build copies.
            if (!target.Name.Contains(RuntimeTargetSeparator))
            {
                continue;
            }

            foreach (var library in target.Value.EnumerateObject())
            {
                if (library.Value.GetProperty("type").GetString() == PackageType && ShipsFiles(library.Value))
                {
                    shipped.Add(library.Name);
                }
            }
        }

        shipped.UnionWith(ReadRuntimePacks(assets.RootElement.GetProperty("project")));
        return shipped;
    }

    private static bool ShipsFiles(JsonElement library)
    {
        return shippedAssetGroups
            .Where(group => library.TryGetProperty(group, out _))
            .SelectMany(group => library.GetProperty(group).EnumerateObject())
            .Select(asset => asset.Name)
            .Any(path => Path.GetFileName(path) != EmptyFolderMarker);
    }

    // A self-contained build also copies the runtime packs of the frameworks it references, which the assets file lists as downloads.
    private static IEnumerable<string> ReadRuntimePacks(JsonElement project)
    {
        var runtimes = project.GetProperty("runtimes").EnumerateObject().Select(runtime => runtime.Name).ToArray();
        foreach (var framework in project.GetProperty("frameworks").EnumerateObject())
        {
            var references = framework.Value.GetProperty("frameworkReferences").EnumerateObject().Select(reference => reference.Name).ToArray();
            foreach (var download in framework.Value.GetProperty("downloadDependencies").EnumerateArray())
            {
                var name = download.GetProperty("name").GetString() ?? string.Empty;
                if (IsRuntimePack(name, references, runtimes))
                {
                    yield return PackageKey(name, ExactVersion(download.GetProperty("version").GetString() ?? string.Empty));
                }
            }
        }
    }

    // .NET runtime packs are named "<framework>.Runtime.<rid>"; the Windows SDK projection pack is its framework name minus ".Windows".
    private static bool IsRuntimePack(string name, string[] frameworks, string[] runtimes)
    {
        return frameworks.Any(framework =>
            runtimes.Any(runtime => string.Equals(name, framework + RuntimePackInfix + runtime, StringComparison.OrdinalIgnoreCase))
            || framework.StartsWith(name + '.', StringComparison.OrdinalIgnoreCase));
    }

    // Runtime pack downloads pin one version as a range such as "[11.0.0, 11.0.0]".
    private static string ExactVersion(string range)
    {
        return range.Split(VersionRangeSeparator)[0].Trim().Trim(VersionRangeBrackets.ToCharArray());
    }

    private static string PackageKey(string id, string version) => $"{id}/{version}";
}
