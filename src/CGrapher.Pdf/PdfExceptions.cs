namespace CGrapher.Pdf;

/// <summary>A font cannot be used: its data is malformed or unsupported, or its licence forbids embedding.</summary>
public class PdfFontException : Exception
{
    public PdfFontException(string message)
        : base(message)
    {
    }

    public PdfFontException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}

/// <summary>Font data is malformed or in a format this writer does not read.</summary>
public sealed class PdfFontFormatException : PdfFontException
{
    public PdfFontFormatException(string message)
        : base(message)
    {
    }

    public PdfFontFormatException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}

/// <summary>The font's embedding permissions (OpenType OS/2 fsType) forbid embedding its outlines in a document.</summary>
public sealed class PdfFontEmbeddingException : PdfFontException
{
    public PdfFontEmbeddingException(string message)
        : base(message)
    {
    }
}

/// <summary>Image data is malformed or in a form this writer cannot pass through.</summary>
public sealed class PdfImageFormatException : Exception
{
    public PdfImageFormatException(string message)
        : base(message)
    {
    }
}
