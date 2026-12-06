using Hunter.Sim;

namespace Hunter.Tests;

public class Geometry2DTests
{
    [Fact]
    public void Boxes_touching_only_at_an_edge_do_not_overlap()
    {
        var box = new Aabb(10f, 20f, 30f, 40f);

        // Touching on right/left edges
        Assert.False(Geometry2D.BoxesOverlap(box, new Aabb(30f, 20f, 50f, 40f)));
        Assert.False(Geometry2D.BoxesOverlap(box, new Aabb(0f, 20f, 10f, 40f)));

        // Touching on bottom/top edges
        Assert.False(Geometry2D.BoxesOverlap(box, new Aabb(10f, 40f, 30f, 60f)));
        Assert.False(Geometry2D.BoxesOverlap(box, new Aabb(10f, 0f, 30f, 20f)));

        // Strictly overlapping
        Assert.True(Geometry2D.BoxesOverlap(box, new Aabb(29f, 39f, 50f, 60f)));
    }

    [Fact]
    public void Segment_overlapping_x_range_but_missing_y_range_does_not_hit_box()
    {
        var box = new Aabb(10f, 20f, 30f, 40f);
        var seg = new Segment(0f, 5f, 40f, 5f);

        Assert.False(Geometry2D.SegmentHitsBox(seg, box, out _));
    }

    [Fact]
    public void Segment_grazing_box_at_a_single_corner_or_endpoint_hits_box()
    {
        var box = new Aabb(10f, 10f, 20f, 20f);

        // Diagonal segment grazing corner (10, 10) at tEnter == tExit == 0.5
        var cornerGraze = new Segment(0f, 20f, 20f, 0f);
        Assert.True(Geometry2D.SegmentHitsBox(cornerGraze, box, out var tCorner));
        Assert.Equal(0.5f, tCorner, 0.001f);

        // Horizontal segment whose endpoint touches box.MinX at tEnter == tExit == 1
        var endpointTouch = new Segment(0f, 15f, 10f, 15f);
        Assert.True(Geometry2D.SegmentHitsBox(endpointTouch, box, out var tEnd));
        Assert.Equal(1f, tEnd, 0.001f);
    }

    [Fact]
    public void Axis_aligned_segment_respects_inclusive_box_boundaries()
    {
        var box = new Aabb(10f, 20f, 30f, 40f);

        // Parallel to Y axis (deltaX == 0)
        Assert.False(Geometry2D.SegmentHitsBox(new Segment(5f, 0f, 5f, 50f), box, out _));
        Assert.True(Geometry2D.SegmentHitsBox(new Segment(10f, 0f, 10f, 50f), box, out _));
        Assert.True(Geometry2D.SegmentHitsBox(new Segment(30f, 0f, 30f, 50f), box, out _));

        // Parallel to X axis (deltaY == 0)
        Assert.False(Geometry2D.SegmentHitsBox(new Segment(0f, 45f, 50f, 45f), box, out _));
        Assert.True(Geometry2D.SegmentHitsBox(new Segment(0f, 20f, 50f, 20f), box, out _));
        Assert.True(Geometry2D.SegmentHitsBox(new Segment(0f, 40f, 50f, 40f), box, out _));
    }

    [Fact]
    public void Segment_length_and_point_interpolation_match_euclidean_geometry()
    {
        var seg = new Segment(10f, 20f, 40f, 60f);
        Assert.Equal(50f, seg.Length, 0.001f);

        var (px, py) = seg.PointAt(0.25f);
        Assert.Equal(17.5f, px, 0.001f);
        Assert.Equal(30f, py, 0.001f);
    }

    [Fact]
    public void Segment_entering_box_from_right_and_at_delta_threshold_clips_accurately()
    {
        var box = new Aabb(10f, 10f, 30f, 30f);
        var fromRight = new Segment(35f, 15f, 25f, 15f);
        Assert.True(Geometry2D.SegmentHitsBox(fromRight, box, out var tFromRight));
        Assert.Equal(0.5f, tFromRight, 0.001f);

        // Delta == 1e-6f must still clip along the axis rather than being treated as zero-delta
        var tinyBox = new Aabb(0.5e-6f, 10f, 1f, 20f);
        var tinySeg = new Segment(0f, 15f, 1e-6f, 15f);
        Assert.True(Geometry2D.SegmentHitsBox(tinySeg, tinyBox, out var tTiny));
        Assert.Equal(0.5f, tTiny, 0.001f);
    }

    [Fact]
    public void Segment_hits_solid_tiles_at_eight_pixel_step_resolution_and_ignores_one_way()
    {
        var map = new TileMap(4, 2);
        map[1, 0] = Tile.OneWay;
        map[2, 0] = Tile.Solid;

        var seg = new Segment(1f, 30f, 161f, 30f);
        Assert.True(Geometry2D.SegmentHitsSolid(map, seg, out var hitX, out var hitY));
        Assert.Equal(121f, hitX, 0.01f);
        Assert.Equal(30f, hitY, 0.01f);
    }
}
