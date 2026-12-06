using System.Text.Json;
using System.Text.Json.Serialization;

namespace CGrapher.Core.Serialization;

/// <summary>Source-generated, trim-safe JSON metadata for the .cgraph format.</summary>
[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    WriteIndented = true,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    ReadCommentHandling = JsonCommentHandling.Skip,
    AllowTrailingCommas = true)]
[JsonSerializable(typeof(DiagramFileDocumentDto))]
internal sealed partial class DiagramFileJsonContext : JsonSerializerContext
{
}
