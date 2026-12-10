using CGrapher.Core.Export;
using CGrapher.Core.Model;
using CGrapher.Core.Palette;
using CGrapher.Core.Routing;

namespace CGrapher.Bench;

internal sealed partial class BenchSuite
{
    private const int FileWarmup = 1;
    private const int FileIterations = 5;
    private const int ExportIterations = 3;

    private void RunFiles()
    {
        Add(Samples("file: parse + validate").Repeat(FileWarmup, FileIterations, () => serializer.Deserialize(json)));
        Add(OpenSamples());
        Add(Samples("file: save (serialize)").Repeat(FileWarmup, FileIterations, () => editor.Serialize()));
    }

    // Reloading the open file would only swap equal records in place, so every open starts from a new empty document like opening another file does.
    private BenchResult OpenSamples()
    {
        var samples = Samples("file: open (load + spatial index)");
        for (var i = 0; i < FileWarmup + FileIterations; i++)
        {
            editor.NewDocument();
            editor.Spatial.Refresh();
            if (i < FileWarmup)
            {
                Open();
                continue;
            }

            samples.Time(Open);
        }

        return samples.Result();
    }

    private void Open()
    {
        editor.Load(json);
        editor.Spatial.Refresh();
    }

    private void RunQueries()
    {
        Reload();
        var document = editor.Document;
        Add(Samples("route all wires").Repeat(FileWarmup, FileIterations, () =>
        {
            foreach (var wire in document.Wires)
            {
                _ = WireRouter.Build(document, wire);
            }
        }));
        var builder = new ExportSceneBuilder(text);
        var request = new ExportSceneRequest(document, new HashSet<string>(StringComparer.Ordinal), ExportOptions.DefaultFor(ExportFormat.Png), PaletteTheme.Light, DiagramTextMetrics.Default);
        Add(Samples("export scene build").Repeat(FileWarmup, ExportIterations, () => builder.Build(request)));
    }
}
