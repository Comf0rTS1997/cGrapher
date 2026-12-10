using CGrapher.App.Common;
using CGrapher.App.Shell;
using CGrapher.Core.Editing;
using CGrapher.Core.Geometry;
using CGrapher.Core.Model;
using CGrapher.Core.Serialization;
using CGrapher.Core.Settings;

namespace CGrapher.App.Tests;

public sealed class ShellDemoModeTests
{
    private readonly EditorSettings settings = new();
    private readonly CanvasViewState viewState = new();
    private readonly DiagramEditor editor;
    private readonly PendingEditCoordinator pendingEdits;
    private readonly ShellDemoMode demo;
    private readonly List<string> events = [];

    public ShellDemoModeTests()
    {
        editor = new DiagramEditor(settings, new DiagramFileSerializer());
        pendingEdits = new PendingEditCoordinator(editor);
        demo = new ShellDemoMode(viewState, pendingEdits);
        pendingEdits.CommitRequested += (_, _) => events.Add("commit");
        viewState.PropertyChanged += (_, args) => events.Add($"{args.PropertyName}={viewState.IsReadOnly}");
        viewState.ZoomRequested += (_, args) => events.Add($"zoom {args.Kind}");
        demo.PropertyChanged += (_, args) => events.Add($"{args.PropertyName}={demo.IsActive}");
    }

    [Fact]
    public void EnterCommitsEditsThenGoesReadOnlyThenActiveThenFits()
    {
        demo.EnterCommand.Execute(null);

        Assert.True(demo.IsActive);
        Assert.True(viewState.IsReadOnly);
        Assert.Equal(["commit", "IsReadOnly=True", "IsActive=True", "zoom Fit"], events);
    }

    [Fact]
    public void ExitEndsTheDemoBeforeReadOnlySoTheChromeReturnsFirst()
    {
        demo.EnterCommand.Execute(null);
        events.Clear();

        demo.ExitCommand.Execute(null);

        Assert.False(demo.IsActive);
        Assert.False(viewState.IsReadOnly);
        Assert.Equal(["IsActive=False", "IsReadOnly=False"], events);
    }

    [Fact]
    public void EnterRecordsAPendingLiveEdit()
    {
        editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(100, 100));
        editor.Nudge(1, 0);
        Assert.True(editor.HasPendingEdit);

        demo.EnterCommand.Execute(null);

        Assert.False(editor.HasPendingEdit);
        Assert.True(editor.CanUndo);
    }

    [Fact]
    public void OnlyTheCommandThatFitsTheStateCanExecute()
    {
        var changes = 0;
        demo.EnterCommand.CanExecuteChanged += (_, _) => changes++;
        demo.ExitCommand.CanExecuteChanged += (_, _) => changes++;
        Assert.True(demo.EnterCommand.CanExecute(null));
        Assert.False(demo.ExitCommand.CanExecute(null));

        demo.EnterCommand.Execute(null);
        Assert.False(demo.EnterCommand.CanExecute(null));
        Assert.True(demo.ExitCommand.CanExecute(null));
        demo.ExitCommand.Execute(null);

        Assert.True(demo.EnterCommand.CanExecute(null));
        Assert.False(demo.ExitCommand.CanExecute(null));
        Assert.Equal(4, changes);
    }

    [Fact]
    public void EnteringTwiceOrExitingWhileInactiveDoesNothing()
    {
        demo.ExitCommand.Execute(null);
        Assert.Empty(events);
        demo.EnterCommand.Execute(null);
        events.Clear();

        demo.EnterCommand.Execute(null);

        Assert.Empty(events);
        Assert.True(demo.IsActive);
    }

    [Fact]
    public void DemoModeNeverWritesTheSettings()
    {
        settings.PropertiesPaneVisible = false;
        settings.MinimapVisible = false;
        var written = new List<string?>();
        settings.PropertyChanged += (_, args) => written.Add(args.PropertyName);

        demo.EnterCommand.Execute(null);
        demo.ExitCommand.Execute(null);

        Assert.Empty(written);
        Assert.False(settings.PropertiesPaneVisible);
        Assert.False(settings.MinimapVisible);
    }

    [Fact]
    public void TheActiveToolAndSelectionStayAsTheyWere()
    {
        viewState.ActiveTool = EditorTool.Rectangle;
        var id = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(100, 100)).Id;
        editor.Select(id);
        events.Clear();

        demo.EnterCommand.Execute(null);
        demo.ExitCommand.Execute(null);

        Assert.DoesNotContain(events, entry => entry.StartsWith(nameof(CanvasViewState.ActiveTool), StringComparison.Ordinal));
        Assert.Equal(EditorTool.Rectangle, viewState.ActiveTool);
        Assert.Equal([id], editor.SelectedIds);
    }
}
