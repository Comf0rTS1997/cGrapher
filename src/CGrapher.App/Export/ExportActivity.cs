namespace CGrapher.App.Export;

/// <summary>The export file being written, if any, so closing the app can cancel it and wait until its temporary file is gone.</summary>
public sealed class ExportActivity
{
    private CancellationTokenSource? cancellation;
    private Task running = Task.CompletedTask;

    /// <summary>Gets whether an export file is being written.</summary>
    public bool IsRunning => !running.IsCompleted;

    /// <summary>Runs the write with a token that <see cref="StopAsync"/> cancels; exports never overlap, so a second one throws.</summary>
    public async Task RunAsync(Func<CancellationToken, Task> write)
    {
        ArgumentNullException.ThrowIfNull(write);
        if (IsRunning)
        {
            throw new InvalidOperationException("Another export is still being written.");
        }

        // A source without a timeout holds nothing to free, and leaving it undisposed lets StopAsync cancel it from any thread.
        var source = new CancellationTokenSource();
        cancellation = source;
        try
        {
            running = write(source.Token);
            await running;
        }
        finally
        {
            cancellation = null;
        }
    }

    /// <summary>Cancels the export being written and completes once it has stopped; how it ended is for its own caller to handle.</summary>
    public async Task StopAsync()
    {
        var task = running;
        cancellation?.Cancel();
        await Task.WhenAny(task);
    }
}
