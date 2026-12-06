using CGrapher.App.Export;

namespace CGrapher.App.Tests;

public sealed class ExportActivityTests
{
    [Fact]
    public async Task StopAsyncCancelsTheRunningExportAndWaitsUntilItHasStopped()
    {
        var activity = new ExportActivity();
        var started = new TaskCompletionSource();
        var cleanedUp = false;
        var export = activity.RunAsync(async token =>
        {
            try
            {
                started.SetResult();
                await Task.Delay(Timeout.Infinite, token);
            }
            finally
            {
                await Task.Yield();
                cleanedUp = true;
            }
        });
        await started.Task;

        await activity.StopAsync();

        Assert.True(cleanedUp);
        Assert.False(activity.IsRunning);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => export);
    }

    [Fact]
    public async Task StopAsyncWithoutARunningExportCompletesAtOnce()
    {
        var activity = new ExportActivity();

        await activity.StopAsync();

        Assert.False(activity.IsRunning);
    }

    [Fact]
    public async Task StopAsyncLeavesAFailureToTheExportsOwnCaller()
    {
        var activity = new ExportActivity();
        var release = new TaskCompletionSource();
        var export = activity.RunAsync(async _ =>
        {
            await release.Task;
            throw new IOException("The disk is full.");
        });

        var stopping = activity.StopAsync();
        release.SetResult();
        await stopping;

        await Assert.ThrowsAsync<IOException>(() => export);
    }

    [Fact]
    public async Task RunAsyncRefusesASecondExportWhileOneIsRunning()
    {
        var activity = new ExportActivity();
        var release = new TaskCompletionSource();
        var first = activity.RunAsync(_ => release.Task);

        await Assert.ThrowsAsync<InvalidOperationException>(() => activity.RunAsync(_ => Task.CompletedTask));

        release.SetResult();
        await first;
        Assert.False(activity.IsRunning);
    }
}
