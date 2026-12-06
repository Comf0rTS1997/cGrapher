namespace CGrapher.App.Shell;

/// <summary>One entry of a file dialog's file type list, such as "cGrapher diagram" for ".cgraph".</summary>
public sealed class ShellFileDialogFilter
{
    private const char ExtensionDot = '.';
    private const string PatternPrefix = "*";
    private const char PatternSeparator = ';';

    private readonly string[] extensions;

    /// <summary>Creates a filter; every extension must start with a dot, like ".png".</summary>
    public ShellFileDialogFilter(string name, params ReadOnlySpan<string> extensions)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        this.extensions = extensions.ToArray();
        if (this.extensions.Length == 0)
        {
            throw new ArgumentException("A file dialog filter needs at least one extension.", nameof(extensions));
        }

        if (this.extensions.FirstOrDefault(IsInvalidExtension) is { } invalid)
        {
            throw new ArgumentException($"'{invalid}' is not a file extension like '.png'.", nameof(extensions));
        }

        Name = name;
    }

    public string Name { get; }

    public IReadOnlyList<string> Extensions => extensions;

    /// <summary>Gets the dialog's pattern for this filter, such as "*.png;*.jpg".</summary>
    public string Pattern => string.Join(PatternSeparator, extensions.Select(extension => PatternPrefix + extension));

    /// <summary>Gets the first extension without its dot, which the dialog appends when the user types none.</summary>
    public string DefaultExtension => extensions[0][1..];

    private static bool IsInvalidExtension(string extension)
    {
        return extension is null
            || extension.Length < 2
            || extension[0] != ExtensionDot
            || extension.AsSpan(1).ContainsAny(Path.GetInvalidFileNameChars())
            || extension.Contains(PatternSeparator);
    }
}
