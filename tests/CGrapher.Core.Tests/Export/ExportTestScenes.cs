using CGrapher.Core.Export;
using CGrapher.Core.Model;
using CGrapher.Core.Palette;
using CGrapher.Core.Serialization;

namespace CGrapher.Core.Tests.Export;

/// <summary>Loads the sample diagram and builds export scenes with the fake text layout.</summary>
internal static class ExportTestScenes
{
    public const string ImageId = "i1";

    private static readonly string orderPipelinePath = Path.Combine(AppContext.BaseDirectory, "Samples", "order-pipeline.cgraph");

    private static readonly HashSet<string> noSelection = [];

    public static DiagramDocument Sample() => new DiagramFileSerializer().Deserialize(File.ReadAllText(orderPipelinePath));

    public static ExportOptions Options(ExportFormat format) => ExportOptions.DefaultFor(format);

    /// <summary>Default options of the format with the theme fixed to light, so results do not depend on the app theme.</summary>
    public static ExportOptions LightOptions(ExportFormat format)
    {
        var options = ExportOptions.DefaultFor(format);
        return options with { Common = options.Common with { Theme = ExportTheme.Light } };
    }

    public static ExportOptions WithCommon(ExportOptions options, Func<ExportCommonOptions, ExportCommonOptions> change) =>
        options with { Common = change(options.Common) };

    public static ExportScene Build(DiagramDocument document, ExportOptions options) => Build(document, noSelection, options, PaletteTheme.Light);

    public static ExportScene Build(DiagramDocument document, ExportOptions options, DiagramTextMetrics textMetrics) =>
        new ExportSceneBuilder(new ExportTestTextLayout()).Build(new ExportSceneRequest(document, noSelection, options, PaletteTheme.Light, textMetrics));

    public static ExportScene Build(DiagramDocument document, IReadOnlySet<string> selectedIds, ExportOptions options, PaletteTheme appTheme) =>
        new ExportSceneBuilder(new ExportTestTextLayout()).Build(new ExportSceneRequest(document, selectedIds, options, appTheme, DiagramTextMetrics.Default));

    /// <summary>Adds a 64 × 32 PNG to the document's image store.</summary>
    public static void AddImage(DiagramDocument document) =>
        document.AddImage(new DiagramImage(ImageId, DiagramImageFormat.PngMimeType, TestDiagrams.PngImage(64, 32)));

    public static IReadOnlyList<T> OfType<T>(ExportScene scene)
        where T : ExportPrimitive => scene.AllPrimitives().OfType<T>().ToArray();

    public static IReadOnlyList<ExportPrimitive> WithRole(ExportScene scene, ExportPrimitiveRole role) =>
        scene.AllPrimitives().Where(primitive => primitive.Role == role).ToArray();
}
