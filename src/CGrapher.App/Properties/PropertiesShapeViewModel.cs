using CGrapher.App.Common;
using CGrapher.Core.Editing;
using CGrapher.Core.Model;
using CGrapher.Core.Palette;
using CGrapher.Core.Settings;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.UI.Xaml;

namespace CGrapher.App.Properties;

/// <summary>Pane for one selected shape: text, kind, fill, image, layout and actions.</summary>
public sealed partial class PropertiesShapeViewModel : ObservableObject
{
    private const string SubtitleKey = "PropertiesShapeSubtitle";
    private const string InSectionKey = "PropertiesShapeInSection";
    private const string ConnectionCountKey = "CountConnection";

    private readonly DiagramEditor editor;
    private readonly ImageImportService imageImport;
    private readonly AppStrings strings;
    private readonly PropertiesText text;
    private string? nodeId;
    private bool isLoading;

    public PropertiesShapeViewModel(
        DiagramEditor editor,
        EditorSettings settings,
        AppFontCatalog fonts,
        ImageImportService imageImport,
        AppStrings strings,
        PropertiesText text)
    {
        this.editor = editor;
        this.imageImport = imageImport;
        this.strings = strings;
        this.text = text;

        // The label, text style, colour row and layout keep per-pane editing state, so this pane composes its own.
        Label = new PropertiesLabelViewModel(editor);
        TextStyle = new PropertiesTextStyleViewModel(editor, settings, fonts, strings);
        FillColors = new PropertiesSwatchRowViewModel(editor, strings, PropertiesSwatchPurpose.Fill);
        Layout = new PropertiesLayoutViewModel(editor);
        KindNames = DiagramNodeKinds.Shapes.Select(kind => DiagramNodeKinds.Get(kind).DisplayName).ToArray();
        Title = string.Empty;
        Subtitle = string.Empty;
    }

    public PropertiesLabelViewModel Label { get; }

    public PropertiesTextStyleViewModel TextStyle { get; }

    public PropertiesSwatchRowViewModel FillColors { get; }

    public PropertiesLayoutViewModel Layout { get; }

    /// <summary>Gets the shape kind names in <see cref="DiagramNodeKinds.Shapes"/> order.</summary>
    public IReadOnlyList<string> KindNames { get; }

    [ObservableProperty]
    public partial DiagramNodeKind Kind { get; private set; }

    [ObservableProperty]
    public partial string Title { get; private set; }

    [ObservableProperty]
    public partial string Subtitle { get; private set; }

    /// <summary>Gets or sets the shape kind as an index in <see cref="KindNames"/>.</summary>
    [ObservableProperty]
    public partial int KindIndex { get; set; }

    /// <summary>Gets a value indicating whether the shape has a fill; text nodes do not.</summary>
    [ObservableProperty]
    public partial bool IsFillVisible { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasImage), nameof(HasNoImage))]
    public partial DiagramImage? Image { get; private set; }

    /// <summary>Gets or sets the image mode as an index in <see cref="DiagramImageMode"/> order.</summary>
    [ObservableProperty]
    public partial int ImageModeIndex { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasImageError))]
    public partial string? ImageError { get; private set; }

    public bool HasImage => Image is not null;

    public bool HasNoImage => Image is null;

    public bool HasImageError => ImageError is not null;

    public void Load(DiagramNode node, PaletteTheme theme)
    {
        if (node.Id != nodeId)
        {
            ImageError = null;
        }

        nodeId = node.Id;
        LoadHeader(node);
        isLoading = true;
        try
        {
            KindIndex = IndexOfKind(node.Kind);
            IsFillVisible = node.Kind != DiagramNodeKind.Text;
            Image = node.ImageId is null ? null : editor.Document.Images[node.ImageId];
            ImageModeIndex = (int)node.ImageMode;
        }
        finally
        {
            isLoading = false;
        }

        Label.Load(node.Id, node.Label);
        TextStyle.Load([node.TextStyle], DiagramTextMetrics.RoleOf(node), theme);
        FillColors.Load(PropertiesSwatchValue.Of(node.Color), PaletteResolver.Swatch(node.Color, theme).Stroke, theme);
        Layout.Load(node);
    }

    public void EndEdits() => Label.EndEdit();

    /// <summary>Picks an image file over the window hosting the pane and shows it on the selected shape.</summary>
    [RelayCommand]
    private async Task AddImageAsync(XamlRoot xamlRoot)
    {
        ImageError = null;
        try
        {
            var result = await imageImport.PickAsync(xamlRoot);
            if (result.Status == ImageImportStatus.Failed)
            {
                ImageError = result.Error;
                return;
            }

            if (result.Image is { } image)
            {
                editor.SetImage(editor.AddImage(image.Data.Span, image.MimeType));
            }
        }
        catch (Exception exception)
        {
            // An exception leaving a command would end the app, so whatever went wrong is shown in the pane's error bar.
            ImageError = strings.Format(ImageImportService.UnexpectedFailureKey, exception.Message);
        }
    }

    [RelayCommand]
    private void RemoveImage() => editor.RemoveImage();

    /// <summary>Hides the import error once the user closes it.</summary>
    public void DismissImageError() => ImageError = null;

    [RelayCommand]
    private void Duplicate() => editor.Duplicate();

    [RelayCommand]
    private void Delete() => editor.DeleteSelection();

    partial void OnKindIndexChanged(int value)
    {
        if (isLoading || nodeId is null || value < 0)
        {
            return;
        }

        var kind = DiagramNodeKinds.Shapes[value];
        if (editor.Document.FindNode(nodeId) is { } node && node.Kind != kind)
        {
            editor.SetNodeKind(nodeId, kind);
        }
    }

    partial void OnImageModeIndexChanged(int value)
    {
        var mode = (DiagramImageMode)value;
        if (isLoading || !Enum.IsDefined(mode) || nodeId is null || editor.Document.FindNode(nodeId)?.ImageMode == mode)
        {
            return;
        }

        editor.SetImageMode(mode);
    }

    private static int IndexOfKind(DiagramNodeKind kind)
    {
        for (var index = 0; index < DiagramNodeKinds.Shapes.Count; index++)
        {
            if (DiagramNodeKinds.Shapes[index] == kind)
            {
                return index;
            }
        }

        throw new ArgumentOutOfRangeException(nameof(kind), kind, "Only shape kinds have a shape pane.");
    }

    private void LoadHeader(DiagramNode node)
    {
        Kind = node.Kind;
        Title = DiagramNodeKinds.Get(node.Kind).DisplayName;
        var connections = editor.Document.Wires.Count(wire => wire.IsAttachedTo(node.Id));
        var parent = node.ParentId is null ? null : editor.Document.FindNode(node.ParentId);
        var parts = new List<string> { strings.Get(SubtitleKey), strings.Plural(connections, ConnectionCountKey) };
        if (parent is not null)
        {
            parts.Add(strings.Format(InSectionKey, text.SectionName(parent)));
        }

        Subtitle = string.Join(PropertiesText.Separator, parts);
    }
}
