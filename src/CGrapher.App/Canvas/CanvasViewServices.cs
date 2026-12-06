using CGrapher.App.Common;
using CGrapher.Core.Editing;
using CGrapher.Core.Settings;

namespace CGrapher.App.Canvas;

/// <summary>The shared services a canvas view uses, bundled so the view's constructor stays readable.</summary>
public sealed record CanvasViewServices(
    DiagramEditor Editor,
    CanvasViewState ViewState,
    CanvasInteractionFactory InteractionFactory,
    CanvasImageDrop ImageDrop,
    AppStrings Strings,
    PendingEditCoordinator PendingEdits,
    HighContrastMonitor HighContrast,
    AppInputMode InputMode,
    AppTextFont TextFont,
    AppInputTrace InputTrace);
