namespace Ecosim.Core;

/// <summary>Screen-space boundaries of the visible grid rules. Vertical lines
/// are x coordinates, horizontal lines are y coordinates.</summary>
public readonly record struct GridLineSet(IReadOnlyList<double> Vertical,
                                          IReadOnlyList<double> Horizontal)
{
    public static GridLineSet Empty { get; } =
        new(Array.Empty<double>(), Array.Empty<double>());

    public bool IsEmpty => Vertical.Count == 0 && Horizontal.Count == 0;
}

/// <summary>
/// Decides where grid rules go, independent of Avalonia so it can be tested.
/// The view draws the bitmap at one pixel per cell and stretches it to the
/// viewport; lines computed here use the same screen coordinates, so a rule
/// sits exactly on the boundary the brush maths uses.
/// </summary>
public static class GridLines
{
    /// <summary>Below this many screen pixels per cell a 1 px rule would eat
    /// more of the cell than it explains.</summary>
    public const double MinCellSize = 6.0;

    /// <summary>
    /// Snap a DIP coordinate to the centre of the device pixel it falls in,
    /// then convert back to DIPs. A 1-device-pixel rule drawn there is crisp at
    /// 100%, 125% and 150% display scaling instead of being smeared over two
    /// pixels. Floor, not Round: at a boundary exactly on n + 0.5 DIP, banker's
    /// rounding moves odd n but not even n, which would make cell widths
    /// alternate between 6 and 8 px.
    /// </summary>
    public static double SnapToDevicePixel(double value, double scaling)
    {
        if (!double.IsFinite(value) || !double.IsFinite(scaling) || scaling <= 0)
        {
            return value;
        }

        var scaled = value * scaling;
        return double.IsFinite(scaled) ? (Math.Floor(scaled) + 0.5) / scaling : value;
    }

    public static GridLineSet Compute(in Viewport viewport, int gridWidth, int gridHeight,
                                      double canvasWidth, double canvasHeight, bool show)
    {
        if (!show || !double.IsFinite(viewport.CellSize) ||
            !double.IsFinite(viewport.OffsetX) || !double.IsFinite(viewport.OffsetY) ||
            !double.IsFinite(canvasWidth) || !double.IsFinite(canvasHeight) ||
            viewport.CellSize < MinCellSize ||
            gridWidth <= 0 || gridHeight <= 0 ||
            canvasWidth <= 0 || canvasHeight <= 0)
        {
            return GridLineSet.Empty;
        }

        var vertical = VisibleBoundaries(viewport.OffsetX, viewport.CellSize,
                                         gridWidth, canvasWidth);
        var horizontal = VisibleBoundaries(viewport.OffsetY, viewport.CellSize,
                                           gridHeight, canvasHeight);

        // A rule needs a visible extent in both axes: vertical rules run along
        // the grid's visible height, horizontal rules along its visible width.
        // If either axis is wholly off-screen, neither orientation is visible.
        return vertical.Count == 0 || horizontal.Count == 0
            ? GridLineSet.Empty
            : new GridLineSet(vertical, horizontal);
    }

    /// <summary>
    /// Walks only the line indices that can land on screen. A 1,000,000-cell
    /// world costs the same as a 100-cell one: the loop is bounded by the
    /// canvas, never by the world size.
    /// </summary>
    private static IReadOnlyList<double> VisibleBoundaries(double offset, double cellSize,
                                                           int count, double canvas)
    {
        // Compare the unclamped indices first. If the board is wholly left of
        // or above the canvas, firstIndex > count; clamping it to count before
        // this comparison used to emit the board's far edge at a negative
        // coordinate even though no rule can be seen.
        var firstIndex = Math.Ceiling(-offset / cellSize);
        var lastIndex = Math.Floor((canvas - offset) / cellSize);
        if (!double.IsFinite(firstIndex) || !double.IsFinite(lastIndex) ||
            firstIndex > count || lastIndex < 0 || lastIndex < firstIndex)
        {
            return Array.Empty<double>();
        }

        var first = (int)Math.Max(0, firstIndex);
        var last = (int)Math.Min(count, lastIndex);
        var lines = new List<double>(last - first + 1);
        for (var i = first; i <= last; ++i)
        {
            lines.Add(offset + i * cellSize);
        }
        return lines;
    }
}
