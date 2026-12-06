using CGrapher.Core.Editing;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CGrapher.App.Properties;

/// <summary>Label or name box: every keystroke reaches the document, and one editing pass stays a single undo step.</summary>
public sealed partial class PropertiesLabelViewModel : ObservableObject
{
    // TextBox reports line breaks as "\r"; labels store "\n".
    private const string LabelLineEnding = "\n";

    private readonly DiagramEditor editor;
    private string? targetId;
    private string? writtenLabel;
    private bool isEditing;
    private bool isLoading;

    public PropertiesLabelViewModel(DiagramEditor editor)
    {
        this.editor = editor;
        ShowText(string.Empty);
    }

    [ObservableProperty]
    public partial string Text { get; set; }

    /// <summary>Shows the object's label; while the user is typing for this object the box is left alone unless the label changed elsewhere.</summary>
    public void Load(string objectId, string label)
    {
        if (isEditing && objectId == targetId && Normalize(label) == writtenLabel)
        {
            return;
        }

        EndEdit();
        targetId = objectId;
        ShowText(label);
    }

    /// <summary>Ends the editing pass so its changes stay one undo step; called when the box loses focus, on Enter and before document commands.</summary>
    public void EndEdit()
    {
        // Only a pass this box started is ended, so a canvas nudge burst is never cut short.
        if (!isEditing)
        {
            return;
        }

        isEditing = false;
        editor.CompletePendingEdit();
    }

    private static string Normalize(string text) => text.ReplaceLineEndings(LabelLineEnding);

    partial void OnTextChanged(string value)
    {
        if (isLoading || targetId is not { } objectId)
        {
            return;
        }

        var label = Normalize(value);
        if (CurrentLabel(objectId) is not { } current || Normalize(current) == label)
        {
            // The box echoing the stored label back is not typing.
            return;
        }

        isEditing = true;
        writtenLabel = label;
        editor.UpdateLabel(objectId, label);
    }

    // Text set by the pane itself is not typing.
    private void ShowText(string text)
    {
        isLoading = true;
        try
        {
            Text = text;
        }
        finally
        {
            isLoading = false;
        }
    }

    private string? CurrentLabel(string objectId) =>
        editor.Document.FindNode(objectId)?.Label ?? editor.Document.FindWire(objectId)?.Label;
}
