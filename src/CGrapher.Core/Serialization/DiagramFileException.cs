namespace CGrapher.Core.Serialization;

/// <summary>Thrown when a .cgraph file cannot be read; the message says what is wrong and where.</summary>
public sealed class DiagramFileException : Exception
{
    public DiagramFileException(string message)
        : base(message)
    {
    }

    public DiagramFileException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
