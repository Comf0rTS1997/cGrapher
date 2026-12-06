namespace CGrapher.Pdf;

/// <summary>The document's indirect objects by number; a number can be reserved first and filled in later.</summary>
internal sealed class PdfObjectTable
{
    private readonly List<PdfObject?> objects = [];

    public int Count => objects.Count;

    public PdfReference Reserve()
    {
        objects.Add(null);
        return new PdfReference(objects.Count);
    }

    public PdfReference Add(PdfObject value)
    {
        ArgumentNullException.ThrowIfNull(value);
        objects.Add(value);
        return new PdfReference(objects.Count);
    }

    public void Set(PdfReference reference, PdfObject value)
    {
        ArgumentNullException.ThrowIfNull(reference);
        ArgumentNullException.ThrowIfNull(value);
        var index = reference.Number - 1;
        if (objects[index] is not null)
        {
            throw new InvalidOperationException($"Object {reference.Number} has already been written.");
        }

        objects[index] = value;
    }

    /// <summary>Object of a number; every reserved number must have been filled in by now.</summary>
    public PdfObject Get(int number)
    {
        return objects[number - 1] ?? throw new InvalidOperationException($"Object {number} was reserved but never written.");
    }
}
