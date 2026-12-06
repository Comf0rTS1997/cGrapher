using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace CGrapher.App.Canvas;

/// <summary>View pieces the label editor drives: the positioned frame, its transform, the text box and where focus returns.</summary>
internal sealed record CanvasLabelEditorParts(
    FrameworkElement Frame,
    CompositeTransform Transform,
    TextBox Box,
    Control FocusReturn,
    Style ShapeStyle,
    Style WireStyle,
    Style SectionStyle);
