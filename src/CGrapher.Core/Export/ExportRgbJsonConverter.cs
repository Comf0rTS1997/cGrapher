using System.Text.Json;
using System.Text.Json.Serialization;
using CGrapher.Core.Palette;

namespace CGrapher.Core.Export;

/// <summary>Writes palette colours as "#rrggbb", so saved export settings stay readable.</summary>
public sealed class ExportRgbJsonConverter : JsonConverter<PaletteRgb>
{
    public override PaletteRgb Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var text = reader.TokenType == JsonTokenType.String ? reader.GetString() : null;
        if (PaletteRgb.TryParse(text, out var color))
        {
            return color;
        }

        throw new JsonException($"'{text}' is not a #rrggbb colour.");
    }

    public override void Write(Utf8JsonWriter writer, PaletteRgb value, JsonSerializerOptions options)
    {
        ArgumentNullException.ThrowIfNull(writer);
        writer.WriteStringValue(value.ToHex());
    }
}
