using System.Collections.Concurrent;
using System.Diagnostics;
using System.Runtime.InteropServices;
using CGrapher.App.Common;
using CGrapher.Core.Export;
using CGrapher.Pdf;

namespace CGrapher.App.Export;

/// <summary>A font program to write PDF text with, and the styles to imitate because the face lacks them.</summary>
public sealed record ExportPdfFace(PdfTrueTypeFont Program, PdfFontSimulation Simulation);

/// <summary>Installed faces for PDF text, each found and parsed once: the text's own family when it embeds, else the default family, else static Segoe UI.</summary>
public sealed class ExportPdfFonts
{
    // Segoe UI Variable, the design family, is a variable font with no static faces; its static sibling stands in for it.
    private const string StaticStandInFamily = AppTextFont.FallbackFamily;

    private readonly ExportPdfFontLocator locator;
    private readonly AppTextFont textFont;
    private readonly ConcurrentDictionary<FaceKey, Lazy<ExportPdfFace?>> faces = new();
    private readonly ConcurrentDictionary<string, bool> reportedFallbacks = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Families resolve through the app font first, so the PDF uses the family the canvas draws.</summary>
    public ExportPdfFonts(ExportPdfFontLocator locator, AppTextFont textFont)
    {
        this.locator = locator;
        this.textFont = textFont;
    }

    /// <summary>The face for the font: its family's when that embeds as static TrueType, else the default family's, else static Segoe UI's; null when none can be used.</summary>
    public ExportPdfFace? Resolve(ExportFont font, string defaultFamily)
    {
        ArgumentNullException.ThrowIfNull(font);
        ArgumentException.ThrowIfNullOrWhiteSpace(defaultFamily);
        var family = textFont.Resolve(font.Family);
        if (Face(family, font) is { } own)
        {
            return own;
        }

        // The app's own family, which also stands in for families that are not installed, looks closest to its static sibling.
        if (string.Equals(family, textFont.FamilyName, StringComparison.OrdinalIgnoreCase))
        {
            return Face(StaticStandInFamily, font);
        }

        var fallback = Face(textFont.Resolve(defaultFamily), font) ?? Face(StaticStandInFamily, font);
        ReportFallback(family, fallback);
        return fallback;
    }

    private ExportPdfFace? Face(string family, ExportFont font) =>
        faces.GetOrAdd(new FaceKey(family, font.Weight, font.Italic), key => new Lazy<ExportPdfFace?>(() => Load(key))).Value;

    // Faces that are missing, not static TrueType or not licensed for embedding are left out, so their text falls back.
    private ExportPdfFace? Load(FaceKey key)
    {
        ExportPdfFace? face;
        try
        {
            face = locator.Find(key.Family, key.Weight, key.Italic);
        }
        catch (PdfFontFormatException exception)
        {
            Trace.TraceWarning($"PDF export: {key.Family} cannot be embedded: {exception.Message}");
            return null;
        }
        catch (COMException exception)
        {
            Trace.TraceWarning($"PDF export: DirectWrite cannot read {key.Family}: {exception.Message}");
            return null;
        }

        if (face is null)
        {
            Trace.TraceWarning($"PDF export: the font family {key.Family} is not installed.");
            return null;
        }

        if (face.Program.IsVariable)
        {
            Trace.TraceWarning($"PDF export: {key.Family} is a variable font, whose embedded outlines would only show its default instance.");
            return null;
        }

        if (!face.Program.Embedding.AllowsEmbedding())
        {
            Trace.TraceWarning($"PDF export: {key.Family} does not allow embedding ({face.Program.Embedding}).");
            return null;
        }

        return face;
    }

    // Each family is reported once a session, not once a line.
    private void ReportFallback(string family, ExportPdfFace? fallback)
    {
        if (!reportedFallbacks.TryAdd(family, true))
        {
            return;
        }

        Trace.TraceWarning(fallback is null
            ? $"PDF export: no face of {family} or the default family can be embedded, so their text is drawn as outlines."
            : $"PDF export: {family} cannot be embedded, so its text is written in {fallback.Program.FamilyName} instead.");
    }

    private readonly record struct FaceKey(string Family, int Weight, bool Italic);
}
