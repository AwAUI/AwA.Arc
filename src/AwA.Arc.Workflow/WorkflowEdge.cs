using System;
using System.Collections.Generic;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Workflow;

/// <summary>A directed connection between two nodes (and optional ports) in a <see cref="WorkflowGraph"/>.</summary>
public sealed class WorkflowEdge
{
    public WorkflowEdge()
    {
        Id = WorkflowParts.NextId("edge");
    }

    public WorkflowEdge(
        string sourceNodeId,
        string targetNodeId,
        string? sourcePortId = null,
        string? targetPortId = null,
        string? id = null,
        string? label = null)
    {
        Id = string.IsNullOrWhiteSpace(id) ? WorkflowParts.NextId("edge") : id;
        SourceNodeId = sourceNodeId ?? string.Empty;
        SourcePortId = sourcePortId;
        TargetNodeId = targetNodeId ?? string.Empty;
        TargetPortId = targetPortId;
        Label = label;
    }

    /// <summary>Unique identifier within the <see cref="WorkflowGraph"/>.</summary>
    public string Id { get; set; }

    /// <summary>Identifier of the upstream source <see cref="WorkflowNode"/>.</summary>
    public string SourceNodeId { get; set; } = string.Empty;

    /// <summary>Optional output port identifier on the source node.</summary>
    public string? SourcePortId { get; set; }

    /// <summary>Identifier of the downstream target <see cref="WorkflowNode"/>.</summary>
    public string TargetNodeId { get; set; } = string.Empty;

    /// <summary>Optional input port identifier on the target node.</summary>
    public string? TargetPortId { get; set; }

    /// <summary>Optional text label displayed near the midpoint of the edge.</summary>
    public string? Label { get; set; }

    /// <summary>Optional per-edge routing style override (when null, inherits <see cref="WorkflowCanvas.EdgeStyle"/>).</summary>
    public WorkflowEdgeStyle? Style { get; set; }

    /// <summary>When true, displays animated flow pulses along the edge.</summary>
    public bool IsAnimated { get; set; }

    /// <summary>Whether this edge is currently selected.</summary>
    public bool IsSelected { get; set; }

    /// <summary>Execution or validation state of this edge.</summary>
    public WorkflowNodeState State { get; set; } = WorkflowNodeState.Idle;

    public override string ToString()
        => $"{SourceNodeId}{(SourcePortId is null ? "" : ":" + SourcePortId)} -> {TargetNodeId}{(TargetPortId is null ? "" : ":" + TargetPortId)}";
}

/// <summary>Pure geometry helpers for routing, sampling, hit-testing, and drawing workflow edges.</summary>
internal static class WorkflowEdgeGeometry
{
    private const float MinBezierHandle = 40f;
    private const float OrthogonalStub = 24f;
    private const float OrthogonalCornerRadius = 8f;
    private const int BezierHitSamples = 20;

    internal static (float X, float Y) SideNormal(WorkflowPortSide side)
        => side switch
        {
            WorkflowPortSide.Left => (-1f, 0f),
            WorkflowPortSide.Right => (1f, 0f),
            WorkflowPortSide.Top => (0f, -1f),
            WorkflowPortSide.Bottom => (0f, 1f),
            _ => (1f, 0f),
        };

    internal static (Point C1, Point C2) ComputeBezierControls(
        Point start,
        WorkflowPortSide startSide,
        Point end,
        WorkflowPortSide endSide,
        float scale = 1f)
    {
        float dx = MathF.Abs(end.X - start.X);
        float dy = MathF.Abs(end.Y - start.Y);
        float span = MathF.Max(dx, dy);
        float handle = MathF.Max(MinBezierHandle * scale, span * 0.45f);
        handle = MathF.Min(handle, 260f * scale);

        var (sx, sy) = SideNormal(startSide);
        var (ex, ey) = SideNormal(endSide);

        var c1 = new Point(start.X + sx * handle, start.Y + sy * handle);
        var c2 = new Point(end.X + ex * handle, end.Y + ey * handle);
        return (c1, c2);
    }

    internal static List<Point> ComputeOrthogonalPoints(
        Point start,
        WorkflowPortSide startSide,
        Point end,
        WorkflowPortSide endSide,
        float scale = 1f)
    {
        float stub = OrthogonalStub * scale;
        var (sx, sy) = SideNormal(startSide);
        var (ex, ey) = SideNormal(endSide);

        var p1 = new Point(start.X + sx * stub, start.Y + sy * stub);
        var p2 = new Point(end.X + ex * stub, end.Y + ey * stub);

        var pts = new List<Point>(8) { start, p1 };
        bool startHoriz = startSide is WorkflowPortSide.Left or WorkflowPortSide.Right;
        bool endHoriz = endSide is WorkflowPortSide.Left or WorkflowPortSide.Right;

        if (startHoriz && endHoriz)
        {
            bool forward = (sx > 0 && p2.X >= p1.X) || (sx < 0 && p2.X <= p1.X);
            if (forward)
            {
                float midX = (p1.X + p2.X) * 0.5f;
                pts.Add(new Point(midX, p1.Y));
                pts.Add(new Point(midX, p2.Y));
            }
            else
            {
                float midY = (start.Y + end.Y) * 0.5f;
                if (MathF.Abs(start.Y - end.Y) < 40f * scale)
                {
                    midY = MathF.Min(start.Y, end.Y) - 48f * scale;
                }
                pts.Add(new Point(p1.X, midY));
                pts.Add(new Point(p2.X, midY));
            }
        }
        else if (!startHoriz && !endHoriz)
        {
            bool forward = (sy > 0 && p2.Y >= p1.Y) || (sy < 0 && p2.Y <= p1.Y);
            if (forward)
            {
                float midY = (p1.Y + p2.Y) * 0.5f;
                pts.Add(new Point(p1.X, midY));
                pts.Add(new Point(p2.X, midY));
            }
            else
            {
                float midX = (start.X + end.X) * 0.5f;
                if (MathF.Abs(start.X - end.X) < 40f * scale)
                {
                    midX = MathF.Min(start.X, end.X) - 48f * scale;
                }
                pts.Add(new Point(midX, p1.Y));
                pts.Add(new Point(midX, p2.Y));
            }
        }
        else if (startHoriz)
        {
            pts.Add(new Point(p2.X, p1.Y));
        }
        else
        {
            pts.Add(new Point(p1.X, p2.Y));
        }

        pts.Add(p2);
        pts.Add(end);
        return SimplifyCollinear(pts);
    }

    internal static VectorPath BuildPath(
        PathBuilder builder,
        Point start,
        WorkflowPortSide startSide,
        Point end,
        WorkflowPortSide endSide,
        WorkflowEdgeStyle style,
        float scale,
        out Point labelMidpoint,
        out (float Dx, float Dy) endTangent)
    {
        builder.Clear();
        if (style == WorkflowEdgeStyle.Straight)
        {
            builder.MoveTo(start).LineTo(end);
            labelMidpoint = new Point((start.X + end.X) * 0.5f, (start.Y + end.Y) * 0.5f);
            endTangent = Normalize(end.X - start.X, end.Y - start.Y);
            return builder.ToPath();
        }

        if (style == WorkflowEdgeStyle.Orthogonal)
        {
            var pts = ComputeOrthogonalPoints(start, startSide, end, endSide, scale);
            BuildRoundedPolyline(builder, pts, OrthogonalCornerRadius * scale);
            labelMidpoint = PolylinePointAt(pts, 0.5f, out _);
            var prev = pts.Count >= 2 ? pts[pts.Count - 2] : start;
            endTangent = Normalize(end.X - prev.X, end.Y - prev.Y);
            return builder.ToPath();
        }

        // Bezier
        var (c1, c2) = ComputeBezierControls(start, startSide, end, endSide, scale);
        builder.MoveTo(start).CubicTo(c1, c2, end);
        labelMidpoint = EvalCubic(start, c1, c2, end, 0.5f);
        // Tangent at t = 1 is 3*(end - c2); fall back to end - c1 or end - start if degenerate.
        float tx = end.X - c2.X;
        float ty = end.Y - c2.Y;
        if (tx * tx + ty * ty < 1e-4f)
        {
            tx = end.X - c1.X;
            ty = end.Y - c1.Y;
        }
        if (tx * tx + ty * ty < 1e-4f)
        {
            tx = end.X - start.X;
            ty = end.Y - start.Y;
        }
        endTangent = Normalize(tx, ty);
        return builder.ToPath();
    }

    internal static Point SampleAt(
        Point start,
        WorkflowPortSide startSide,
        Point end,
        WorkflowPortSide endSide,
        WorkflowEdgeStyle style,
        float scale,
        float t)
    {
        t = Math.Clamp(t, 0f, 1f);
        if (style == WorkflowEdgeStyle.Straight)
        {
            return new Point(start.X + (end.X - start.X) * t, start.Y + (end.Y - start.Y) * t);
        }
        if (style == WorkflowEdgeStyle.Orthogonal)
        {
            var pts = ComputeOrthogonalPoints(start, startSide, end, endSide, scale);
            return PolylinePointAt(pts, t, out _);
        }
        var (c1, c2) = ComputeBezierControls(start, startSide, end, endSide, scale);
        return EvalCubic(start, c1, c2, end, t);
    }

    internal static VectorPath BuildArrowhead(PathBuilder builder, Point tip, float dirX, float dirY, float length, float halfWidth)
    {
        builder.Clear();
        float backX = tip.X - dirX * length;
        float backY = tip.Y - dirY * length;
        float perpX = -dirY * halfWidth;
        float perpY = dirX * halfWidth;

        builder.MoveTo(tip)
            .LineTo(new Point(backX + perpX, backY + perpY))
            .LineTo(new Point(backX - perpX, backY - perpY))
            .Close();
        return builder.ToPath();
    }

    internal static float DistanceToEdge(
        Point queryWorld,
        Point startWorld,
        WorkflowPortSide startSide,
        Point endWorld,
        WorkflowPortSide endSide,
        WorkflowEdgeStyle style)
    {
        if (style == WorkflowEdgeStyle.Straight)
        {
            return SegmentDistance(queryWorld, startWorld, endWorld);
        }
        if (style == WorkflowEdgeStyle.Orthogonal)
        {
            var pts = ComputeOrthogonalPoints(startWorld, startSide, endWorld, endSide, 1f);
            float best = float.PositiveInfinity;
            for (int i = 1; i < pts.Count; i++)
            {
                best = MathF.Min(best, SegmentDistance(queryWorld, pts[i - 1], pts[i]));
            }
            return best;
        }

        var (c1, c2) = ComputeBezierControls(startWorld, startSide, endWorld, endSide, 1f);
        float minDist = float.PositiveInfinity;
        var prev = startWorld;
        for (int i = 1; i <= BezierHitSamples; i++)
        {
            var cur = EvalCubic(startWorld, c1, c2, endWorld, (float)i / BezierHitSamples);
            minDist = MathF.Min(minDist, SegmentDistance(queryWorld, prev, cur));
            prev = cur;
        }
        return minDist;
    }

    private static Point EvalCubic(Point p0, Point p1, Point p2, Point p3, float t)
    {
        float u = 1f - t;
        float uu = u * u;
        float tt = t * t;
        float x = uu * u * p0.X + 3f * uu * t * p1.X + 3f * u * tt * p2.X + tt * t * p3.X;
        float y = uu * u * p0.Y + 3f * uu * t * p1.Y + 3f * u * tt * p2.Y + tt * t * p3.Y;
        return new Point(x, y);
    }

    private static void BuildRoundedPolyline(PathBuilder builder, List<Point> pts, float radius)
    {
        if (pts.Count == 0) return;
        builder.MoveTo(pts[0]);
        if (pts.Count == 1) return;
        if (pts.Count == 2)
        {
            builder.LineTo(pts[1]);
            return;
        }

        for (int i = 1; i < pts.Count - 1; i++)
        {
            var prev = pts[i - 1];
            var cur = pts[i];
            var next = pts[i + 1];

            float d1 = Distance(prev, cur);
            float d2 = Distance(cur, next);
            float r = MathF.Min(radius, MathF.Min(d1, d2) * 0.45f);
            if (r < 0.5f)
            {
                builder.LineTo(cur);
                continue;
            }
            var (u1x, u1y) = Normalize(prev.X - cur.X, prev.Y - cur.Y);
            var (u2x, u2y) = Normalize(next.X - cur.X, next.Y - cur.Y);
            var cornerStart = new Point(cur.X + u1x * r, cur.Y + u1y * r);
            var cornerEnd = new Point(cur.X + u2x * r, cur.Y + u2y * r);
            builder.LineTo(cornerStart).QuadTo(cur, cornerEnd);
        }
        builder.LineTo(pts[pts.Count - 1]);
    }

    private static List<Point> SimplifyCollinear(List<Point> pts)
    {
        if (pts.Count <= 2) return pts;
        var clean = new List<Point>(pts.Count) { pts[0] };
        for (int i = 1; i < pts.Count; i++)
        {
            if (Distance(clean[clean.Count - 1], pts[i]) > 0.25f)
            {
                clean.Add(pts[i]);
            }
        }
        if (clean.Count <= 2) return clean;
        var result = new List<Point>(clean.Count) { clean[0] };
        for (int i = 1; i < clean.Count - 1; i++)
        {
            var a = result[result.Count - 1];
            var b = clean[i];
            var c = clean[i + 1];
            float cross = MathF.Abs((b.X - a.X) * (c.Y - b.Y) - (b.Y - a.Y) * (c.X - b.X));
            if (cross > 0.5f)
            {
                result.Add(b);
            }
        }
        result.Add(clean[clean.Count - 1]);
        return result;
    }

    private static Point PolylinePointAt(List<Point> pts, float t, out float totalLength)
    {
        totalLength = 0f;
        if (pts.Count == 0) return default;
        if (pts.Count == 1) return pts[0];
        for (int i = 1; i < pts.Count; i++)
        {
            totalLength += Distance(pts[i - 1], pts[i]);
        }
        if (totalLength <= 1e-4f) return pts[0];
        float target = totalLength * Math.Clamp(t, 0f, 1f);
        float acc = 0f;
        for (int i = 1; i < pts.Count; i++)
        {
            float seg = Distance(pts[i - 1], pts[i]);
            if (acc + seg >= target || i == pts.Count - 1)
            {
                float local = seg > 1e-4f ? Math.Clamp((target - acc) / seg, 0f, 1f) : 0f;
                return new Point(
                    pts[i - 1].X + (pts[i].X - pts[i - 1].X) * local,
                    pts[i - 1].Y + (pts[i].Y - pts[i - 1].Y) * local);
            }
            acc += seg;
        }
        return pts[pts.Count - 1];
    }

    private static float SegmentDistance(Point p, Point a, Point b)
    {
        float abx = b.X - a.X;
        float aby = b.Y - a.Y;
        float lenSq = abx * abx + aby * aby;
        float t = lenSq <= 1e-6f ? 0f : Math.Clamp(((p.X - a.X) * abx + (p.Y - a.Y) * aby) / lenSq, 0f, 1f);
        float px = a.X + abx * t;
        float py = a.Y + aby * t;
        float dx = p.X - px;
        float dy = p.Y - py;
        return MathF.Sqrt(dx * dx + dy * dy);
    }

    private static float Distance(Point a, Point b)
    {
        float dx = b.X - a.X;
        float dy = b.Y - a.Y;
        return MathF.Sqrt(dx * dx + dy * dy);
    }

    private static (float Dx, float Dy) Normalize(float x, float y)
    {
        float len = MathF.Sqrt(x * x + y * y);
        return len <= 1e-5f ? (1f, 0f) : (x / len, y / len);
    }
}
