using CGrapher.App.Common;
using CGrapher.Core.Editing;
using CGrapher.Core.Model;
using CGrapher.Core.Palette;
using CGrapher.Core.Settings;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CGrapher.App.Properties;

/// <summary>Pane for one selected wire: label, routing, line, arrows, colour and actions.</summary>
public sealed partial class PropertiesWireViewModel : ObservableObject
{
    private const int SolidIndex = 0;
    private const int DashedIndex = 1;
    private const string EndSeparator = " → ";
    private const string LooseEndNameKey = "PropertiesWireLooseEnd";
    private const string LineWidthFormatKey = "PropertiesWireWidthFormat";

    private readonly DiagramEditor editor;
    private readonly AppStrings strings;
    private string? wireId;
    private double writtenLineWidth;
    private bool isLoading;
    private bool isDraggingLineWidth;
    private bool isWritingLineWidth;

    public PropertiesWireViewModel(DiagramEditor editor, EditorSettings settings, AppFontCatalog fonts, AppStrings strings)
    {
        this.editor = editor;
        this.strings = strings;

        // The label, text style and colour row keep per-pane editing state, so this pane composes its own.
        Label = new PropertiesLabelViewModel(editor);
        TextStyle = new PropertiesTextStyleViewModel(editor, settings, fonts, strings);
        LineColors = new PropertiesSwatchRowViewModel(editor, strings, PropertiesSwatchPurpose.Fill);
        Subtitle = string.Empty;
        LineWidthText = string.Empty;
    }

    public PropertiesLabelViewModel Label { get; }

    public PropertiesTextStyleViewModel TextStyle { get; }

    public PropertiesSwatchRowViewModel LineColors { get; }

    [ObservableProperty]
    public partial string Subtitle { get; private set; }

    /// <summary>Gets or sets the routing as an index in <see cref="DiagramRouting"/> order.</summary>
    [ObservableProperty]
    public partial int RoutingIndex { get; set; }

    /// <summary>Gets or sets 0 for a solid line and 1 for a dashed one.</summary>
    [ObservableProperty]
    public partial int DashIndex { get; set; }

    [ObservableProperty]
    public partial double LineWidth { get; set; }

    [ObservableProperty]
    public partial string LineWidthText { get; private set; }

    [ObservableProperty]
    public partial bool ArrowStart { get; set; }

    [ObservableProperty]
    public partial bool ArrowEnd { get; set; }

    public void Load(DiagramWire wire, PaletteTheme theme)
    {
        // Another wire, or a width changed elsewhere such as by an undo, ends the drag so the slider shows the wire again.
        if (wire.Id != wireId || (!isWritingLineWidth && wire.Width != writtenLineWidth))
        {
            EndLineWidthDrag();
        }

        wireId = wire.Id;
        Subtitle = EndName(wire.From) + EndSeparator + EndName(wire.To);
        LineWidthText = strings.Format(LineWidthFormatKey, wire.Width);
        isLoading = true;
        try
        {
            RoutingIndex = (int)wire.Routing;
            DashIndex = wire.Dashed ? DashedIndex : SolidIndex;
            if (!isDraggingLineWidth)
            {
                LineWidth = wire.Width;
            }

            ArrowStart = wire.ArrowStart;
            ArrowEnd = wire.ArrowEnd;
        }
        finally
        {
            isLoading = false;
        }

        Label.Load(wire.Id, wire.Label);
        TextStyle.Load([wire.TextStyle], DiagramTextRole.WireLabel, theme);
        LineColors.Load(PropertiesSwatchValue.Of(wire.Color), PaletteResolver.Swatch(wire.Color, theme).Stroke, theme);
    }

    public void EndEdits()
    {
        Label.EndEdit();
        EndLineWidthDrag();
    }

    /// <summary>Ends a thickness drag so it stays one undo step; called when the slider releases the pointer or loses focus, and before document commands.</summary>
    public void EndLineWidthDrag()
    {
        if (!isDraggingLineWidth)
        {
            return;
        }

        isDraggingLineWidth = false;
        editor.CompletePendingEdit();
    }

    [RelayCommand]
    private void Reverse() => editor.ReverseWires();

    [RelayCommand]
    private void Delete() => editor.DeleteSelection();

    partial void OnRoutingIndexChanged(int value)
    {
        var routing = (DiagramRouting)value;
        if (CurrentWire() is { } wire && Enum.IsDefined(routing) && wire.Routing != routing)
        {
            editor.SetWireRouting(routing);
        }
    }

    partial void OnDashIndexChanged(int value)
    {
        if (CurrentWire() is { } wire && value is SolidIndex or DashedIndex && wire.Dashed != (value == DashedIndex))
        {
            editor.SetWireDashed(value == DashedIndex);
        }
    }

    partial void OnLineWidthChanged(double value)
    {
        if (CurrentWire() is not { } wire || !double.IsFinite(value))
        {
            return;
        }

        // The write reloads the pane synchronously, and that reload must not read the drag's own width as a change made elsewhere.
        isDraggingLineWidth = true;
        isWritingLineWidth = true;
        try
        {
            editor.UpdateWireWidth(value);
        }
        finally
        {
            isWritingLineWidth = false;
        }

        writtenLineWidth = editor.Document.FindWire(wire.Id)?.Width ?? value;
    }

    partial void OnArrowStartChanged(bool value)
    {
        if (CurrentWire() is { } wire && wire.ArrowStart != value)
        {
            editor.SetArrowStart(value);
        }
    }

    partial void OnArrowEndChanged(bool value)
    {
        if (CurrentWire() is { } wire && wire.ArrowEnd != value)
        {
            editor.SetArrowEnd(value);
        }
    }

    /// <summary>The wire user edits apply to, or null while the pane is loading values.</summary>
    private DiagramWire? CurrentWire() => isLoading || wireId is null ? null : editor.Document.FindWire(wireId);

    private string EndName(DiagramWireEnd end) =>
        end.AttachedNodeId is { } nodeId && editor.Document.FindNode(nodeId) is { } node ? PropertiesText.NodeName(node) : strings.Get(LooseEndNameKey);
}
