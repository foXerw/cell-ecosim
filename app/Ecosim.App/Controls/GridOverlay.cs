using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Ecosim.Core;

namespace Ecosim.App.Controls;

/// <summary>
/// Vector grid rules drawn over the stretched one-pixel-per-cell bitmap. The
/// rules use the same viewport coordinates as the pointer maths, so they sit
/// exactly on cell boundaries; keeping them out of the bitmap means zooming in
/// does not turn a one-pixel boundary into a whole blocky cell. Rules are one
/// device pixel wide at any display scaling, and all of them share one opacity
/// layer so intersections do not blend twice.
/// </summary>
public sealed class GridOverlay : Control
{
    public static readonly StyledProperty<Viewport> ViewportProperty =
        AvaloniaProperty.Register<GridOverlay, Viewport>(nameof(Viewport));

    public static readonly StyledProperty<bool> ShowGridProperty =
        AvaloniaProperty.Register<GridOverlay, bool>(nameof(ShowGrid), defaultValue: true);

    public static readonly StyledProperty<int> GridWidthProperty =
        AvaloniaProperty.Register<GridOverlay, int>(nameof(GridWidth));

    public static readonly StyledProperty<int> GridHeightProperty =
        AvaloniaProperty.Register<GridOverlay, int>(nameof(GridHeight));

    private static readonly IBrush RuleBrush =
        new SolidColorBrush(Color.FromRgb(0xE6, 0xEC, 0xF2));

    private const double RuleOpacity = 0.24;

    static GridOverlay()
    {
        AffectsRender<GridOverlay>(ViewportProperty, ShowGridProperty,
                                   GridWidthProperty, GridHeightProperty);
    }

    public Viewport Viewport
    {
        get => GetValue(ViewportProperty);
        set => SetValue(ViewportProperty, value);
    }

    public bool ShowGrid
    {
        get => GetValue(ShowGridProperty);
        set => SetValue(ShowGridProperty, value);
    }

    public int GridWidth
    {
        get => GetValue(GridWidthProperty);
        set => SetValue(GridWidthProperty, value);
    }

    public int GridHeight
    {
        get => GetValue(GridHeightProperty);
        set => SetValue(GridHeightProperty, value);
    }

    public override void Render(DrawingContext context)
    {
        var lines = GridLines.Compute(Viewport, GridWidth, GridHeight,
                                      Bounds.Width, Bounds.Height, ShowGrid);
        if (lines.IsEmpty) return;

        // Clip the rules to the part of the grid that is actually on screen:
        // when the user pans a corner into view, the lines must stop at the
        // board edge instead of running across the whole empty background.
        var cell = Viewport.CellSize;
        var left = Math.Max(0, Viewport.OffsetX);
        var right = Math.Min(Bounds.Width, Viewport.OffsetX + GridWidth * cell);
        var top = Math.Max(0, Viewport.OffsetY);
        var bottom = Math.Min(Bounds.Height, Viewport.OffsetY + GridHeight * cell);
        if (right <= left || bottom <= top) return;

        var scaling = TopLevel.GetTopLevel(this)?.RenderScaling ?? 1.0;
        if (!double.IsFinite(scaling) || scaling <= 0) scaling = 1.0;

        // One device pixel wide, not one DIP: at 150% a 1-DIP pen is 1.5 device
        // pixels and every rule becomes a two-pixel blur.
        var pen = new Pen(RuleBrush, 1.0 / scaling);

        // One opacity group for all segments. Drawing translucent vertical and
        // horizontal rules separately would alpha-blend each intersection
        // twice, leaving a lattice of brighter dots at small cell sizes.
        using (context.PushOpacity(RuleOpacity))
        {
            foreach (var x in lines.Vertical)
            {
                var aligned = GridLines.SnapToDevicePixel(x, scaling);
                context.DrawLine(pen, new Point(aligned, top), new Point(aligned, bottom));
            }
            foreach (var y in lines.Horizontal)
            {
                var aligned = GridLines.SnapToDevicePixel(y, scaling);
                context.DrawLine(pen, new Point(left, aligned), new Point(right, aligned));
            }
        }
    }
}
