using System.Text;
using CGrapher.App.Export;

namespace CGrapher.App.Tests;

public sealed class ExportTempFileTests : IDisposable
{
    private const string NewContent = "new export";
    private const string OldContent = "previous export";

    // Under the test output folder rather than %TEMP%, so every run cleans up after itself.
    private readonly string folder = Path.Combine(AppContext.BaseDirectory, "export-temp-file-tests", Guid.NewGuid().ToString("N"));

    public ExportTempFileTests()
    {
        Directory.CreateDirectory(folder);
    }

    private string TargetPath => Path.Combine(folder, "diagram.png");

    private string TempPath => TargetPath + ExportTempFile.Suffix;

    public void Dispose()
    {
        if (Directory.Exists(folder))
        {
            Directory.Delete(folder, true);
        }
    }

    [Fact]
    public async Task WriteAsyncReplacesTheTargetAndRemovesTheTemporaryFile()
    {
        await File.WriteAllTextAsync(TargetPath, OldContent);

        await ExportTempFile.WriteAsync(TargetPath, WriteTextAsync, CancellationToken.None);

        Assert.Equal(NewContent, await File.ReadAllTextAsync(TargetPath));
        Assert.False(File.Exists(TempPath));
    }

    [Fact]
    public async Task WriteAsyncThatFailsLeavesTheTargetAndNoTemporaryFile()
    {
        await File.WriteAllTextAsync(TargetPath, OldContent);

        await Assert.ThrowsAsync<IOException>(() => ExportTempFile.WriteAsync(TargetPath, FailAfterWritingAsync, CancellationToken.None));

        Assert.Equal(OldContent, await File.ReadAllTextAsync(TargetPath));
        Assert.False(File.Exists(TempPath));
    }

    [Fact]
    public async Task WriteAsyncCancelledMidwayCreatesNoTargetAndNoTemporaryFile()
    {
        using var cancellation = new CancellationTokenSource();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => ExportTempFile.WriteAsync(
            TargetPath,
            async (stream, token) =>
            {
                await WriteTextAsync(stream, token);
                await cancellation.CancelAsync();
            },
            cancellation.Token));

        Assert.False(File.Exists(TargetPath));
        Assert.False(File.Exists(TempPath));
    }

    [Fact]
    public async Task WriteAsyncCancelledBeforeItStartsTouchesNothing()
    {
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => ExportTempFile.WriteAsync(TargetPath, WriteTextAsync, cancellation.Token));

        Assert.Empty(Directory.GetFiles(folder));
    }

    private static async Task WriteTextAsync(Stream stream, CancellationToken cancellationToken)
    {
        await stream.WriteAsync(Encoding.UTF8.GetBytes(NewContent), cancellationToken);
    }

    private static async Task FailAfterWritingAsync(Stream stream, CancellationToken cancellationToken)
    {
        await WriteTextAsync(stream, cancellationToken);
        throw new IOException("The disk is full.");
    }
}
