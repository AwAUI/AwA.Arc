using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.AdvancedCharts;

/// <summary>Hierarchical node in an Arc <see cref="SunburstChart"/>: a leaf with a value, or a branch whose value is the sum of its children.</summary>
public sealed record SunburstNode(
    string Id,
    string Label,
    double Value,
    Color? Color = null,
    IReadOnlyList<SunburstNode>? Children = null)
{
    /// <summary>Creates a branch node whose value is computed as the sum of its <paramref name="children"/>.</summary>
    public SunburstNode(string id, string label, IReadOnlyList<SunburstNode>? children, Color? color = null)
        : this(id, label, 0.0, color, children)
    {
    }
}

/// <summary>What moved the centre of a <see cref="SunburstChart"/>.</summary>
public enum SunburstFocusChangeSource
{
    /// <summary><see cref="SunburstChart.FocusedId"/> was set from code or a binding.</summary>
    Code,

    /// <summary>A segment was clicked or tapped, or the keyboard moved through the rings.</summary>
    Segment,

    /// <summary>A breadcrumb was chosen.</summary>
    Breadcrumb,

    /// <summary>A legend row was chosen.</summary>
    Legend,

    /// <summary>The centre was clicked or tapped, or Escape or Backspace zoomed out.</summary>
    Center,
}

/// <summary>Arguments of <see cref="SunburstChart.FocusedIdChanged"/>.</summary>
public sealed class SunburstFocusedIdChangedEventArgs : EventArgs
{
    internal SunburstFocusedIdChangedEventArgs(string id, string previousId, SunburstNode node, SunburstFocusChangeSource changeSource)
    {
        Id = id;
        PreviousId = previousId;
        Node = node;
        ChangeSource = changeSource;
    }

    /// <summary>Id of the node now at the centre (the root's own id at the root).</summary>
    public string Id { get; }

    /// <summary>Id of the node that was at the centre.</summary>
    public string PreviousId { get; }

    /// <summary>The node now at the centre.</summary>
    public SunburstNode Node { get; }

    /// <summary>What moved the centre.</summary>
    public SunburstFocusChangeSource ChangeSource { get; }
}

/// <summary>How a segment's label sits in its arc.</summary>
public enum SunburstLabelFit
{
    /// <summary>Label does not fit cleanly; shown in tooltip instead.</summary>
    None,

    /// <summary>Label runs tangentially along the arc.</summary>
    Tangent,

    /// <summary>Label runs radially across the ring band.</summary>
    Radial,
}

/// <summary>A resolved node in the flattened depth-first <see cref="SunburstTree"/> with geometry and tint caches.</summary>
internal sealed class SunburstEntry
{
    public required string Id;
    public required string Label;
    public required SunburstNode Node;
    public required string[] Path;
    public SunburstEntry? Parent;
    public readonly List<SunburstEntry> Children = new();
    public int Index;
    public int Last;
    public int Depth;
    public int Height;
    public int Branch = -1;
    public double Value;

    /// <summary>Normalized turns of the full circle (0 to 1) when the root is at the centre.</summary>
    public double Start;
    public double End;

    /// <summary>OKLab tint weight of the branch hue blended into the surface.</summary>
    public double Tint;

    public Color Fill;
    public SunburstLabelFit Fit;

    // Cached VectorPath rebuilt only when sector parameters change
    public VectorPath? CachedPath;
    public (float Cx, float Cy, double Radius, double T0, double T1, double R0, double R1, double Gap, double Corner) PathKey;

    /// <summary>True when this node has at least one positive-value descendant and can be zoomed into.</summary>
    public bool IsBranch => Height > 0;

    /// <summary>O(1) ancestor test using DFS preorder entry/exit indices.</summary>
    public bool IsUnder(SunburstEntry ancestor) => Index >= ancestor.Index && Index <= ancestor.Last;

    public SunburstEntry? FirstVisibleChild()
    {
        for (int i = 0; i < Children.Count; i++)
        {
            if (Children[i].Value > 0.0)
            {
                return Children[i];
            }
        }
        return null;
    }
}

/// <summary>A flattened depth-first hierarchy resolved once per data change (1:1 port of TKCode.Arc's <c>SunburstTree</c>).</summary>
internal sealed class SunburstTree
{
    public const int MaxDepth = 64;

    private SunburstTree(SunburstEntry root, List<SunburstEntry> nodes, Dictionary<string, SunburstEntry> byId)
    {
        Root = root;
        Nodes = nodes;
        ById = byId;
    }

    public SunburstEntry Root { get; }
    public List<SunburstEntry> Nodes { get; }
    public Dictionary<string, SunburstEntry> ById { get; }

    public static SunburstTree Build(SunburstNode root)
    {
        var nodes = new List<SunburstEntry>();
        var byId = new Dictionary<string, SunburstEntry>(StringComparer.Ordinal);
        var entry = Visit(root, null, 0, 0, Array.Empty<string>(), nodes, byId)!;
        Place(entry, 0.0, 1.0);
        return new SunburstTree(entry, nodes, byId);
    }

    /// <summary>A node without an id gets one from its place in the tree; a repeated id is skipped, which also breaks cycles.</summary>
    private static SunburstEntry? Visit(
        SunburstNode node,
        SunburstEntry? parent,
        int depth,
        int position,
        string[] path,
        List<SunburstEntry> nodes,
        Dictionary<string, SunburstEntry> byId)
    {
        string id = string.IsNullOrEmpty(node.Id) ? $"{parent?.Id}/{position}" : node.Id;
        if (byId.ContainsKey(id))
        {
            return null;
        }

        string label = node.Label ?? string.Empty;
        string[] own;
        if (depth == 0)
        {
            own = path;
        }
        else
        {
            own = new string[path.Length + 1];
            Array.Copy(path, own, path.Length);
            own[path.Length] = label;
        }

        var entry = new SunburstEntry
        {
            Id = id,
            Label = label,
            Node = node,
            Path = own,
            Parent = parent,
            Depth = depth,
            Index = nodes.Count,
        };
        byId[id] = entry;
        nodes.Add(entry);

        if (depth < MaxDepth && node.Children is { Count: > 0 } children)
        {
            double sum = 0.0;
            int height = 0;
            for (int i = 0; i < children.Count; i++)
            {
                if (children[i] is not { } child
                    || Visit(child, entry, depth + 1, i, own, nodes, byId) is not { } resolved)
                {
                    continue;
                }
                entry.Children.Add(resolved);
                sum += resolved.Value;
                if (resolved.Value > 0.0)
                {
                    height = Math.Max(height, resolved.Height + 1);
                }
            }
            entry.Value = sum;
            entry.Height = height;
        }
        else
        {
            entry.Value = double.IsFinite(node.Value) ? Math.Max(0.0, node.Value) : 0.0;
        }

        entry.Last = nodes.Count - 1;
        return entry;
    }

    private static void Place(SunburstEntry node, double start, double end)
    {
        node.Start = start;
        node.End = end;
        double at = start;
        for (int i = 0; i < node.Children.Count; i++)
        {
            var child = node.Children[i];
            double sweep = node.Value > 0.0 ? (end - start) * child.Value / node.Value : 0.0;
            Place(child, at, at + sweep);
            at += sweep;
        }
    }
}

/// <summary>
/// 1:1 port of TKCode.Arc's <c>SunburstLayout</c>, <c>ChartGeometry.Sector</c>, OKLab parent-to-child
/// tint ramp, label-fit classifier, and rolling-digits number splitter.
/// </summary>
public static class SunburstLayout
{
    /// <summary>Five spring slots per node: start turn, end turn, inner radius fraction, outer radius fraction, opacity.</summary>
    public const int Slots = 5;

    public const double Tau = Math.PI * 2.0;
    private static readonly CultureInfo s_enUs = global::AwA.Arc.ArcCulture.Get("en-US");

    /// <summary>Rings on screen: requested depth, or fewer when the centre has fewer levels below it.</summary>
    internal static int Rings(SunburstEntry center, int depth)
        => Math.Max(1, Math.Min(Math.Max(1, depth), center.Height));

    /// <summary>
    /// Computes the 5-slot radial partition layout for every node in <paramref name="tree"/> around <paramref name="center"/>.
    /// Nodes inside the centre's arc spread to [0, 1] and siblings close against 0 or 1; levels leaving through
    /// the centre collapse onto <paramref name="hole"/> and deeper levels collapse onto 1.0.
    /// </summary>
    internal static void Compute(SunburstTree tree, SunburstEntry center, int depth, double hole, double[] output)
    {
        int rings = Rings(center, depth);
        double width = (1.0 - hole) / rings;
        double sweep = center.End - center.Start;
        var nodes = tree.Nodes;
        for (int i = 0; i < nodes.Count; i++)
        {
            var node = nodes[i];
            int at = i * Slots;
            output[at] = sweep > 0.0 ? Math.Clamp((node.Start - center.Start) / sweep, 0.0, 1.0) : 0.0;
            output[at + 1] = sweep > 0.0 ? Math.Clamp((node.End - center.Start) / sweep, 0.0, 1.0) : 0.0;
            int level = node.Depth - center.Depth;
            int ring = Math.Clamp(level, 0, rings + 1);
            output[at + 2] = ring == 0 ? hole : ring > rings ? 1.0 : hole + (ring - 1) * width;
            output[at + 3] = ring == 0 ? hole : ring > rings ? 1.0 : hole + ring * width;
            output[at + 4] = level >= 1 && level <= rings && node.IsUnder(center) && node.Value > 0.0 ? 1.0 : 0.0;
        }
    }

    /// <summary>Where a label of the given size fits: tangentially along the arc, radially across the ring, or nowhere.</summary>
    public static SunburstLabelFit Fit(double width, double height, double inner, double outer, double turns)
    {
        const double pad = 3.0;
        if (width <= 0.0 || height <= 0.0 || turns <= 0.0 || outer <= inner)
        {
            return SunburstLabelFit.None;
        }
        double middle = (inner + outer) * 0.5;
        double half = turns * Math.PI;
        double lowEdge = middle - height * 0.5;

        // Along the arc: straight text rectangle stays inside the curved ring band and between the sector's radial walls.
        double topMid = middle + height * 0.5;
        if (lowEdge >= inner + pad && lowEdge > 0.0
            && Math.Sqrt(topMid * topMid + width * width * 0.25) <= outer - pad
            && Math.Atan(width * 0.5 / lowEdge) <= half - pad / middle)
        {
            return SunburstLabelFit.Tangent;
        }

        // Across the ring: straight text stays inside the band and clears the narrow inner end of the sector.
        double near = middle - width * 0.5;
        bool inBand = near >= inner + pad && middle + width * 0.5 <= outer - pad;
        return inBand && (half >= Math.PI * 0.5 || near * Math.Tan(half) >= height * 0.5 + pad)
            ? SunburstLabelFit.Radial
            : SunburstLabelFit.None;
    }

    /// <summary>
    /// Splits a formatted value around its first number so only the digits roll.
    /// Returns false when there is no number that reads back to the same text.
    /// </summary>
    public static bool TryParseNumber(
        string text,
        out string prefix,
        out double value,
        out int decimals,
        out bool grouped,
        out string suffix)
    {
        prefix = suffix = string.Empty;
        value = 0.0;
        decimals = 0;
        grouped = false;
        if (string.IsNullOrEmpty(text))
        {
            return false;
        }

        int start = 0;
        while (start < text.Length && !char.IsAsciiDigit(text[start]))
        {
            start++;
        }
        if (start == text.Length)
        {
            return false;
        }

        int end = start;
        double whole = 0.0;
        int run = 0;
        bool groups = false;
        while (end < text.Length)
        {
            char c = text[end];
            if (char.IsAsciiDigit(c))
            {
                whole = whole * 10.0 + (c - '0');
                run++;
                end++;
            }
            else if (c == ',' && (groups ? run == 3 : run is >= 1 and <= 3) && IsThreeDigits(text, end + 1))
            {
                groups = true;
                run = 0;
                end++;
            }
            else
            {
                break;
            }
        }
        if (groups && run != 3)
        {
            return false;
        }

        int digitsEnd = end;
        if (end + 1 < text.Length && text[end] == '.' && char.IsAsciiDigit(text[end + 1]))
        {
            end++;
            double scale = 0.1;
            while (end < text.Length && char.IsAsciiDigit(text[end]))
            {
                whole += (text[end] - '0') * scale;
                scale /= 10.0;
                decimals++;
                end++;
            }
        }

        if ((text[start] == '0' && digitsEnd - start > 1) || end - start > 15)
        {
            return false;
        }

        prefix = text[..start];
        suffix = text[end..];
        value = decimals > 0 ? Math.Round(whole, decimals) : whole;
        grouped = groups;
        return true;
    }

    private static bool IsThreeDigits(string text, int at)
        => at + 2 < text.Length
           && char.IsAsciiDigit(text[at])
           && char.IsAsciiDigit(text[at + 1])
           && char.IsAsciiDigit(text[at + 2]);

    /// <summary>Half the width, in pixels, of a sector's outer edge once the parallel gap is cut.</summary>
    public static double SectorBreadth(double outer, double t0, double t1, double gap)
    {
        double turns = t1 - t0;
        if (turns >= 1.0 - 1e-6)
        {
            return double.PositiveInfinity;
        }
        return Math.Sin(Math.Min(turns * Math.PI, Math.PI * 0.5)) * outer
             - Math.Min(gap * 0.5, (1.0 - turns) * Tau * outer * 0.5);
    }

    /// <summary>
    /// Builds a rounded annular sector <see cref="VectorPath"/> matching TKCode.Arc's <c>ChartGeometry.Sector</c> 1:1.
    /// Turns <paramref name="t0"/> and <paramref name="t1"/> are in [0, 1] clockwise from 12 o'clock.
    /// Radial sides stay parallel at a constant pixel gap from inner to outer edge; thin sectors narrow cleanly to a wedge.
    /// </summary>
    public static VectorPath? BuildSectorPath(
        Point c,
        double outer,
        double inner,
        double t0,
        double t1,
        double gap,
        double corner)
    {
        double turns = t1 - t0;
        if (turns <= 1e-6 || outer <= 0.5 || outer - inner < 0.5)
        {
            return null;
        }

        var pb = new PathBuilder();
        if (turns >= 1.0 - 1e-6)
        {
            pb.FillRule = FillRule.EvenOdd;
            pb.AddCircle(c, (float)outer);
            if (inner > 0.5)
            {
                pb.AddCircle(c, (float)inner);
            }
            return pb.ToPath();
        }

        // Half the gap on each side; a lone segment closes its gap smoothly as the rest of the ring empties.
        double p = Math.Min(gap * 0.5, (1.0 - turns) * Tau * outer * 0.5);
        double a0 = t0 * Tau - Math.PI * 0.5;
        double a1 = t1 * Tau - Math.PI * 0.5;
        double half = (a1 - a0) * 0.5;
        double s = Math.Sin(Math.Min(half, Math.PI * 0.5));
        if (s * outer <= p + 1e-6)
        {
            return null;
        }

        Point Side(double t, double angle, int sign) => new(
            (float)(c.X + t * Math.Cos(angle) - sign * p * Math.Sin(angle)),
            (float)(c.Y + t * Math.Sin(angle) + sign * p * Math.Cos(angle)));

        Point At(double r, double angle) => new(
            (float)(c.X + r * Math.Cos(angle)),
            (float)(c.Y + r * Math.Sin(angle)));

        double band = Math.Max(0.0, (outer - inner) * 0.5);
        double ro = Math.Max(0.0, Math.Min(Math.Min(corner, band),
            s >= 0.9999 ? double.PositiveInfinity : (s * outer - p) / (1.0 + s)));
        double dO = outer > ro + 1e-6 ? Math.Asin(Math.Clamp((p + ro) / (outer - ro), -1.0, 1.0)) : 0.0;
        double tO = Math.Sqrt(Math.Max(0.0, (outer - ro) * (outer - ro) - (p + ro) * (p + ro)));

        pb.MoveTo(Side(tO, a0, 1));

        if (ro > 0.01)
        {
            var cStart = At(outer - ro, a0 + dO);
            AddFilletArc(pb, cStart, ro, Side(tO, a0, 1), At(outer, a0 + dO), clockwise: true);
        }

        double oArcStart = a0 + dO;
        double oArcSweep = Math.Max(0.0, (a1 - dO) - oArcStart);
        if (oArcSweep > 1e-6)
        {
            pb.AddArc(c, (float)outer, (float)outer, (float)oArcStart, (float)oArcSweep, connect: true);
        }
        else
        {
            pb.LineTo(At(outer, a1 - dO));
        }

        if (ro > 0.01)
        {
            var cEnd = At(outer - ro, a1 - dO);
            AddFilletArc(pb, cEnd, ro, At(outer, a1 - dO), Side(tO, a1, -1), clockwise: true);
        }

        if (inner > 0.5 && (s * inner > p + 1e-6 || s >= 0.9999))
        {
            double ri = Math.Max(0.0, Math.Min(Math.Min(corner, band),
                s >= 0.9999 ? double.PositiveInfinity : (s * inner - p) / (1.0 - s)));
            double dI = Math.Asin(Math.Clamp((p + ri) / (inner + ri), -1.0, 1.0));
            double tI = Math.Sqrt(Math.Max(0.0, (inner + ri) * (inner + ri) - (p + ri) * (p + ri)));

            pb.LineTo(Side(tI, a1, -1));

            if (ri > 0.01)
            {
                var cEndI = At(inner + ri, a1 - dI);
                AddFilletArc(pb, cEndI, ri, Side(tI, a1, -1), At(inner, a1 - dI), clockwise: true);
            }

            double iArcStart = a1 - dI;
            double iArcSweep = Math.Max(0.0, iArcStart - (a0 + dI));
            if (iArcSweep > 1e-6)
            {
                pb.AddArc(c, (float)inner, (float)inner, (float)iArcStart, (float)(-iArcSweep), connect: true);
            }
            else
            {
                pb.LineTo(At(inner, a0 + dI));
            }

            if (ri > 0.01)
            {
                var cStartI = At(inner + ri, a0 + dI);
                AddFilletArc(pb, cStartI, ri, At(inner, a0 + dI), Side(tI, a0, 1), clockwise: true);
            }
        }
        else
        {
            pb.LineTo(At(p / Math.Max(s, 1e-6), (a0 + a1) * 0.5));
        }

        pb.Close();
        return pb.ToPath();
    }

    private static void AddFilletArc(PathBuilder pb, Point filletCenter, double radius, Point from, Point to, bool clockwise)
    {
        double aStart = Math.Atan2(from.Y - filletCenter.Y, from.X - filletCenter.X);
        double aEnd = Math.Atan2(to.Y - filletCenter.Y, to.X - filletCenter.X);
        double sweep = aEnd - aStart;
        if (clockwise)
        {
            while (sweep < 0.0) sweep += Tau;
            while (sweep >= Tau) sweep -= Tau;
        }
        else
        {
            while (sweep > 0.0) sweep -= Tau;
            while (sweep <= -Tau) sweep += Tau;
        }

        if (Math.Abs(sweep) > 1e-5 && Math.Abs(sweep) < Math.PI + 0.2)
        {
            pb.AddArc(filletCenter, (float)radius, (float)radius, (float)aStart, (float)sweep, connect: true);
        }
        else
        {
            pb.LineTo(to);
        }
    }

    /// <summary>
    /// Assigns OKLab parent-to-child tints matching TKCode.Arc's <c>SunburstStage.Tint</c>:
    /// top-level branches 0..3 take <c>Series1..4</c> at 0.60 mixed into <c>Surface</c>; 5th+ branches stay neutral
    /// (<c>Foreground</c> at <c>tint * 0.45</c>); each deeper level multiplies tint by 0.76 with a sibling step of ±0.07.
    /// </summary>
    internal static void ApplyTints(SunburstTree tree, ArcDesignTokens tokens)
    {
        var root = tree.Root;
        for (int i = 0; i < root.Children.Count; i++)
        {
            TintBranch(root.Children[i], i, 0.60, root.Children[i].Node.Color, tokens);
        }
    }

    private static void TintBranch(SunburstEntry node, int branch, double tint, Color? branchColorOverride, ArcDesignTokens tokens)
    {
        node.Branch = branch;
        node.Tint = tint;

        Color? explicitColor = node.Node.Color ?? branchColorOverride;
        if (explicitColor.HasValue)
        {
            // Explicit node color still steps cleanly along the OKLab tint ramp for descendants unless overridden
            node.Fill = node.Node.Color.HasValue && node.Depth == 1
                ? Oklch.MixOklab(tokens.Surface, node.Node.Color.Value, Math.Clamp(tint, 0.0, 1.0))
                : node.Node.Color.HasValue
                    ? node.Node.Color.Value
                    : Oklch.MixOklab(tokens.Surface, explicitColor.Value, Math.Clamp(tint, 0.0, 1.0));
        }
        else
        {
            node.Fill = branch < 4
                ? Oklch.MixOklab(tokens.Surface, SeriesColor(tokens, branch), Math.Clamp(tint, 0.0, 1.0))
                : Oklch.MixOklab(tokens.Surface, tokens.Foreground, Math.Clamp(tint * 0.45, 0.0, 1.0));
        }

        int count = node.Children.Count;
        for (int i = 0; i < count; i++)
        {
            double step = count > 1 ? (0.5 - (double)i / (count - 1)) * 0.14 : 0.0;
            TintBranch(node.Children[i], branch, Math.Clamp(tint * 0.76 + step, 0.10, 0.62), explicitColor, tokens);
        }
    }

    internal static Color SeriesColor(ArcDesignTokens tokens, int index) => Math.Clamp(index, 0, 3) switch
    {
        0 => tokens.Series1,
        1 => tokens.Series2,
        2 => tokens.Series3,
        _ => tokens.Series4,
    };

    /// <summary>Arc's default number format: en-US grouping, at most one fraction digit.</summary>
    public static string Grouped(double value) => value.ToString("#,0.#", s_enUs);

    /// <summary>Percentage with at most <paramref name="maxDigits"/> fraction digits.</summary>
    public static string Percent(double fraction, int maxDigits = 1)
        => (fraction * 100.0).ToString(maxDigits > 0 ? "#,0." + new string('#', maxDigits) : "#,0", s_enUs) + "%";

    /// <summary>Fixed one-decimal legend share so right-aligned column figures stay aligned.</summary>
    public static string LegendShare(double share)
        => (share * 100.0).ToString("0.0", CultureInfo.InvariantCulture) + "%";

    internal static double ShareOf(SunburstEntry node, SunburstEntry of)
        => of.Value > 0.0 ? node.Value / of.Value : 0.0;
}
