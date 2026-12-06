using System.Text.Json;
using CGrapher.Core.Model;

namespace CGrapher.Core.Serialization;

/// <summary>Reads and writes versioned .cgraph JSON; reading throws <see cref="DiagramFileException"/> on bad input.</summary>
public sealed class DiagramFileSerializer
{
    public const int CurrentVersion = 1;

    public const string FileExtension = ".cgraph";

    public string Serialize(DiagramDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        return JsonSerializer.Serialize(DiagramFileWriter.Write(document, CurrentVersion), DiagramFileJsonContext.Default.DiagramFileDocumentDto);
    }

    /// <summary>Reads the whole document before the first await, so edits made while the stream is written never reach it.</summary>
    public async Task SerializeAsync(Stream stream, DiagramDocument document, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(stream);
        ArgumentNullException.ThrowIfNull(document);
        var file = DiagramFileWriter.Write(document, CurrentVersion);
        await JsonSerializer.SerializeAsync(stream, file, DiagramFileJsonContext.Default.DiagramFileDocumentDto, cancellationToken).ConfigureAwait(false);
    }

    public DiagramDocument Deserialize(string json)
    {
        ArgumentNullException.ThrowIfNull(json);
        DiagramFileDocumentDto? file;
        try
        {
            file = JsonSerializer.Deserialize(json, DiagramFileJsonContext.Default.DiagramFileDocumentDto);
        }
        catch (JsonException exception)
        {
            throw NotJson(exception);
        }

        return DiagramFileReader.Read(file, CurrentVersion);
    }

    public async Task<DiagramDocument> DeserializeAsync(Stream stream, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(stream);
        DiagramFileDocumentDto? file;
        try
        {
            file = await JsonSerializer.DeserializeAsync(stream, DiagramFileJsonContext.Default.DiagramFileDocumentDto, cancellationToken).ConfigureAwait(false);
        }
        catch (JsonException exception)
        {
            throw NotJson(exception);
        }

        return DiagramFileReader.Read(file, CurrentVersion);
    }

    private static DiagramFileException NotJson(JsonException exception) =>
        new($"The file is not a valid cGrapher diagram: {exception.Message}", exception);
}
