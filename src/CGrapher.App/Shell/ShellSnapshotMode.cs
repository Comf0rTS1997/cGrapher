using System.Diagnostics;
using CGrapher.App.Export;
using CGrapher.Core.Editing;
using CGrapher.Core.Export;
using CGrapher.Core.Settings;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Windows.Graphics;
using Windows.Graphics.Imaging;
using Windows.Storage.Streams;

namespace CGrapher.App.Shell;

/// <summary>Renders the main window off-screen to a PNG and exits, so UI can be verified without showing it.</summary>
public sealed class ShellSnapshotMode
{
    private const int SuccessExitCode = 0;
    private const int CaptureFailedExitCode = 1;
    private const int InvalidArgumentsExitCode = 2;
    private const int SettleFrameCount = 2;
    private const int MaxResizeAttempts = 4;
    private const int MaxResizeFrameCount = 60;
    private const double SizeTolerance = 0.5;
    private const double MaxRasterizationScale = 5.0;
    private const int OffscreenGap = 100;
    private const double PngDpi = 96;
    private const string BackdropStandInStyleKey = "ShellSnapshotBackdropStyle";

    // A grid without definitions still has one implicit row and column.
    private const int MinimumGridSpan = 1;
    private static readonly TimeSpan captureTimeout = TimeSpan.FromSeconds(30);

    // Long enough for the pane, dialog and menu transitions to finish.
    private static readonly TimeSpan transitionSettleTime = TimeSpan.FromMilliseconds(600);

    private readonly ShellSnapshotRequest request;
    private readonly MainWindow window;
    private readonly EditorSettings settings;
    private readonly DiagramEditor editor;
    private readonly ShellDocumentService documents;
    private readonly ShellDialogService dialogs;
    private readonly ExportDialogService exportDialogs;
    private readonly ShellSnapshotExport export;
    private readonly ExportActivity exportActivity;
    private readonly ShellSnapshotWindow nativeWindow;
    private DispatcherQueueTimer? watchdog;
    private bool finished;

    public ShellSnapshotMode(
        ShellSnapshotRequest request,
        MainWindow window,
        EditorSettings settings,
        DiagramEditor editor,
        ShellDocumentService documents,
        ShellDialogService dialogs,
        ExportDialogService exportDialogs,
        ShellSnapshotExport export,
        ExportActivity exportActivity)
    {
        this.request = request;
        this.window = window;
        this.settings = settings;
        this.editor = editor;
        this.documents = documents;
        this.dialogs = dialogs;
        this.exportDialogs = exportDialogs;
        this.export = export;
        this.exportActivity = exportActivity;
        nativeWindow = new ShellSnapshotWindow(window);
    }

    public void Start()
    {
        if (request.Error is not null)
        {
            Finish(InvalidArgumentsExitCode, request.Error);
            return;
        }

        var root = window.Content as Panel
            ?? throw new InvalidOperationException($"{nameof(MainWindow)} content must be a Panel to take a snapshot.");
        ApplySettingOverrides();

        AddBackdropStandIn(root);
        IgnoreInput(root);
        root.Loaded += OnRootLoaded;
        window.Activated += OnWindowActivated;
        StartWatchdog();

        // Mica can fail fast (0xC000027B) attaching to this inert window's first frame, and captures never show it anyway.
        window.SystemBackdrop = null;

        // The window is inert before it is first shown, so not even the first show can take the foreground.
        nativeWindow.MakeInert();
        MoveOffscreen();
        window.AppWindow.IsShownInSwitchers = false;
        window.AppWindow.Show(false);
    }

    // Second barrier behind the disabled window: whatever input still reaches the XAML root is dropped.
    private static void IgnoreInput(UIElement root)
    {
        root.IsHitTestVisible = false;
        root.AddHandler(UIElement.PreviewKeyDownEvent, new KeyEventHandler(OnKeyIgnored), true);
        root.AddHandler(UIElement.PreviewKeyUpEvent, new KeyEventHandler(OnKeyIgnored), true);
    }

    private static void OnKeyIgnored(object sender, KeyRoutedEventArgs args)
    {
        args.Handled = true;
    }

    // An activated snapshot window has taken the foreground and the user's typing, so the run fails loudly.
    private void OnWindowActivated(object sender, WindowActivatedEventArgs args)
    {
        if (args.WindowActivationState != WindowActivationState.Deactivated)
        {
            Finish(CaptureFailedExitCode, "Snapshot failed: the snapshot window was activated and could have taken keyboard input.");
        }
    }

    private static Task WaitForFramesAsync(int frameCount)
    {
        var completion = new TaskCompletionSource();
        var remaining = frameCount;

        void OnRendering(object? sender, object args)
        {
            remaining--;
            if (remaining > 0)
            {
                return;
            }

            CompositionTarget.Rendering -= OnRendering;
            completion.SetResult();
        }

        CompositionTarget.Rendering += OnRendering;
        return completion.Task;
    }

    private async void OnRootLoaded(object sender, RoutedEventArgs args)
    {
        var root = (FrameworkElement)sender;
        root.Loaded -= OnRootLoaded;
        try
        {
            if (request.ExportFormat is { } format && request.ExportPath is { } exportPath)
            {
                await ExportAsync(format, exportPath);
                Finish(SuccessExitCode, $"Exported to {exportPath}");
                return;
            }

            await CaptureAsync(root);
            Finish(SuccessExitCode, $"Snapshot written to {request.OutputPath}");
        }
        catch (Exception exception)
        {
            // Every failure must end the process with a non-zero code instead of leaving a hidden window behind.
            Finish(CaptureFailedExitCode, $"Snapshot failed: {exception}");
        }
    }

    private static async Task WaitForSizeChangeAsync(FrameworkElement root)
    {
        var width = root.ActualWidth;
        var height = root.ActualHeight;
        for (var frame = 0; frame < MaxResizeFrameCount && root.ActualWidth == width && root.ActualHeight == height; frame++)
        {
            await WaitForFramesAsync(1);
        }
    }

    private async Task CaptureAsync(FrameworkElement root)
    {
        await WaitForFramesAsync(SettleFrameCount);
        await FitContentToRequestAsync(root);
        await PrepareDocumentAsync();
        await window.WaitForCanvasIdleAsync();
        await ApplyPaneOverrideAsync();
        await EnterDemoAsync();
        await OpenLabelEditorAsync();
        await OpenPopupAsync();
        await WaitForFramesAsync(SettleFrameCount);
        var image = await ShellSnapshotRenderer.RenderAsync(root, request.Width, request.Height);
        await WritePngAsync(image);
    }

    // Lays out demo mode through its command; the canvas settles once it has grown into the space the chrome left.
    private async Task EnterDemoAsync()
    {
        if (!request.Demo)
        {
            return;
        }

        window.ViewModel.DemoCommand.Execute(null);
        await WaitForFramesAsync(SettleFrameCount);
        await window.WaitForCanvasIdleAsync();
    }

    // Opens like the "Edit text" command but stays unfocused, because the inert window must never take focus.
    private async Task OpenLabelEditorAsync()
    {
        if (request.EditId is not { } id)
        {
            return;
        }

        window.EditCanvasLabel(id);
        await WaitForFramesAsync(SettleFrameCount);
        var bounds = window.CanvasLabelEditorBounds ?? throw new InvalidOperationException($"The label editor did not open on '{id}'.");
        Console.Out.WriteLine(FormattableString.Invariant($"Label editor open on {id} at {bounds.X:F1},{bounds.Y:F1} size {bounds.Width:F1}x{bounds.Height:F1}"));
    }

    // The window still loads, inert and off-screen, so the export sees the same theme and fonts as the app.
    private async Task ExportAsync(ExportFormat format, string path)
    {
        await WaitForFramesAsync(SettleFrameCount);
        await PrepareDocumentAsync();
        await export.RunAsync(format, path, request.ExportOptionsPath);
    }

    // RenderTargetBitmap cannot capture Mica, so a themed layer behind the content paints Mica's solid fallback.
    private static void AddBackdropStandIn(Panel root)
    {
        var standIn = new Border { Style = (Style)Application.Current.Resources[BackdropStandInStyleKey] };
        if (root is Grid grid)
        {
            Grid.SetRowSpan(standIn, Math.Max(MinimumGridSpan, grid.RowDefinitions.Count));
            Grid.SetColumnSpan(standIn, Math.Max(MinimumGridSpan, grid.ColumnDefinitions.Count));
        }

        root.Children.Insert(0, standIn);
    }

    private void ApplySettingOverrides()
    {
        // The window follows the theme setting, so a requested theme has to win over a loaded settings file.
        if (request.Theme is { } theme)
        {
            settings.Theme = theme == ApplicationTheme.Dark ? EditorTheme.Dark : EditorTheme.Light;
        }
    }

    // Applied once loaded so the capture goes through the real pane transition.
    private async Task ApplyPaneOverrideAsync()
    {
        if (request.PaneVisible is not { } paneVisible || settings.PropertiesPaneVisible == paneVisible)
        {
            return;
        }

        settings.PropertiesPaneVisible = paneVisible;
        await Task.Delay(transitionSettleTime);
    }

    private async Task PrepareDocumentAsync()
    {
        if (request.OpenPath is { } path)
        {
            await documents.LoadAsync(path);
        }

        if (request.SelectIds.Count > 0)
        {
            editor.Select(request.SelectIds);
        }
    }

    private async Task OpenPopupAsync()
    {
        if (request.Popup == ShellSnapshotPopup.None)
        {
            return;
        }

        var opening = request.Popup == ShellSnapshotPopup.AppMenu ? window.OpenAppMenuAsync() : OpenDialogAsync();
        await opening;
        await Task.Delay(transitionSettleTime);
    }

    private async Task OpenDialogAsync()
    {
        var opened = new TaskCompletionSource();

        void OnOpened(object? sender, EventArgs args)
        {
            dialogs.DialogOpened -= OnOpened;
            opened.TrySetResult();
        }

        dialogs.DialogOpened += OnOpened;

        // The dialog task completes only when the dialog closes, so wait for whichever comes first and surface its failure.
        Task showing = request.Popup switch
        {
            ShellSnapshotPopup.SettingsDialog => dialogs.ShowSettingsAsync(),
            ShellSnapshotPopup.AboutDialog => dialogs.ShowAboutAsync(),
            ShellSnapshotPopup.LicenseDialog => dialogs.ShowLicenseAsync(ShellLicenseDocument.License),
            ShellSnapshotPopup.NoticesDialog => dialogs.ShowLicenseAsync(ShellLicenseDocument.ThirdPartyNotices),
            ShellSnapshotPopup.SaveChangesDialog => dialogs.ShowSaveChangesAsync(documents.DisplayName),
            ShellSnapshotPopup.ExportDialog => exportDialogs.ShowAsync(request.DialogExportFormat),
            _ => throw new InvalidOperationException($"{request.Popup} is not a dialog."),
        };

        await await Task.WhenAny(opened.Task, showing);
    }

    private async Task FitContentToRequestAsync(FrameworkElement root)
    {
        // The XAML root spans the extended title bar too, so size the window by measured content rather than client size.
        for (var attempt = 0; !HasRequestedSize(root); attempt++)
        {
            if (attempt == MaxResizeAttempts)
            {
                throw new InvalidOperationException(
                    $"Window content stayed at {root.ActualWidth}x{root.ActualHeight} instead of {request.Width}x{request.Height}.");
            }

            var scale = root.XamlRoot.RasterizationScale;
            var size = window.AppWindow.Size;
            nativeWindow.Resize(new SizeInt32(
                size.Width + (int)Math.Round((request.Width - root.ActualWidth) * scale),
                size.Height + (int)Math.Round((request.Height - root.ActualHeight) * scale)));
            await WaitForSizeChangeAsync(root);
        }
    }

    private bool HasRequestedSize(FrameworkElement root)
    {
        return Math.Abs(root.ActualWidth - request.Width) <= SizeTolerance
            && Math.Abs(root.ActualHeight - request.Height) <= SizeTolerance;
    }

    private async Task WritePngAsync(ShellSnapshotImage image)
    {
        var folder = Path.GetDirectoryName(request.OutputPath);
        if (!string.IsNullOrEmpty(folder))
        {
            Directory.CreateDirectory(folder);
        }

        using var encoded = new InMemoryRandomAccessStream();
        var encoder = await BitmapEncoder.CreateAsync(BitmapEncoder.PngEncoderId, encoded);
        encoder.SetPixelData(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Premultiplied, (uint)image.Width, (uint)image.Height, PngDpi, PngDpi, image.Pixels);
        await encoder.FlushAsync();
        encoded.Seek(0);
        await using var file = File.Create(request.OutputPath);
        await encoded.AsStreamForRead().CopyToAsync(file);
    }

    private void MoveOffscreen()
    {
        // Park the window left of every display, far enough that no DPI scale lets it reach a visible screen.
        var displays = DisplayArea.FindAll();
        var left = 0;
        var top = 0;
        for (var index = 0; index < displays.Count; index++)
        {
            var bounds = displays[index].OuterBounds;
            left = Math.Min(left, bounds.X);
            top = Math.Min(top, bounds.Y);
        }

        var widestWindow = (int)Math.Ceiling(request.Width * MaxRasterizationScale);
        nativeWindow.Move(new PointInt32(left - widestWindow - OffscreenGap, top));
    }

    private void StartWatchdog()
    {
        watchdog = window.DispatcherQueue.CreateTimer();
        watchdog.Interval = captureTimeout;
        watchdog.IsRepeating = false;
        watchdog.Tick += OnWatchdogTick;
        watchdog.Start();
    }

    private void OnWatchdogTick(DispatcherQueueTimer sender, object args)
    {
        Finish(CaptureFailedExitCode, $"Snapshot timed out after {captureTimeout.TotalSeconds} s.");
    }

    private void Finish(int exitCode, string message)
    {
        if (finished)
        {
            return;
        }

        finished = true;
        watchdog?.Stop();
        var writer = exitCode == SuccessExitCode ? Console.Out : Console.Error;
        writer.WriteLine(message);
        writer.Flush();
        Trace.WriteLine(message);
        Environment.ExitCode = exitCode;
        _ = ExitOnceExportStoppedAsync();
    }

    // The watchdog or an activation can end the run mid-export, so the export stops and removes its temporary file before the process exits.
    private async Task ExitOnceExportStoppedAsync()
    {
        await exportActivity.StopAsync();
        Application.Current.Exit();
    }
}
