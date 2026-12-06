using CGrapher.Core.Editing;
using CGrapher.Core.Geometry;
using CGrapher.Core.Model;
using CGrapher.Core.Palette;
using static CGrapher.Core.Tests.TestDiagrams;

namespace CGrapher.Core.Tests;

public sealed class EditorPendingEditTests
{
    private const DiagramEditorChanges LiveChange = DiagramEditorChanges.Content | DiagramEditorChanges.Commands;

    [Theory]
    [InlineData(DiagramNodeKind.Rectangle)]
    [InlineData(DiagramNodeKind.Text)]
    [InlineData(DiagramNodeKind.Section)]
    public void LabelPassBecomesOneUndoStep(DiagramNodeKind kind)
    {
        var editor = NewEditor();
        var node = editor.AddNode(kind, new GeoPoint(80, 40));

        foreach (var text in new[] { "L", "Lo", "Load" })
        {
            editor.UpdateLabel(node.Id, text);
        }

        Assert.Equal("Load", editor.Document.GetNode(node.Id).Label);
        Assert.True(editor.HasPendingEdit);
        editor.CompletePendingEdit();
        Assert.False(editor.HasPendingEdit);

        editor.Undo();
        Assert.Equal(node, editor.Document.GetNode(node.Id));
        editor.Redo();
        Assert.Equal("Load", editor.Document.GetNode(node.Id).Label);
    }

    [Fact]
    public void EachLiveUpdateRaisesOneChange()
    {
        var editor = NewEditor();
        var shape = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(80, 40));
        var events = new List<DiagramEditorChanges>();
        editor.Changed += (_, args) => events.Add(args.Changes);

        editor.UpdateLabel(shape.Id, "L");
        editor.UpdateLabel(shape.Id, "Lo");
        editor.UpdateLabel(shape.Id, "Lo");
        editor.CompletePendingEdit();
        editor.CompletePendingEdit();

        Assert.Equal([LiveChange, LiveChange, LiveChange], events);
    }

    [Fact]
    public void UndoDuringALabelPassSettlesItFirstAndUndoesJustThePass()
    {
        var editor = NewEditor();
        var shape = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(80, 40));
        editor.UpdateLabel(shape.Id, "Draft");

        editor.Undo();

        Assert.Equal(shape, editor.Document.GetNode(shape.Id));
        Assert.False(editor.HasPendingEdit);
        Assert.True(editor.CanRedo);
        editor.Redo();
        Assert.Equal("Draft", editor.Document.GetNode(shape.Id).Label);
    }

    [Fact]
    public void SavingIncludesThePendingTextAndRecordsIt()
    {
        var editor = NewEditor();
        var shape = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(80, 40));
        editor.MarkSaved();
        editor.UpdateLabel(shape.Id, "Draft");

        var json = editor.Serialize();
        editor.MarkSaved();

        var reloaded = NewEditor();
        reloaded.Load(json);
        Assert.Equal("Draft", reloaded.Document.GetNode(shape.Id).Label);
        Assert.False(editor.HasPendingEdit);
        Assert.False(editor.IsDirty);
        editor.Undo();
        Assert.Equal(shape, editor.Document.GetNode(shape.Id));
    }

    [Fact]
    public async Task SaveAsyncIncludesThePendingText()
    {
        var editor = NewEditor();
        var shape = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(80, 40));
        editor.UpdateLabel(shape.Id, "Draft");
        using var stream = new MemoryStream();

        await editor.SaveAsync(stream, CancellationToken.None);

        stream.Position = 0;
        var reloaded = NewEditor();
        await reloaded.LoadAsync(stream, CancellationToken.None);
        Assert.Equal("Draft", reloaded.Document.GetNode(shape.Id).Label);
        Assert.False(editor.HasPendingEdit);
        Assert.False(editor.IsDirty);
    }

    [Fact]
    public void AnotherOperationRecordsThePendingEditAsItsOwnStepFirst()
    {
        var editor = NewEditor();
        var shape = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(80, 40));
        editor.UpdateLabel(shape.Id, "Draft");

        editor.SetColor(DiagramColor.FromKey(PaletteKey.Red));

        Assert.False(editor.HasPendingEdit);
        editor.Undo();
        Assert.Equal("Draft", editor.Document.GetNode(shape.Id).Label);
        Assert.Equal(shape.Color, editor.Document.GetNode(shape.Id).Color);
        editor.Undo();
        Assert.Equal(shape, editor.Document.GetNode(shape.Id));
    }

    [Fact]
    public void StartingADragRecordsThePendingEditFirst()
    {
        var editor = NewEditor();
        var shape = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(80, 40));
        editor.UpdateLabel(shape.Id, "Draft");

        editor.BeginMove(shape.Id, new GeoPoint(80, 40), false);
        Assert.False(editor.HasPendingEdit);
        editor.UpdateMove(new GeoPoint(300, 40), 1, false);
        editor.EndMove();

        editor.Undo();
        Assert.Equal("Draft", editor.Document.GetNode(shape.Id).Label);
        AssertPoint(shape.Bounds.TopLeft, editor.Document.GetNode(shape.Id).Bounds.TopLeft);
    }

    [Fact]
    public void LiveUpdatesOnAnotherObjectStartANewStep()
    {
        var editor = NewEditor();
        var shape = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(80, 40));
        var wire = editor.AddWireWithLooseEnd(Attached(shape.Id), new GeoPoint(400, 0));

        editor.UpdateLabel(shape.Id, "a");
        editor.UpdateLabel(wire.Id, "w");
        editor.SetLabel(shape.Id, "b");

        editor.Undo();
        Assert.Equal("a", editor.Document.GetNode(shape.Id).Label);
        Assert.Equal("w", editor.Document.GetWire(wire.Id).Label);
        editor.Undo();
        Assert.Equal(string.Empty, editor.Document.GetWire(wire.Id).Label);
        editor.Undo();
        Assert.Equal(string.Empty, editor.Document.GetNode(shape.Id).Label);
    }

    [Fact]
    public void CommittingTheSameLabelJoinsThePassIntoOneStep()
    {
        var editor = NewEditor();
        var text = editor.AddNode(DiagramNodeKind.Text, new GeoPoint(80, 400));
        editor.UpdateLabel(text.Id, " Hi");
        editor.UpdateLabel(text.Id, " Hi ");

        editor.CommitLabelEdit(text.Id, " Hi ");

        Assert.Equal("Hi", editor.Document.GetNode(text.Id).Label);
        Assert.False(editor.HasPendingEdit);
        editor.Undo();
        Assert.Equal(text, editor.Document.GetNode(text.Id));
    }

    [Fact]
    public void PendingEditCountsAsUndoableAndDirtyButHoldsBackRedo()
    {
        var editor = NewEditor();
        var shape = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(80, 40));
        editor.Load(editor.Serialize());
        editor.SetLabel(shape.Id, "first");
        editor.Undo();
        Assert.False(editor.CanUndo);
        Assert.False(editor.IsDirty);
        Assert.True(editor.CanRedo);

        editor.UpdateLabel(shape.Id, "x");
        Assert.True(editor.CanUndo);
        Assert.True(editor.IsDirty);
        Assert.False(editor.CanRedo);

        editor.UpdateLabel(shape.Id, string.Empty);
        editor.CompletePendingEdit();
        Assert.False(editor.CanUndo);
        Assert.False(editor.IsDirty);
        Assert.True(editor.CanRedo);
    }

    [Fact]
    public void NewDocumentDropsAPendingEdit()
    {
        var editor = NewEditor();
        var shape = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(80, 40));
        editor.UpdateLabel(shape.Id, "Draft");

        editor.NewDocument();

        Assert.False(editor.HasPendingEdit);
        Assert.False(editor.CanUndo);
        Assert.False(editor.IsDirty);
    }

    [Fact]
    public void WidthDragBecomesOneUndoStep()
    {
        var editor = NewEditor();
        var shape = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(80, 40));
        var wire = editor.AddWireWithLooseEnd(Attached(shape.Id), new GeoPoint(500, 0));

        editor.UpdateWireWidth(2.3);
        editor.UpdateWireWidth(4.4);
        editor.UpdateWireWidth(7.3);
        Assert.Equal(DiagramWire.MaxWidth, editor.Document.GetWire(wire.Id).Width);
        editor.CompletePendingEdit();

        editor.Undo();
        Assert.Equal(wire, editor.Document.GetWire(wire.Id));
    }

    [Fact]
    public void WidthUpdateThatChangesNothingStartsNoPendingEdit()
    {
        var editor = NewEditor();
        var shape = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(80, 40));

        editor.UpdateWireWidth(DiagramWire.MaxWidth);
        Assert.False(editor.HasPendingEdit);

        editor.AddWireWithLooseEnd(Attached(shape.Id), new GeoPoint(500, 0));
        editor.UpdateWireWidth(DiagramWire.DefaultWidth + .1);
        Assert.False(editor.HasPendingEdit);
    }

    [Fact]
    public void TypingAfterANudgeKeepsBothStepsAndCompleteNudgeLeavesTheTypingAlone()
    {
        var editor = NewEditor();
        var shape = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(80, 40));
        editor.Nudge(5, 0);
        editor.UpdateLabel(shape.Id, "Moved");

        editor.CompleteNudge();
        Assert.True(editor.HasPendingEdit);
        editor.CompletePendingEdit();

        editor.Undo();
        Assert.Equal(string.Empty, editor.Document.GetNode(shape.Id).Label);
        AssertPoint(shape.X + 5, shape.Y, editor.Document.GetNode(shape.Id).Bounds.TopLeft);
        editor.Undo();
        Assert.Equal(shape, editor.Document.GetNode(shape.Id));
    }

    [Fact]
    public void NudgeIsRecordedWithItsMembershipBeforeTheNextOperation()
    {
        var editor = NewEditor();
        var section = editor.AddNode(DiagramNodeKind.Section, new GeoPoint(540, 360));
        var shape = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(250, 250));
        for (var i = 0; i < 6; i++)
        {
            editor.Nudge(DiagramEditor.NudgeLargeStep, 0);
        }

        editor.Nudge(0, DiagramEditor.NudgeStep);
        editor.SetColor(DiagramColor.FromKey(PaletteKey.Red));

        editor.Undo();
        var nudged = editor.Document.GetNode(shape.Id);
        Assert.Equal(shape.Color, nudged.Color);
        Assert.Equal(section.Id, nudged.ParentId);
        AssertPoint(230, 211, nudged.Bounds.TopLeft);
        editor.Undo();
        Assert.Equal(shape, editor.Document.GetNode(shape.Id));
    }
}
