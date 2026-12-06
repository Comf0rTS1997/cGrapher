using CGrapher.Core.Export;

namespace CGrapher.App.Export;

public sealed partial class ExportDialogViewModel
{
    private static readonly ExportRasterSizing[] sizings = [ExportRasterSizing.Scale, ExportRasterSizing.Dpi];

    // Custom stays chosen even when its value matches a preset, until a preset is picked.
    private bool customScale;
    private bool customDpi;

    public double MinScale => ExportRasterOptions.MinScale;

    public double MaxScale => ExportRasterOptions.MaxScale;

    public double MinDpi => ExportRasterOptions.MinDpi;

    public double MaxDpi => ExportRasterOptions.MaxDpi;

    public double MinJpegQuality => ExportRasterOptions.MinJpegQuality;

    public double MaxJpegQuality => ExportRasterOptions.MaxJpegQuality;

    public int SizingIndex
    {
        get => Array.IndexOf(sizings, options.Raster.Sizing);
        set => Choose(sizings, value, options.Raster.Sizing, sizing => UpdateRaster(raster => raster with { Sizing = sizing }));
    }

    public bool IsScaleSizing => IsRaster && options.Raster.Sizing == ExportRasterSizing.Scale;

    public bool IsDpiSizing => IsRaster && options.Raster.Sizing == ExportRasterSizing.Dpi;

    /// <summary>Gets or sets the chosen scale preset; the position after the presets is Custom.</summary>
    public int ScalePresetIndex
    {
        get => PresetIndex(ExportRasterOptions.ScalePresets, options.Raster.Scale, customScale);
        set => ChoosePreset(ExportRasterOptions.ScalePresets, value, ScalePresetIndex, custom => customScale = custom, scale => UpdateRaster(raster => raster with { Scale = scale }));
    }

    public bool IsCustomScale => IsScaleSizing && ScalePresetIndex == ExportRasterOptions.ScalePresets.Count;

    public double Scale
    {
        get => options.Raster.Scale;
        set => ChangeNumber(value, options.Raster.Scale, scale => UpdateRaster(raster => raster with { Scale = scale }));
    }

    /// <summary>Gets or sets the chosen resolution preset; the position after the presets is Custom.</summary>
    public int DpiPresetIndex
    {
        get => PresetIndex(ExportRasterOptions.DpiPresets, options.Raster.Dpi, customDpi);
        set => ChoosePreset(ExportRasterOptions.DpiPresets, value, DpiPresetIndex, custom => customDpi = custom, dpi => UpdateRaster(raster => raster with { Dpi = dpi }));
    }

    public bool IsCustomDpi => IsDpiSizing && DpiPresetIndex == ExportRasterOptions.DpiPresets.Count;

    public double Dpi
    {
        get => options.Raster.Dpi;
        set => ChangeNumber(Math.Round(value), options.Raster.Dpi, dpi => UpdateRaster(raster => raster with { Dpi = (int)dpi }));
    }

    public double JpegQuality
    {
        get => options.Raster.JpegQuality;
        set => ChangeNumber(Math.Round(value), options.Raster.JpegQuality, quality => UpdateRaster(raster => raster with { JpegQuality = (int)quality }));
    }

    private static int PresetIndex<T>(IReadOnlyList<T> presets, T value, bool custom)
    {
        var index = presets.ToList().IndexOf(value);
        return custom || index < 0 ? presets.Count : index;
    }

    private void ChoosePreset<T>(IReadOnlyList<T> presets, int index, int current, Action<bool> setCustom, Action<T> apply)
    {
        if (index < 0 || index > presets.Count || index == current)
        {
            return;
        }

        setCustom(index == presets.Count);
        if (index < presets.Count)
        {
            apply(presets[index]);
            return;
        }

        Refresh();
    }

    private void UpdateRaster(Func<ExportRasterOptions, ExportRasterOptions> change) => Update(options with { Raster = change(options.Raster) });
}
