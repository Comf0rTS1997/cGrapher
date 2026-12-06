using System.Text.Json;
using System.Text.Json.Serialization;

namespace CGrapher.Core.Export;

/// <summary>Source-generated, trim-safe JSON metadata for saved export settings; public so the app can embed them in its settings.</summary>
[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    WriteIndented = true,
    UseStringEnumConverter = true,
    ReadCommentHandling = JsonCommentHandling.Skip,
    AllowTrailingCommas = true)]
[JsonSerializable(typeof(ExportOptions))]
public sealed partial class ExportOptionsJsonContext : JsonSerializerContext;
