using System.Windows.Input;
using CGrapher.App.Common;

namespace CGrapher.App.Canvas;

/// <summary>One shape button of the picker.</summary>
public sealed record CanvasShapePickerItem(string Name, string Shortcut, StrokeIconData Icon, ICommand Choose);
