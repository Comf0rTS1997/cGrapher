using System.Globalization;
using CGrapher.App.Common;
using CGrapher.Core.Camera;
using CGrapher.Core.Editing;
using CGrapher.Core.Geometry;
using CGrapher.Core.Model;
using CGrapher.Core.Sections;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;
using Windows.System;
using Windows.UI.Core;

namespace CGrapher.App.Canvas;

/// <summary>In-place text box over a node label, wire label chip or section title; typing updates the label live.</summary>
internal sealed class CanvasLabelEditor
{
    // The title editor never gets narrower than this at the design title size, even on a small section.
    private const double SectionTitleMinWidth = 120;
    private const double Unscaled = 1;

    // TextBox reports line breaks as "\r"; labels store "\n".
    private const string LabelLineEnding = "\n";

    private readonly DiagramEditor editor;
    private readonly CameraState camera;
    private readonly FrameworkElement frame;
    private readonly CompositeTransform transform;
    private readonly TextBox box;
    private readonly Control focusReturn;
    private readonly Style shapeStyle;
    private readonly Style wireStyle;
    private readonly Style sectionStyle;
    private readonly AppTextFont textFont;
    private readonly AppInputTrace trace;
    private LabelTarget? target;
    private FontFamily? fontFamily;
    private string shownLabel = string.Empty;
    private bool edited;

    // Only a box this edit has focused can lose focus, so a late LostFocus from an earlier edit never closes it.
    private bool focusedOnce;

    /// <summary>The editor shows text in the same installed family the canvas draws each label in.</summary>
    public CanvasLabelEditor(DiagramEditor editor, CameraState camera, CanvasLabelEditorParts parts, AppTextFont textFont, AppInputTrace trace)
    {
        ArgumentNullException.ThrowIfNull(textFont);
        this.editor = editor;
        this.textFont = textFont;
        this.camera = camera;
        this.trace = trace;
        frame = parts.Frame;
        transform = parts.Transform;
        box = parts.Box;
        focusReturn = parts.FocusReturn;
        shapeStyle = parts.ShapeStyle;
        wireStyle = parts.WireStyle;
        sectionStyle = parts.SectionStyle;
        box.PreviewKeyDown += OnBoxPreviewKeyDown;
        box.TextChanged += OnBoxTextChanged;
        box.GotFocus += OnBoxGotFocus;
        box.LostFocus += OnBoxLostFocus;
    }

    /// <summary>The editor closed after a commit or cancel; the interaction must be told.</summary>
    public event EventHandler? Ended;

    private enum CloseReason
    {
        Commit,
        Enter,
        Escape,
        LostFocus,
        Abandon,
    }

    public string? EditingId => target?.Id;

    public bool IsOpen => target is not null;

    /// <summary>Gets the editor's bounds in the coordinates of the given element, or null while it is closed.</summary>
    public Rect? BoundsIn(UIElement element)
    {
        if (target is null)
        {
            return null;
        }

        return frame.TransformToVisual(element).TransformBounds(new Rect(0, 0, frame.ActualWidth, frame.ActualHeight));
    }

    /// <summary>Shows the editor over the object's label without taking focus; returns false for a missing object.</summary>
    public bool Open(string objectId, CanvasColors colors)
    {
        if (TargetFor(objectId) is not { } opened)
        {
            trace.Write(CanvasInputTraceText.EditorArea, $"open skipped id={objectId} reason=missing");
            return false;
        }

        target = opened;
        edited = false;
        focusedOnce = false;
        box.Style = StyleFor(opened.Kind);
        ShowLabel(opened.OriginalText);
        ApplyTextStyle(colors);
        frame.Visibility = Visibility.Visible;
        UpdatePosition();
        frame.UpdateLayout();
        TraceOpened(opened);
        return true;
    }

    /// <summary>Moves keyboard focus into the open editor and selects all its text.</summary>
    public void Focus()
    {
        if (target is not { } current)
        {
            return;
        }

        var focused = box.Focus(FocusState.Programmatic);
        focusedOnce |= focused;
        box.SelectAll();
        trace.Write(CanvasInputTraceText.EditorArea, $"focus id={current.Id} focused={focused} state={box.FocusState}");
    }

    /// <summary>Commits the typed text, for example before a press elsewhere on the canvas.</summary>
    public void Commit() => Finish(BoxText, false, CloseReason.Commit);

    /// <summary>Closes without touching the document, which already dropped the object.</summary>
    public void Abandon()
    {
        if (target is not { } current)
        {
            return;
        }

        target = null;
        frame.Visibility = Visibility.Collapsed;
        TraceClosed(current, CloseReason.Abandon);
    }

    /// <summary>Follows camera moves, label style changes and label changes made elsewhere, such as an undo, while open.</summary>
    public void Refresh(CanvasColors colors)
    {
        if (target is not { } current)
        {
            return;
        }

        if (CurrentLabel(current.Id) is { } label && Normalize(label) != shownLabel)
        {
            ShowLabel(label);
        }

        ApplyTextStyle(colors);
        UpdatePosition();
    }

    /// <summary>Keeps the editor over its label; an object removed a moment ago is left to the change handler.</summary>
    public void UpdatePosition()
    {
        if (target is not { } current)
        {
            return;
        }

        if (editor.Document.FindWire(current.Id) is { } wire)
        {
            var label = editor.GetWireGeometry(wire).LabelBounds(editor.Settings.TextMetrics.WireChip(wire.TextStyle));
            Place(label.Width, label.Height, camera.WorldToScreen(label.TopLeft), camera.Zoom);
            return;
        }

        if (editor.Document.FindNode(current.Id) is not { } node)
        {
            return;
        }

        if (node.IsSection)
        {
            PlaceSectionTitle(node);
            return;
        }

        var labelBounds = NodeLabelBounds(node);
        Place(labelBounds.Width, labelBounds.Height, camera.WorldToScreen(labelBounds.TopLeft), camera.Zoom);
    }

    private string BoxText => Normalize(box.Text);

    private static string Normalize(string text) => text.ReplaceLineEndings(LabelLineEnding);

    private static GeoRect NodeLabelBounds(DiagramNode node) => ShapeLayout.LabelBox(node).Offset(node.X, node.Y);

    private static bool IsDown(VirtualKey key) =>
        InputKeyboardSource.GetKeyStateForCurrentThread(key).HasFlag(CoreVirtualKeyStates.Down);

    private static DiagramEditorTextFormat? FormatFor(VirtualKey key) => key switch
    {
        VirtualKey.B => DiagramEditorTextFormat.Bold,
        VirtualKey.I => DiagramEditorTextFormat.Italic,
        VirtualKey.U => DiagramEditorTextFormat.Underline,
        _ => null,
    };

    private Style StyleFor(CanvasLabelTargetKind kind) => kind switch
    {
        CanvasLabelTargetKind.Shape => shapeStyle,
        CanvasLabelTargetKind.Wire => wireStyle,
        _ => sectionStyle,
    };

    private LabelTarget? TargetFor(string objectId)
    {
        if (editor.Document.FindWire(objectId) is { } wire)
        {
            return new LabelTarget(objectId, CanvasLabelTargetKind.Wire, wire.Label);
        }

        if (editor.Document.FindNode(objectId) is not { } node)
        {
            return null;
        }

        return new LabelTarget(objectId, node.IsSection ? CanvasLabelTargetKind.Section : CanvasLabelTargetKind.Shape, node.Label);
    }

    // Section titles live in screen space at a constant size, left-aligned in the title slot.
    private void PlaceSectionTitle(DiagramNode section)
    {
        var metrics = editor.Settings.TextMetrics;
        var origin = camera.WorldToScreen(section.Bounds.TopLeft);
        var inset = SectionTitleLayout.Inset;
        var minWidth = SectionTitleMinWidth * SectionTitleLayout.Scale(metrics);
        var width = Math.Clamp((section.Width * camera.Zoom) - (2 * inset), minWidth, SectionTitleLayout.MaxWidth(metrics));
        Place(width, SectionTitleLayout.Height(metrics), new GeoPoint(origin.X + inset, origin.Y + inset), Unscaled);
    }

    private void Place(double width, double height, GeoPoint screen, double scale)
    {
        frame.Width = width;
        frame.Height = height;
        transform.ScaleX = scale;
        transform.ScaleY = scale;
        transform.TranslateX = screen.X;
        transform.TranslateY = screen.Y;
    }

    private void ApplyTextStyle(CanvasColors colors)
    {
        if (target is not { } current)
        {
            return;
        }

        var node = editor.Document.FindNode(current.Id);
        if ((node?.TextStyle ?? editor.Document.FindWire(current.Id)?.TextStyle) is not { } style)
        {
            return;
        }

        var metrics = editor.Settings.TextMetrics;
        var isSection = current.Kind == CanvasLabelTargetKind.Section;
        box.FontFamily = FontFamilyOf(node is null ? metrics.FamilyOf(style) : metrics.FamilyOf(node));
        box.FontSize = node is null ? metrics.WireChip(style).FontSize : metrics.SizeOf(node);
        box.FontWeight = CanvasTextStyles.Weight(isSection || style.Bold);
        box.FontStyle = CanvasTextStyles.Style(!isSection && style.Italic);
        box.VerticalAlignment = node is not null && CanvasTextStyles.IsCaption(node) ? VerticalAlignment.Top : VerticalAlignment.Center;
        ApplyChipBox(ChipOf(current.Kind, style, metrics));
        if (!isSection && PaletteTextColor(style, colors) is { } brush)
        {
            box.Foreground = brush;
            return;
        }

        box.ClearValue(Control.ForegroundProperty);
    }

    private static DiagramTextChip? ChipOf(CanvasLabelTargetKind kind, DiagramTextStyle style, DiagramTextMetrics metrics) => kind switch
    {
        CanvasLabelTargetKind.Wire => metrics.WireChip(style),
        CanvasLabelTargetKind.Section => metrics.SectionChip,
        _ => null,
    };

    // Chip editors grow with their chip font like the chip they cover; shape editors keep their style's box.
    private void ApplyChipBox(DiagramTextChip? chip)
    {
        if (chip is not { } chipMetrics)
        {
            box.ClearValue(FrameworkElement.MinHeightProperty);
            box.ClearValue(Control.PaddingProperty);
            return;
        }

        box.MinHeight = chipMetrics.Height;
        box.Padding = new Thickness(chipMetrics.PaddingX, 0, chipMetrics.PaddingX, 0);
    }

    // The family object is kept while labels share a family, so refreshing an open editor allocates nothing.
    private FontFamily FontFamilyOf(string family)
    {
        var resolved = textFont.Resolve(family);
        if (fontFamily is null || !string.Equals(fontFamily.Source, resolved, StringComparison.Ordinal))
        {
            fontFamily = new FontFamily(resolved);
        }

        return fontFamily;
    }

    private static SolidColorBrush? PaletteTextColor(DiagramTextStyle style, CanvasColors colors) =>
        style.TextColor is null ? null : new SolidColorBrush(colors.TextColor(style.TextColor, colors.TextPrimary));

    // The box echoes this text back through an asynchronous TextChanged, which the echo check in OnBoxTextChanged ignores.
    private void ShowLabel(string label)
    {
        shownLabel = Normalize(label);
        box.Text = label;
        box.SelectionStart = box.Text.Length;
    }

    private string? CurrentLabel(string objectId) =>
        editor.Document.FindNode(objectId)?.Label ?? editor.Document.FindWire(objectId)?.Label;

    // Opening and closing without typing leaves the document untouched; an empty text node is still removed.
    private bool NeedsCommit(LabelTarget current, string text) =>
        edited || Normalize(text) != Normalize(current.OriginalText) || string.IsNullOrWhiteSpace(text);

    private void Finish(string text, bool returnFocus, CloseReason reason)
    {
        if (target is not { } current)
        {
            return;
        }

        target = null;
        TraceClosed(current, reason);
        if (returnFocus)
        {
            focusReturn.Focus(FocusState.Programmatic);
        }

        frame.Visibility = Visibility.Collapsed;
        if (editor.Document.ContainsObject(current.Id) && NeedsCommit(current, text))
        {
            editor.CommitLabelEdit(current.Id, text);
        }

        Ended?.Invoke(this, EventArgs.Empty);
    }

    private void OnBoxTextChanged(object sender, TextChangedEventArgs args)
    {
        var text = BoxText;
        if (target is not { } current || CurrentLabel(current.Id) is not { } label || Normalize(label) == text)
        {
            return;
        }

        shownLabel = text;
        edited = true;
        editor.UpdateLabel(current.Id, text);
    }

    // Enter commits (Shift+Enter breaks the line in shape labels), Escape restores the original text.
    private void OnBoxPreviewKeyDown(object sender, KeyRoutedEventArgs args)
    {
        if (target is not { } current)
        {
            return;
        }

        if (args.Key == VirtualKey.Enter && !(current.Kind == CanvasLabelTargetKind.Shape && IsDown(VirtualKey.Shift)))
        {
            args.Handled = true;
            Finish(BoxText, true, CloseReason.Enter);
        }
        else if (args.Key == VirtualKey.Escape)
        {
            args.Handled = true;
            Finish(current.OriginalText, true, CloseReason.Escape);
        }
        else if (current.Kind != CanvasLabelTargetKind.Section && IsDown(VirtualKey.Control) && FormatFor(args.Key) is { } format)
        {
            args.Handled = true;
            editor.ToggleTextFormat(format);
        }
    }

    // GotFocus is asynchronous too, so it only counts while the box still holds the focus.
    private void OnBoxGotFocus(object sender, RoutedEventArgs args)
    {
        if (target is not null && box.FocusState != FocusState.Unfocused)
        {
            focusedOnce = true;
        }
    }

    // LostFocus arrives asynchronously, so focus may be back in the box already or may never have reached this edit.
    private void OnBoxLostFocus(object sender, RoutedEventArgs args)
    {
        if (target is not { } current)
        {
            return;
        }

        if (!focusedOnce || box.FocusState != FocusState.Unfocused)
        {
            trace.Write(CanvasInputTraceText.EditorArea, $"lost focus ignored id={current.Id} focusedOnce={focusedOnce} state={box.FocusState} now={FocusedElement()}");
            return;
        }

        Finish(BoxText, false, CloseReason.LostFocus);
    }

    private string FocusedElement() =>
        CanvasInputTraceText.Describe(box.XamlRoot is { } root ? FocusManager.GetFocusedElement(root) : null);

    private void TraceOpened(LabelTarget opened)
    {
        if (!trace.IsEnabled)
        {
            return;
        }

        trace.Write(
            CanvasInputTraceText.EditorArea,
            string.Create(
                CultureInfo.InvariantCulture,
                $"open id={opened.Id} kind={opened.Kind} x={transform.TranslateX:F1} y={transform.TranslateY:F1} size={frame.Width:F1}x{frame.Height:F1} scale={transform.ScaleX:F2}"));
    }

    private void TraceClosed(LabelTarget closed, CloseReason reason)
    {
        if (trace.IsEnabled)
        {
            trace.Write(CanvasInputTraceText.EditorArea, $"close id={closed.Id} reason={reason} focus={FocusedElement()}");
        }
    }

    private sealed record LabelTarget(string Id, CanvasLabelTargetKind Kind, string OriginalText);
}
