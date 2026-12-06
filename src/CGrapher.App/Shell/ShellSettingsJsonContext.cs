using System.Text.Json.Serialization;

namespace CGrapher.App.Shell;

/// <summary>Source-generated JSON metadata for settings.json.</summary>
[JsonSourceGenerationOptions(
    WriteIndented = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    UseStringEnumConverter = true)]
[JsonSerializable(typeof(ShellSettingsDto))]
internal sealed partial class ShellSettingsJsonContext : JsonSerializerContext;
