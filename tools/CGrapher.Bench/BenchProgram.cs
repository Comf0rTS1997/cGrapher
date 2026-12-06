using System.Globalization;
using System.Runtime;

namespace CGrapher.Bench;

/// <summary>Generates the benchmark diagrams into artifacts\bench and runs the Core suite on each size.</summary>
internal static class BenchProgram
{
    private const string SizesSwitch = "--sizes";
    private const string TagSwitch = "--tag";
    private const string GenerateOnlySwitch = "--generate-only";
    private const string SolutionFile = "cGrapher.slnx";
    private const string OutputFolder = "artifacts";
    private const string BenchFolder = "bench";
    private const string DefaultTag = "run";
    private const char ListSeparator = ',';
    private const int SuccessExitCode = 0;
    private const int UsageExitCode = 2;
    private const int BytesPerKilobyte = 1024;
    private static readonly int[] defaultSizes = [1000, 10000, 20000];

    public static int Main(string[] args)
    {
        if (!TryParse(args, out var sizes, out var tag, out var generateOnly))
        {
            Console.Error.WriteLine("Usage: CGrapher.Bench [--sizes 1000,10000,20000] [--tag before|after] [--generate-only]");
            return UsageExitCode;
        }

        var folder = Path.Combine(RepositoryRoot(), OutputFolder, BenchFolder);
        Directory.CreateDirectory(folder);
        GCSettings.LatencyMode = GCLatencyMode.Interactive;
        var results = new List<BenchResult>();
        foreach (var nodeCount in sizes)
        {
            var spec = BenchDiagramSpec.ForSize(nodeCount);
            var diagram = BenchDiagramGenerator.Generate(spec);
            var json = diagram.ToJson();
            File.WriteAllText(Path.Combine(folder, spec.Name + ".cgraph"), json);
            Console.WriteLine(Invariant($"{spec.Name}: {diagram.Nodes.Count} nodes ({diagram.SectionCount} sections), {diagram.Wires.Count} wires, {json.Length / BytesPerKilobyte} KB"));
            if (!generateOnly)
            {
                results.AddRange(BenchSuite.Run(spec.Name, json));
            }
        }

        if (!generateOnly)
        {
            var report = Path.Combine(folder, Invariant($"core-{tag}.md"));
            File.WriteAllText(report, BenchReport.Markdown(Invariant($"cGrapher Core benchmarks ({tag})"), results));
            Console.WriteLine(Invariant($"Report written to {report}"));
        }

        return SuccessExitCode;
    }

    private static bool TryParse(string[] args, out int[] sizes, out string tag, out bool generateOnly)
    {
        sizes = defaultSizes;
        tag = DefaultTag;
        generateOnly = false;
        for (var i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case SizesSwitch when i + 1 < args.Length:
                    sizes = args[++i].Split(ListSeparator).Select(value => int.Parse(value, CultureInfo.InvariantCulture)).ToArray();
                    break;
                case TagSwitch when i + 1 < args.Length:
                    tag = args[++i];
                    break;
                case GenerateOnlySwitch:
                    generateOnly = true;
                    break;
                default:
                    return false;
            }
        }

        return true;
    }

    // Output goes under the repository's artifacts folder wherever the tool is started from inside the repository.
    private static string RepositoryRoot()
    {
        for (var folder = new DirectoryInfo(Environment.CurrentDirectory); folder is not null; folder = folder.Parent)
        {
            if (File.Exists(Path.Combine(folder.FullName, SolutionFile)))
            {
                return folder.FullName;
            }
        }

        throw new InvalidOperationException($"Run the benchmark from inside the repository; no {SolutionFile} was found above {Environment.CurrentDirectory}.");
    }

    private static string Invariant(FormattableString text) => text.ToString(CultureInfo.InvariantCulture);
}
