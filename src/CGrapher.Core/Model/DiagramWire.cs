namespace CGrapher.Core.Model;

/// <summary>Immutable connection between two wire ends.</summary>
public sealed record DiagramWire
{
    public const double DefaultWidth = 2;
    public const double MinWidth = 1;
    public const double MaxWidth = 6;
    public const double WidthStep = .5;

    public required string Id { get; init; }

    public required DiagramWireEnd From { get; init; }

    public required DiagramWireEnd To { get; init; }

    public DiagramRouting Routing { get; init; }

    public DiagramColor Color { get; init; } = DiagramColor.Gray;

    /// <summary>Stroke width in world units.</summary>
    public double Width { get; init; } = DefaultWidth;

    public bool Dashed { get; init; }

    public bool ArrowStart { get; init; }

    public bool ArrowEnd { get; init; } = true;

    public string Label { get; init; } = string.Empty;

    public DiagramTextStyle TextStyle { get; init; }

    public DiagramWireEnd GetEnd(DiagramWireEndRole role) => role == DiagramWireEndRole.From ? From : To;

    public DiagramWire WithEnd(DiagramWireEndRole role, DiagramWireEnd end)
    {
        if (role == DiagramWireEndRole.From)
        {
            return this with
            {
                From = end,
            };
        }

        return this with
        {
            To = end,
        };
    }

    public DiagramWire WithLabel(string label) => this with
    {
        Label = label,
    };

    public DiagramWire WithColor(DiagramColor color) => this with
    {
        Color = color,
    };

    public DiagramWire WithTextStyle(DiagramTextStyle textStyle) => this with
    {
        TextStyle = textStyle,
    };

    /// <summary>True when neither end is attached, so the wire stands on its own like a shape.</summary>
    public bool IsFree => From is DiagramWireEnd.Loose && To is DiagramWireEnd.Loose;

    /// <summary>True when either end is attached to the node.</summary>
    public bool IsAttachedTo(string nodeId) => From.AttachedNodeId == nodeId || To.AttachedNodeId == nodeId;
}
