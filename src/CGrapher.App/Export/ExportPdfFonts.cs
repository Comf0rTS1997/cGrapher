using System.Collections.Concurrent;
using System.Diagnostics;
using CGrapher.Core.Export;
using CGrapher.Pdf;

namespace CGrapher.App.Export;

/// <summary>A font file to write PDF text with, and the styles to imitate because the file lacks them.</summary>
public sealed record ExportPdfFace(PdfTrueTypeFont Program, PdfFontSimulation Simulation);

/// <summary>Static Segoe UI faces from the Windows Fonts folder, each read and parsed once; Segoe UI Variable has no static faces to embed.</summary>
public sealed class ExportPdfFonts
{
    private const string FontFileExtension = ".ttf";
    private const string RegularFace = "segoeui";
    private const int BoldWeight = 700;

    // Face files by semibold, bold and italic; the canvas draws bold labels semibold, which Segoe UI ships as a family of its own.
    private static readonly Dictionary<(bool Semibold, bool Bold, bool Italic), string> faceFiles = new()
    {
        [(false, false, false)] = RegularFace,
        [(false, true, false)] = "segoeuib",
        [(false, false, true)] = "segoeuii",
        [(false, true, true)] = "segoeuiz",
        [(true, false, false)] = "seguisb",
        [(true, false, true)] = "seguisbi",
    };

    private readonly string fontFolder;
    private readonly ConcurrentDictionary<string, Lazy<PdfTrueTypeFont?>> programs = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Creates the faces reading font files from the folder, normally %WINDIR%\Fonts.</summary>
    public ExportPdfFonts(string fontFolder)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fontFolder);
        this.fontFolder = fontFolder;
    }

    /// <summary>The face for the font: its own style file, else the regular face with simulated weight and slant; null when neither file can be used.</summary>
    public ExportPdfFace? Resolve(ExportFont font)
    {
        ArgumentNullException.ThrowIfNull(font);
        var bold = font.Weight >= BoldWeight;
        var semibold = !bold && font.Weight >= ExportFont.SemiBoldWeight;
        if (Program(faceFiles[(semibold, bold, font.Italic)]) is { } styled)
        {
            return new ExportPdfFace(styled, PdfFontSimulation.None);
        }

        // A style file missing from a trimmed Windows install falls back to the regular face with simulated weight and slant.
        var simulation = (bold || semibold ? PdfFontSimulation.Bold : PdfFontSimulation.None) | (font.Italic ? PdfFontSimulation.Italic : PdfFontSimulation.None);
        return Program(RegularFace) is { } regular ? new ExportPdfFace(regular, simulation) : null;
    }

    private PdfTrueTypeFont? Program(string face) => programs.GetOrAdd(face, name => new Lazy<PdfTrueTypeFont?>(() => Load(name))).Value;

    // Missing or malformed files leave the face out, so its text is drawn as outlines; read errors fail the export.
    private PdfTrueTypeFont? Load(string face)
    {
        var path = Path.Combine(fontFolder, face + FontFileExtension);
        if (!File.Exists(path))
        {
            Trace.TraceWarning($"PDF export: the font file {path} is missing.");
            return null;
        }

        try
        {
            return PdfTrueTypeFont.Parse(File.ReadAllBytes(path));
        }
        catch (PdfFontFormatException exception)
        {
            Trace.TraceWarning($"PDF export: the font file {path} cannot be embedded: {exception.Message}");
            return null;
        }
    }
}
