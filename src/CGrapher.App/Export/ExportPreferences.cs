using CGrapher.Core.Export;

namespace CGrapher.App.Export;

/// <summary>The last export options used for each format and the format used last, which the settings file remembers.</summary>
public sealed class ExportPreferences
{
    private readonly Dictionary<ExportFormat, ExportOptions> remembered = [];

    /// <summary>Raised after an export remembered its options.</summary>
    public event EventHandler? Changed;

    public ExportFormat LastFormat { get; private set; } = ExportFormat.Png;

    /// <summary>Gets the remembered options, one per format at most.</summary>
    public IReadOnlyCollection<ExportOptions> Remembered => remembered.Values;

    /// <summary>The options last used for the format, or its defaults.</summary>
    public ExportOptions OptionsFor(ExportFormat format)
    {
        return remembered.TryGetValue(format, out var options) ? options : ExportOptions.DefaultFor(format);
    }

    /// <summary>Remembers valid options of a finished export and makes their format the last one.</summary>
    public void Remember(ExportOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        options.EnsureValid();
        remembered[options.Format] = options;
        LastFormat = options.Format;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Puts back options read from the settings file without announcing a change; later options of the same format win.</summary>
    public void Restore(ExportFormat? lastFormat, IEnumerable<ExportOptions> saved)
    {
        ArgumentNullException.ThrowIfNull(saved);
        foreach (var options in saved)
        {
            options.EnsureValid();
            remembered[options.Format] = options;
        }

        if (lastFormat is { } format && Enum.IsDefined(format))
        {
            LastFormat = format;
        }
    }
}
