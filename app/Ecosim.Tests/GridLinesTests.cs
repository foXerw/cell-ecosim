using Ecosim.Core;

namespace Ecosim.Tests;

public class GridLinesTests
{
    [Fact]
    public void Nothing_is_drawn_below_the_readability_threshold()
    {
        var vp = new Viewport { CellSize = 5.999 };
        Assert.True(GridLines.Compute(vp, 100, 100, 600, 600, show: true).IsEmpty);

        // At exactly the threshold the lines earn their pixels: 6 px cells are
        // still readable with a 1 px rule between them.
        Assert.False(GridLines.Compute(vp with { CellSize = 6 }, 100, 100, 600, 600, show: true)
                             .IsEmpty);
    }

    [Fact]
    public void Lines_land_on_cell_boundaries_including_the_outer_edges()
    {
        var vp = new Viewport { CellSize = 10, OffsetX = 15, OffsetY = 25 };
        var lines = GridLines.Compute(vp, gridWidth: 4, gridHeight: 3,
                                      canvasWidth: 100, canvasHeight: 100, show: true);

        Assert.Equal(new[] { 15.0, 25.0, 35.0, 45.0, 55.0 }, lines.Vertical);
        Assert.Equal(new[] { 25.0, 35.0, 45.0, 55.0 }, lines.Horizontal);
    }

    [Fact]
    public void Panned_grid_only_emits_lines_inside_the_canvas()
    {
        var vp = new Viewport { CellSize = 10, OffsetX = -15, OffsetY = -15 };
        var lines = GridLines.Compute(vp, 10, 10, 100, 100, show: true);

        // Boundaries run from -15 to 85; the first five pixels of the grid are
        // outside the canvas, so the line at -15 and -5 must not be emitted.
        Assert.Equal(new[] { 5.0, 15.0, 25.0, 35.0, 45.0, 55.0, 65.0, 75.0, 85.0 },
                     lines.Vertical);
        Assert.Equal(lines.Vertical, lines.Horizontal);
    }

    [Fact]
    public void Offscreen_grid_emits_nothing()
    {
        var vp = new Viewport { CellSize = 10, OffsetX = 200, OffsetY = 200 };
        Assert.True(GridLines.Compute(vp, 10, 10, 100, 100, show: true).IsEmpty);
    }

    [Fact]
    public void Grid_entirely_left_or_above_the_canvas_emits_nothing()
    {
        // The board spans x = -200..-100, wholly left of the canvas. Clamping
        // the first index before comparing it with the last used to emit the
        // right edge at x = -100; the contract says no visible boundaries.
        var left = new Viewport { CellSize = 10, OffsetX = -200, OffsetY = 0 };
        Assert.True(GridLines.Compute(left, 10, 10, 100, 100, show: true).IsEmpty);

        var above = new Viewport { CellSize = 10, OffsetX = 0, OffsetY = -200 };
        Assert.True(GridLines.Compute(above, 10, 10, 100, 100, show: true).IsEmpty);
    }

    [Fact]
    public void Toggle_off_emits_nothing_even_when_zoomed_in()
    {
        var vp = new Viewport { CellSize = 20, OffsetX = 0, OffsetY = 0 };
        Assert.True(GridLines.Compute(vp, 10, 10, 100, 100, show: false).IsEmpty);
    }

    [Fact]
    public void Huge_grids_cost_lines_per_visible_cell_not_per_world_cell()
    {
        var vp = new Viewport { CellSize = 6, OffsetX = 0, OffsetY = 0 };
        var lines = GridLines.Compute(vp, 1_000_000, 1_000_000, 600, 600, show: true);

        // 600 / 6 = 100 cells across, plus the right/bottom edge. If this ever
        // starts iterating the grid instead of the canvas, the test host dies
        // before the assertion does.
        Assert.InRange(lines.Vertical.Count, 1, 102);
        Assert.InRange(lines.Horizontal.Count, 1, 102);
    }

    [Fact]
    public void Nonsense_dimensions_are_safe()
    {
        var vp = new Viewport { CellSize = 10 };
        Assert.True(GridLines.Compute(vp, 0, 10, 100, 100, show: true).IsEmpty);
        Assert.True(GridLines.Compute(vp, 10, 10, 0, 0, show: true).IsEmpty);
        Assert.True(GridLines.Compute(vp, -1, -1, 100, 100, show: true).IsEmpty);
    }

    [Fact]
    public void Non_finite_viewports_never_reach_the_drawing_layer()
    {
        // Bounds and viewport values come from layout and pointer maths; a NaN
        // or infinity here would turn into a DrawLine with a NaN coordinate,
        // which is a rendering crash rather than a bad-looking grid.
        var good = new Viewport { CellSize = 10, OffsetX = 0, OffsetY = 0 };
        Assert.True(GridLines.Compute(good with { CellSize = double.NaN },
                                      10, 10, 100, 100, show: true).IsEmpty);
        Assert.True(GridLines.Compute(good with { OffsetX = double.NaN },
                                      10, 10, 100, 100, show: true).IsEmpty);
        Assert.True(GridLines.Compute(good with { OffsetY = double.PositiveInfinity },
                                      10, 10, 100, 100, show: true).IsEmpty);
        Assert.True(GridLines.Compute(good, 10, 10, double.NaN, 100, show: true).IsEmpty);
        Assert.True(GridLines.Compute(good, 10, 10, 100, double.PositiveInfinity,
                                      show: true).IsEmpty);
    }

    [Fact]
    public void Fractional_cell_sizes_keep_the_same_boundary_rule()
    {
        var vp = new Viewport { CellSize = 6.5, OffsetX = 0.5, OffsetY = 1 };
        var lines = GridLines.Compute(vp, 3, 3, 100, 100, show: true);

        Assert.Equal(new[] { 0.5, 7.0, 13.5, 20.0 }, lines.Vertical);
        Assert.Equal(new[] { 1.0, 7.5, 14.0, 20.5 }, lines.Horizontal);
    }

    [Theory]
    [InlineData(50.0, 1.0, 50.5)]       // integer boundary -> pixel centre
    [InlineData(50.5, 1.0, 50.5)]       // already centred -> unchanged
    [InlineData(57.5, 1.0, 57.5)]       // odd half-DIP must stay put too
    [InlineData(50.0, 1.5, 50.333333)]  // 150%: device pixel 75 centre
    [InlineData(50.5, 1.5, 50.333333)]
    [InlineData(50.9, 1.5, 51.0)]
    [InlineData(50.5, 1.25, 50.8)]      // 125%: device pixel 63.5
    public void Device_pixel_snapping_uses_the_same_rule_at_every_scale(
        double value, double scale, double expected)
    {
        // Math.Round defaults to banker's rounding, so a boundary at n + 0.5
        // moved for odd n while the next one stayed put, making the rules
        // alternate between 6 and 8 px. Floor + half a device pixel does not.
        Assert.Equal(expected, GridLines.SnapToDevicePixel(value, scale), 6);
    }

    [Fact]
    public void Device_pixel_snapping_ignores_nonsense_scales()
    {
        Assert.Equal(12.5, GridLines.SnapToDevicePixel(12.5, 0));
        Assert.Equal(12.5, GridLines.SnapToDevicePixel(12.5, double.NaN));
        Assert.Equal(12.5, GridLines.SnapToDevicePixel(12.5, double.PositiveInfinity));
    }
}
