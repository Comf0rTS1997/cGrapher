using CGrapher.App.Common;

namespace CGrapher.App.Tests;

public sealed class CrashLogFileTests : IDisposable
{
    private const long SmallFileBytes = 64;
    private const int TwoArchives = 2;
    private const string ShortEntry = "0123456789";

    // Under the test output folder rather than %TEMP%, so every run cleans up after itself.
    private readonly string folder = Path.Combine(AppContext.BaseDirectory, "crash-log-tests", Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(folder))
        {
            Directory.Delete(folder, true);
        }
    }

    [Fact]
    public void AppendCreatesTheFolderAndWritesTheEntryAsOneLine()
    {
        var log = new CrashLogFile(folder, SmallFileBytes, TwoArchives);

        log.Append(ShortEntry);

        Assert.Equal(ShortEntry + Environment.NewLine, File.ReadAllText(log.CurrentPath));
    }

    [Fact]
    public void AppendRotatesFullFilesAndDropsTheOldestBeyondTheArchiveLimit()
    {
        var log = new CrashLogFile(folder, SmallFileBytes, TwoArchives);

        for (var index = 0; index < 20; index++)
        {
            log.Append($"{index:D2}-{ShortEntry}");
        }

        var files = Directory.GetFiles(folder).Select(path => Path.GetFileName(path)).Order(StringComparer.Ordinal).ToArray();
        Assert.Equal(["crash.1.log", "crash.2.log", CrashLogFile.FileName], files);
        Assert.All(Directory.GetFiles(folder), path => Assert.InRange(new FileInfo(path).Length, 1, SmallFileBytes));
        Assert.Contains("19-", File.ReadAllText(log.CurrentPath));
        Assert.DoesNotContain("00-", string.Concat(Directory.GetFiles(folder).Select(File.ReadAllText)));
    }

    [Fact]
    public void AppendKeepsNewerEntriesInLowerNumberedArchives()
    {
        var log = new CrashLogFile(folder, SmallFileBytes, TwoArchives);

        for (var index = 0; index < 6; index++)
        {
            log.Append($"{index:D2}-{ShortEntry}");
        }

        var newest = File.ReadAllText(log.CurrentPath);
        var older = File.ReadAllText(Path.Combine(folder, "crash.1.log"));
        Assert.Contains("05-", newest);
        Assert.DoesNotContain("05-", older);
    }

    [Fact]
    public void AppendCutsAnEntryTooLargeForOneFile()
    {
        var log = new CrashLogFile(folder, SmallFileBytes, TwoArchives);

        log.Append(new string('x', 1000));

        Assert.InRange(new FileInfo(log.CurrentPath).Length, 1, SmallFileBytes);
    }

    [Fact]
    public void AppendWithoutArchivesStartsTheFileOver()
    {
        var log = new CrashLogFile(folder, SmallFileBytes, 0);

        for (var index = 0; index < 10; index++)
        {
            log.Append($"{index:D2}-{ShortEntry}");
        }

        Assert.Equal([log.CurrentPath], Directory.GetFiles(folder));
        Assert.Contains("09-", File.ReadAllText(log.CurrentPath));
    }

    [Fact]
    public void ForCurrentUserPointsAtTheLocalAppDataLogsFolder()
    {
        var log = CrashLogFile.ForCurrentUser();

        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        Assert.Equal(Path.Combine(localAppData, "cGrapher", "logs", CrashLogFile.FileName), log.CurrentPath);
    }

    [Fact]
    public void ConstructorRejectsSizesTooSmallForAnEntry()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new CrashLogFile(folder, 8, TwoArchives));
        Assert.Throws<ArgumentOutOfRangeException>(() => new CrashLogFile(folder, SmallFileBytes, -1));
    }
}
