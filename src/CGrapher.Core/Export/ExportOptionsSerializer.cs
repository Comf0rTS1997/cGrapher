using System.Text.Json;

namespace CGrapher.Core.Export;

/// <summary>Saves and restores export settings as JSON; missing members keep their defaults and invalid values are rejected.</summary>
public sealed class ExportOptionsSerializer
{
    public string Serialize(ExportOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        return JsonSerializer.Serialize(options, ExportOptionsJsonContext.Default.ExportOptions);
    }

    /// <summary>Reads and validates saved settings; throws <see cref="ExportException"/> when they cannot be used.</summary>
    public ExportOptions Deserialize(string json)
    {
        ArgumentNullException.ThrowIfNull(json);
        ExportOptions? options;
        try
        {
            options = JsonSerializer.Deserialize(json, ExportOptionsJsonContext.Default.ExportOptions);
        }
        catch (JsonException exception)
        {
            throw new ExportException($"The saved export settings are not valid JSON: {exception.Message}", exception);
        }

        if (options is null)
        {
            throw new ExportException("The saved export settings are empty.");
        }

        options.EnsureValid();
        return options;
    }
}
