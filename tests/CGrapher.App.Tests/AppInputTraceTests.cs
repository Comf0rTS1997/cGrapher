using CGrapher.App.Common;

namespace CGrapher.App.Tests;

public sealed class AppInputTraceTests : IDisposable
{
    private const long SmallFileBytes = 256;
    private const string Area = "pointer";
    private static readonly DateTimeOffset startTime = new(2026, 12, 4, 10, 0, 0, TimeSpan.Zero);

    // Under the test output folder rather than %TEMP%, so every run cleans up after itself.
    private readonly string folder = Path.Combine(AppContext.BaseDirectory, "input-trace-tests", Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(folder))
        {
            Directory.Delete(folder, true);
        }
    }

    [Theory]
    [InlineData("1", true)]
    [InlineData(" 1 ", true)]
    [InlineData("0", false)]
    [InlineData("true", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void OnlyTheValueOneTurnsTheTraceOn(string? value, bool requested)
    {
        Assert.Equal(requested, AppInputTrace.IsRequested(value));
    }

    [Fact]
    public void WriteAppendsTheUtcTimeTheElapsedTimeTheAreaAndTheMessage()
    {
        var clock = new SteppedTimeProvider(startTime);
        var file = new AppInputTraceFile(folder, SmallFileBytes);
        var trace = new AppInputTrace(file, clock);

        clock.Advance(TimeSpan.FromMilliseconds(12.5));
        trace.Write(Area, "press id=1");

        Assert.True(trace.IsEnabled);
        Assert.Equal($"2026-12-04T10:00:00.0000000+00:00 +12.5ms {Area}: press id=1{Environment.NewLine}", File.ReadAllText(file.CurrentPath));
    }

    [Fact]
    public void ATraceWithoutAFileWritesNothing()
    {
        var trace = new AppInputTrace(null, new SteppedTimeProvider(startTime));

        trace.Write(Area, "press id=1");

        Assert.False(trace.IsEnabled);
        Assert.False(Directory.Exists(folder));
    }

    [Fact]
    public void TheFileStartsOverAndKeepsOneOlderFileWithinTheLimit()
    {
        var file = new AppInputTraceFile(folder, SmallFileBytes);

        for (var index = 0; index < 50; index++)
        {
            file.Append($"{index:D2} press id=1 x=100.0 y=200.0");
        }

        var names = Directory.GetFiles(folder).Select(path => Path.GetFileName(path)).Order(StringComparer.Ordinal).ToArray();
        Assert.Equal([AppInputTraceFile.ArchiveFileName, AppInputTraceFile.FileName], names);
        Assert.All(Directory.GetFiles(folder), path => Assert.InRange(new FileInfo(path).Length, 1, SmallFileBytes));
        Assert.Contains("49 press", File.ReadAllText(file.CurrentPath));
    }

    [Fact]
    public void AFileTheDiskRefusesStopsTheTraceInsteadOfThrowing()
    {
        Directory.CreateDirectory(folder);
        var blocker = Path.Combine(folder, "blocker");
        File.WriteAllText(blocker, string.Empty);
        var trace = new AppInputTrace(new AppInputTraceFile(blocker, SmallFileBytes), new SteppedTimeProvider(startTime));

        trace.Write(Area, "press id=1");

        Assert.False(trace.IsEnabled);
    }

    [Fact]
    public void HeadlessRunsNeverTraceEvenWhenAsked()
    {
        var previous = Environment.GetEnvironmentVariable(AppInputTrace.EnvironmentVariable);
        try
        {
            Environment.SetEnvironmentVariable(AppInputTrace.EnvironmentVariable, "1");

            var trace = AppInputTrace.ForCurrentUser(new AppInputMode(false), new SteppedTimeProvider(startTime));

            Assert.False(trace.IsEnabled);
        }
        finally
        {
            Environment.SetEnvironmentVariable(AppInputTrace.EnvironmentVariable, previous);
        }
    }

    // A clock that stands still until the test moves it.
    private sealed class SteppedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        private long timestamp;

        public override long TimestampFrequency => TimeSpan.TicksPerSecond;

        public override DateTimeOffset GetUtcNow() => utcNow;

        public override long GetTimestamp() => timestamp;

        public void Advance(TimeSpan elapsed)
        {
            timestamp += elapsed.Ticks;
        }
    }
}
