namespace CGrapher.Core.Interaction;

/// <summary>Request to open the in-place label editor.</summary>
public sealed class CanvasLabelEditRequestedEventArgs(string objectId) : EventArgs
{
    /// <summary>Node, wire or section whose label (section title) is edited.</summary>
    public string ObjectId { get; } = objectId;
}
