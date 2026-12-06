using System.Globalization;
using System.Text;

namespace CGrapher.App.Common;

/// <summary>A size-bounded log in one folder: crash.log plus a few numbered older files, the oldest dropped first.</summary>
public sealed class CrashLogFile
{
    public const string FileName = "crash.log";

    private const string ArchiveNameFormat = "crash.{0}.log";
    private const string AppFolderName = "cGrapher";
    private const string LogFolderName = "logs";
    private const long DefaultMaxFileBytes = 256 * 1024;
    private const long MinFileBytes = 64;
    private const int DefaultMaxArchives = 4;
    private const int FirstArchive = 1;

    // UTF-8 needs at most three bytes per UTF-16 char, so an entry cut to this many chars per byte always fits one file.
    private const int MaxBytesPerChar = 3;

    private static readonly Encoding encoding = new UTF8Encoding(false);

    private readonly long maxFileBytes;
    private readonly int maxArchives;
    private readonly Lock gate = new();

    /// <summary>Creates a log that keeps at most maxArchives older files of at most maxFileBytes each beside the current one.</summary>
    public CrashLogFile(string folder, long maxFileBytes, int maxArchives)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(folder);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxFileBytes, MinFileBytes);
        ArgumentOutOfRangeException.ThrowIfNegative(maxArchives);
        Folder = folder;
        this.maxFileBytes = maxFileBytes;
        this.maxArchives = maxArchives;
    }

    public string Folder { get; }

    public string CurrentPath => Path.Combine(Folder, FileName);

    /// <summary>The per-user log, %LocalAppData%\cGrapher\logs\crash.log.</summary>
    public static CrashLogFile ForCurrentUser()
    {
        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        return ForFolder(Path.Combine(localAppData, AppFolderName, LogFolderName));
    }

    /// <summary>A log with the default size limits in the given folder, such as the one a headless run is pointed at.</summary>
    public static CrashLogFile ForFolder(string folder)
    {
        return new CrashLogFile(folder, DefaultMaxFileBytes, DefaultMaxArchives);
    }

    /// <summary>Appends the entry as one line block, rotating first when it would overflow; throws IOException when the disk refuses.</summary>
    public void Append(string entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        var bytes = encoding.GetBytes(Truncate(entry) + Environment.NewLine);
        lock (gate)
        {
            Directory.CreateDirectory(Folder);
            RotateIfFull(bytes.Length);
            using var stream = new FileStream(CurrentPath, FileMode.Append, FileAccess.Write, FileShare.Read);
            stream.Write(bytes);
        }
    }

    private string Truncate(string entry)
    {
        var maxChars = (int)Math.Min(int.MaxValue, maxFileBytes / MaxBytesPerChar) - Environment.NewLine.Length;
        return entry.Length <= maxChars ? entry : entry[..maxChars];
    }

    private void RotateIfFull(int incomingBytes)
    {
        var current = new FileInfo(CurrentPath);
        if (!current.Exists || current.Length + incomingBytes <= maxFileBytes)
        {
            return;
        }

        if (maxArchives == 0)
        {
            current.Delete();
            return;
        }

        File.Delete(ArchivePath(maxArchives));
        for (var index = maxArchives - 1; index >= FirstArchive; index--)
        {
            var source = ArchivePath(index);
            if (File.Exists(source))
            {
                File.Move(source, ArchivePath(index + 1));
            }
        }

        current.MoveTo(ArchivePath(FirstArchive));
    }

    private string ArchivePath(int index)
    {
        return Path.Combine(Folder, string.Format(CultureInfo.InvariantCulture, ArchiveNameFormat, index));
    }
}
