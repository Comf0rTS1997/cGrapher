namespace CGrapher.App.Export;

/// <summary>Writes a file through a temporary file beside it, so a failed or cancelled export never leaves a torn or partial file.</summary>
public static class ExportTempFile
{
    /// <summary>Suffix of the temporary file, which sits next to the target while it is written.</summary>
    public const string Suffix = ".tmp";

    private const int BufferSize = 81920;

    /// <summary>Writes to the path plus <see cref="Suffix"/> and then replaces the path with it; the temporary file is removed whenever the write does not finish.</summary>
    public static async Task WriteAsync(string path, Func<Stream, CancellationToken, Task> write, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        ArgumentNullException.ThrowIfNull(write);
        cancellationToken.ThrowIfCancellationRequested();
        var tempPath = path + Suffix;
        try
        {
            await using (var stream = new FileStream(tempPath, FileMode.Create, FileAccess.ReadWrite, FileShare.None, BufferSize, true))
            {
                await write(stream, cancellationToken);
                await stream.FlushAsync(cancellationToken);
            }

            cancellationToken.ThrowIfCancellationRequested();
            File.Move(tempPath, path, overwrite: true);
        }
        finally
        {
            if (File.Exists(tempPath))
            {
                File.Delete(tempPath);
            }
        }
    }
}
