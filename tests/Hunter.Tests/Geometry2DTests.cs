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
}
