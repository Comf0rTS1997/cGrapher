using System.Text;

namespace CGrapher.App.Common;

/// <summary>The input trace log: input-trace.log, moved over input-trace.1.log once it reaches its size limit, so the pair stays bounded.</summary>
public sealed class AppInputTraceFile
{
    public const string FileName = "input-trace.log";
    public const string ArchiveFileName = "input-trace.1.log";

    private const long MinFileBytes = 64;

    private static readonly Encoding encoding = new UTF8Encoding(false);

    private readonly long maxFileBytes;
    private readonly Lock gate = new();

    public AppInputTraceFile(string folder, long maxFileBytes)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(folder);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxFileBytes, MinFileBytes);
        Folder = folder;
        this.maxFileBytes = maxFileBytes;
    }

    public string Folder { get; }

    public string CurrentPath => Path.Combine(Folder, FileName);

    public string ArchivePath => Path.Combine(Folder, ArchiveFileName);

    /// <summary>Appends one line, first starting the file over when the line would overflow it; throws IOException when the disk refuses.</summary>
    public void Append(string line)
    {
        ArgumentNullException.ThrowIfNull(line);
        var bytes = encoding.GetBytes(line + Environment.NewLine);
        lock (gate)
        {
            Directory.CreateDirectory(Folder);
            RotateIfFull(bytes.Length);

            // Others may read along while the app writes, for example with Get-Content -Wait.
            using var stream = new FileStream(CurrentPath, FileMode.Append, FileAccess.Write, FileShare.ReadWrite);
            stream.Write(bytes);
        }
    }

    private void RotateIfFull(int incomingBytes)
    {
        var current = new FileInfo(CurrentPath);
        if (!current.Exists || current.Length + incomingBytes <= maxFileBytes)
        {
            return;
        }

        current.MoveTo(ArchivePath, true);
    }
}
