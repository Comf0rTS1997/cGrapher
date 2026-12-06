namespace CGrapher.App.Common;

/// <summary>Result of an image import: the image, a cancellation, or a user-facing error message.</summary>
public sealed class ImageImportResult
{
    private ImageImportResult(ImageImportStatus status, ImageImportData? image, string? error)
    {
        Status = status;
        Image = image;
        Error = error;
    }

    public static ImageImportResult Cancelled { get; } = new(ImageImportStatus.Cancelled, null, null);

    public ImageImportStatus Status { get; }

    /// <summary>Gets the imported image when <see cref="Status"/> is Imported.</summary>
    public ImageImportData? Image { get; }

    /// <summary>Gets the message to show the user when <see cref="Status"/> is Failed.</summary>
    public string? Error { get; }

    public static ImageImportResult Imported(ImageImportData image)
    {
        ArgumentNullException.ThrowIfNull(image);
        return new ImageImportResult(ImageImportStatus.Imported, image, null);
    }

    public static ImageImportResult Failed(string error)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(error);
        return new ImageImportResult(ImageImportStatus.Failed, null, error);
    }
}
