namespace CGrapher.Pdf;

/// <summary>Content of a page or form: graphics state, paths, images, forms and text, in a space whose y axis points down.</summary>
/// <remarks>A page canvas starts with its origin at the page's top-left corner, in points; text and images are drawn upright in that space.</remarks>
public sealed partial class PdfCanvas
{
    internal const int CoordinateDecimals = 3;
    internal const int MatrixDecimals = 6;
    internal const int ColorDecimals = 4;

    private readonly PdfDocument document;
    private readonly PdfByteWriter content = new();
    private readonly Stack<PdfGraphicsState> saved = new();
    private PdfGraphicsState state;
    private bool pathOpen;

    internal PdfCanvas(PdfDocument document, PdfGraphicsState initial)
    {
        this.document = document;
        state = initial;
    }

    /// <summary>Gets how many <see cref="SaveState"/> calls are still waiting for their <see cref="RestoreState"/>.</summary>
    public int SaveDepth => saved.Count;

    internal PdfResources Resources { get; } = new();

    internal ReadOnlySpan<byte> Content => content.WrittenSpan;

    public void SaveState()
    {
        EnsureNoPath(nameof(SaveState));
        saved.Push(state);
        Operator(PdfOperators.SaveState);
    }

    public void RestoreState()
    {
        EnsureNoPath(nameof(RestoreState));
        if (saved.Count == 0)
        {
            throw new InvalidOperationException("RestoreState was called without a matching SaveState.");
        }

        state = saved.Pop();
        Operator(PdfOperators.RestoreState);
    }

    /// <summary>Applies the matrix to everything drawn after it, until the state is restored.</summary>
    public void Transform(PdfMatrix matrix)
    {
        EnsureNoPath(nameof(Transform));
        Matrix(matrix);
        Operator(PdfOperators.ConcatMatrix);
    }

    public void SetLineWidth(double width)
    {
        EnsureNoPath(nameof(SetLineWidth));
        RequireNonNegative(width, nameof(width));
        if (state.LineWidth == width)
        {
            return;
        }

        state = state with { LineWidth = width };
        Operand(width, CoordinateDecimals);
        Operator(PdfOperators.LineWidth);
    }

    public void SetLineCap(PdfLineCap cap)
    {
        EnsureNoPath(nameof(SetLineCap));
        RequireDefined(cap, nameof(cap));
        if (state.LineCap == cap)
        {
            return;
        }

        state = state with { LineCap = cap };
        content.Integer((int)cap).Space();
        Operator(PdfOperators.LineCap);
    }

    public void SetLineJoin(PdfLineJoin join)
    {
        EnsureNoPath(nameof(SetLineJoin));
        RequireDefined(join, nameof(join));
        if (state.LineJoin == join)
        {
            return;
        }

        state = state with { LineJoin = join };
        content.Integer((int)join).Space();
        Operator(PdfOperators.LineJoin);
    }

    public void SetMiterLimit(double limit)
    {
        EnsureNoPath(nameof(SetMiterLimit));
        if (!double.IsFinite(limit) || limit < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(limit), limit, "The miter limit must be at least 1.");
        }

        if (state.MiterLimit == limit)
        {
            return;
        }

        state = state with { MiterLimit = limit };
        Operand(limit, CoordinateDecimals);
        Operator(PdfOperators.MiterLimit);
    }

    /// <summary>Dashes strokes with alternating dash and gap lengths in user space units; an empty list draws solid lines.</summary>
    public void SetDash(IReadOnlyList<double> lengths, double phase)
    {
        EnsureNoPath(nameof(SetDash));
        ArgumentNullException.ThrowIfNull(lengths);
        RequireNonNegative(phase, nameof(phase));
        foreach (var length in lengths)
        {
            RequireNonNegative(length, nameof(lengths));
        }

        if (lengths.Count > 0 && lengths.All(length => length == 0))
        {
            throw new ArgumentException("Dash lengths must not all be zero.", nameof(lengths));
        }

        var dash = new PdfDash(lengths.ToArray(), phase);
        if (dash.Equals(state.Dash))
        {
            return;
        }

        state = state with { Dash = dash };
        var array = new PdfArray();
        foreach (var length in dash.Lengths)
        {
            array.AddReal(length, CoordinateDecimals);
        }

        array.WriteTo(content);
        content.Space();
        Operand(phase, CoordinateDecimals);
        Operator(PdfOperators.Dash);
    }

    public void SetFillColor(PdfColor color)
    {
        EnsureNoPath(nameof(SetFillColor));
        if (state.FillColor == color)
        {
            return;
        }

        state = state with { FillColor = color };
        Color(color);
        Operator(PdfOperators.FillRgb);
    }

    public void SetStrokeColor(PdfColor color)
    {
        EnsureNoPath(nameof(SetStrokeColor));
        if (state.StrokeColor == color)
        {
            return;
        }

        state = state with { StrokeColor = color };
        Color(color);
        Operator(PdfOperators.StrokeRgb);
    }

    /// <summary>Sets the constant alpha of fills, text and images through a shared graphics state dictionary.</summary>
    public void SetFillAlpha(double alpha)
    {
        EnsureNoPath(nameof(SetFillAlpha));
        var value = PdfExtGStates.Normalize(alpha);
        if (state.FillAlpha == value)
        {
            return;
        }

        state = state with { FillAlpha = value };
        UseState(document.ExtGStates.Alpha(false, value));
    }

    /// <summary>Sets the constant alpha of strokes through a shared graphics state dictionary.</summary>
    public void SetStrokeAlpha(double alpha)
    {
        EnsureNoPath(nameof(SetStrokeAlpha));
        var value = PdfExtGStates.Normalize(alpha);
        if (state.StrokeAlpha == value)
        {
            return;
        }

        state = state with { StrokeAlpha = value };
        UseState(document.ExtGStates.Alpha(true, value));
    }

    /// <summary>Throws unless every saved state was restored and no path is left open, as a finished content stream must be.</summary>
    internal void EnsureFinished(string owner)
    {
        if (pathOpen)
        {
            throw new InvalidOperationException($"{owner} ends with a path that was never painted or ended.");
        }

        if (saved.Count > 0)
        {
            throw new InvalidOperationException($"{owner} has {saved.Count} SaveState call(s) without a matching RestoreState.");
        }
    }

    private static void RequireNonNegative(double value, string name)
    {
        if (!double.IsFinite(value) || value < 0)
        {
            throw new ArgumentOutOfRangeException(name, value, "The value must be a finite number of at least 0.");
        }
    }

    private static void RequireDefined<T>(T value, string name)
        where T : struct, Enum
    {
        if (!Enum.IsDefined(value))
        {
            throw new ArgumentOutOfRangeException(name, value, $"Unknown {typeof(T).Name} value.");
        }
    }

    private void UseState(PdfReference reference)
    {
        content.Name(Resources.State(reference)).Space();
        Operator(PdfOperators.GraphicsState);
    }

    private void EnsureNoPath(string operation)
    {
        if (pathOpen)
        {
            throw new InvalidOperationException($"{operation} cannot be used while a path is being built; paint or end the path first.");
        }
    }

    private void Operand(double value, int decimals) => content.Real(value, decimals).Space();

    private void Operator(string name) => content.Ascii(name).NewLine();

    private void Color(PdfColor color)
    {
        Operand(color.R / (double)byte.MaxValue, ColorDecimals);
        Operand(color.G / (double)byte.MaxValue, ColorDecimals);
        Operand(color.B / (double)byte.MaxValue, ColorDecimals);
    }

    private void Matrix(PdfMatrix matrix)
    {
        Operand(matrix.A, MatrixDecimals);
        Operand(matrix.B, MatrixDecimals);
        Operand(matrix.C, MatrixDecimals);
        Operand(matrix.D, MatrixDecimals);
        Operand(matrix.E, MatrixDecimals);
        Operand(matrix.F, MatrixDecimals);
    }
}
