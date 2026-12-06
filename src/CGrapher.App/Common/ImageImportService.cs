using System.Runtime.InteropServices;
using CGrapher.App.Shell;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Windows.Storage;

namespace CGrapher.App.Common;

/// <summary>Picks or receives image files and turns them into downscaled PNG/JPEG bytes for the diagram image store.</summary>
public sealed class ImageImportService
{
    /// <summary>String key for "The image could not be added." plus a reason, for failures outside the import itself.</summary>
    public const string UnexpectedFailureKey = "ImageImportUnexpectedFailure";

    private const string SvgExtension = ".svg";
    private const string UnsupportedKey = "ImageImportUnsupported";
    private const string UndecodableKey = "ImageImportUndecodable";
    private const string TooLargeKey = "ImageImportTooLarge";
    private const string FailedWithReasonKey = "ImageImportFailedWithReason";
    private const string PickerFailedKey = "ImageImportPickerFailed";
    private const string PickerFileTypeKey = "ImageImportPickerFileType";

    private static readonly string[] supportedExtensions = [".png", ".jpg", ".jpeg", ".gif", ".bmp", ".webp", SvgExtension];

    private readonly AppStrings strings;
    private readonly ImageImportSvgRasterizer svgRasterizer;
    private readonly ShellFileDialogService fileDialogs;

    public ImageImportService(AppStrings strings, ImageImportSvgRasterizer svgRasterizer, ShellFileDialogService fileDialogs)
    {
        this.strings = strings;
        this.svgRasterizer = svgRasterizer;
        this.fileDialogs = fileDialogs;
    }

    /// <summary>Gets the file extensions the importer accepts, for pickers and drag-and-drop checks.</summary>
    public static IReadOnlyList<string> SupportedExtensions => supportedExtensions;

    public static bool IsSupportedFile(string fileName)
    {
        ArgumentNullException.ThrowIfNull(fileName);
        return SupportedExtensions.Contains(Path.GetExtension(fileName), StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>Shows the file dialog over the window hosting the element and imports the chosen file.</summary>
    public async Task<ImageImportResult> PickAsync(XamlRoot xamlRoot)
    {
        var windowId = WindowIdOf(xamlRoot);
        IStorageFile file;
        try
        {
            if (PickPath(windowId) is not { } path)
            {
                return ImageImportResult.Cancelled;
            }

            file = await StorageFile.GetFileFromPathAsync(path);
        }
        catch (Exception exception) when (exception is COMException or IOException or UnauthorizedAccessException)
        {
            return ImageImportResult.Failed(strings.Format(PickerFailedKey, exception.Message));
        }

        return await ImportAsync(file);
    }

    /// <summary>Imports a picked or dropped file; unreadable, unsupported or oversized files give a Failed result with a message for the user.</summary>
    public async Task<ImageImportResult> ImportAsync(IStorageFile file)
    {
        ArgumentNullException.ThrowIfNull(file);
        if (!IsSupportedFile(file.Name))
        {
            return ImageImportResult.Failed(strings.Format(UnsupportedKey, file.Name));
        }

        try
        {
            using var stream = await file.OpenReadAsync();
            var image = IsSvg(file.Name)
                ? await svgRasterizer.ImportAsync(stream, file.Name)
                : await ImageImportRasterCodec.ImportAsync(stream, file.Name);
            return ImageImportResult.Imported(image);
        }
        catch (COMException)
        {
            // Windows imaging reports missing codecs and damaged data as COM errors.
            return ImageImportResult.Failed(strings.Format(UndecodableKey, file.Name));
        }
        catch (Exception exception) when (exception is OutOfMemoryException or ArgumentException)
        {
            // Frames too large to allocate fail as out of memory, or as invalid arguments inside the codecs.
            return ImageImportResult.Failed(strings.Format(TooLargeKey, file.Name));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidDataException or NotSupportedException)
        {
            return ImageImportResult.Failed(strings.Format(FailedWithReasonKey, file.Name, exception.Message));
        }
    }

    private static bool IsSvg(string fileName) => string.Equals(Path.GetExtension(fileName), SvgExtension, StringComparison.OrdinalIgnoreCase);

    private static WindowId WindowIdOf(XamlRoot xamlRoot)
    {
        ArgumentNullException.ThrowIfNull(xamlRoot);
        var environment = xamlRoot.ContentIslandEnvironment
            ?? throw new InvalidOperationException("The element is not hosted in a window, so no file picker can be shown.");
        return environment.AppWindowId;
    }

    private string? PickPath(WindowId owner)
    {
        ShellFileDialogFilter[] filters = [new(strings.Get(PickerFileTypeKey), supportedExtensions)];
        return fileDialogs.PickOpenPath(owner, ShellFileDialogPurpose.Image, filters)?.Path;
    }
}
