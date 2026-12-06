using CGrapher.App.Common;

namespace CGrapher.App.Tests;

public sealed class CrashLogTests : IDisposable
{
    private const int OuterHResult = unchecked((int)0x80004005);
    private const int InnerHResult = unchecked((int)0x8000FFFF);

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
    public void ForFolderWritesTheLogIntoThatFolder()
    {
        var log = new CrashLog(CrashLogFile.ForFolder(folder));

        log.Write("Test", "entry");

        Assert.Contains("Test: entry", File.ReadAllText(Path.Combine(folder, CrashLogFile.FileName)));
    }

    [Fact]
    public void WithoutFileWritesNoFile()
    {
        var log = CrashLog.WithoutFile();

        log.Write("Test", "entry");

        Assert.False(Directory.Exists(folder));
    }

    [Fact]
    public void DescribeListsTheHResultOfEveryExceptionInTheChain()
    {
        var inner = new InvalidOperationException("inner failure") { HResult = InnerHResult };
        var outer = new InvalidOperationException("outer failure", inner) { HResult = OuterHResult };

        var text = CrashLog.Describe(outer);

        Assert.Contains("(HRESULT 0x80004005): outer failure", text);
        Assert.Contains("(HRESULT 0x8000FFFF): inner failure", text);
    }

    [Fact]
    public void DescribeIncludesEveryAggregatedExceptionAndItsErrorText()
    {
        var first = new IOException("first");
        var second = new TimeoutException("second");
        second.Data["RestrictedDescription"] = "The object has been closed.";

        var text = CrashLog.Describe(new AggregateException(first, second));

        Assert.Contains("System.IO.IOException", text);
        Assert.Contains("System.TimeoutException", text);
        Assert.Contains("RestrictedDescription: The object has been closed.", text);
    }
}
