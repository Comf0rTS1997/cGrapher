namespace CGrapher.Core.Model;

/// <summary>Immutable encoded image (PNG or JPEG bytes) stored once per document.</summary>
public sealed class DiagramImage
{
    public DiagramImage(string id, string mimeType, ReadOnlySpan<byte> data)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentException.ThrowIfNullOrWhiteSpace(mimeType);
        if (data.IsEmpty)
        {
            throw new ArgumentException("Image data must not be empty.", nameof(data));
        }

        Id = id;
        MimeType = mimeType;
        Data = data.ToArray();
    }

    public string Id { get; }

    public string MimeType { get; }

    /// <summary>Encoded bytes; a private copy so callers cannot mutate the store.</summary>
    public ReadOnlyMemory<byte> Data { get; }
}
