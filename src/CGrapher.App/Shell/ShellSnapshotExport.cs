using CGrapher.App.Export;
using CGrapher.Core.Export;

namespace CGrapher.App.Shell;

/// <summary>The `--export` half of snapshot mode: writes the open diagram to a file with saved or default options, exactly as the export dialog would.</summary>
public sealed class ShellSnapshotExport
{
    private readonly ExportService exports;
    private readonly ExportOptionsSerializer serializer;
    private readonly ShellDocumentService documents;

    public ShellSnapshotExport(ExportService exports, ExportOptionsSerializer serializer, ShellDocumentService documents)
    {
        this.exports = exports;
        this.serializer = serializer;
        this.documents = documents;
    }

    /// <summary>Exports the open diagram; options come from the JSON file when given (their format is replaced), else the format's defaults.</summary>
    public async Task RunAsync(ExportFormat format, string outputPath, string? optionsPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(outputPath);
        var options = ReadOptions(format, optionsPath);
        var folder = Path.GetDirectoryName(outputPath);
        if (!string.IsNullOrEmpty(folder))
        {
            Directory.CreateDirectory(folder);
        }

        var scene = exports.BuildScene(options);
        await exports.WriteAsync(scene, options, ExportFileNames.DocumentName(documents.DisplayName), outputPath);
    }

    private ExportOptions ReadOptions(ExportFormat format, string? optionsPath)
    {
        if (optionsPath is null)
        {
            return ExportOptions.DefaultFor(format);
        }

        var options = serializer.Deserialize(File.ReadAllText(optionsPath)) with { Format = format };
        options.EnsureValid();
        return options;
    }
}
