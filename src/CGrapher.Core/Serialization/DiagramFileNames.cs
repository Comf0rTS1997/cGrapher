using System.Text.Json;

namespace CGrapher.Core.Serialization;

/// <summary>camelCase enum names used in the file format, e.g. "roundedRectangle".</summary>
internal static class DiagramFileNames
{
    public static string Of<T>(T value)
        where T : struct, Enum => Names<T>.ByValue[value];

    public static bool TryParse<T>(string? text, out T value)
        where T : struct, Enum
    {
        value = default;
        return text is not null && Names<T>.ByName.TryGetValue(text, out value);
    }

    /// <summary>Allowed names for error messages, e.g. "elbow, curved, straight".</summary>
    public static string Allowed<T>()
        where T : struct, Enum => string.Join(", ", Names<T>.ByName.Keys);

    private static class Names<T>
        where T : struct, Enum
    {
        public static readonly Dictionary<T, string> ByValue =
            Enum.GetValues<T>().ToDictionary(value => value, value => JsonNamingPolicy.CamelCase.ConvertName(value.ToString()));

        public static readonly Dictionary<string, T> ByName =
            ByValue.ToDictionary(entry => entry.Value, entry => entry.Key, StringComparer.Ordinal);
    }
}
