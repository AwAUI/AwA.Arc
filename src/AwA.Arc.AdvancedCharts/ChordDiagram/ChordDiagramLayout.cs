using System;
using System.Collections.Generic;
using System.Text;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.AdvancedCharts;

/// <summary>One group arranged around the outer ring of a <see cref="ChordDiagram"/>.</summary>
public sealed record ChordGroup(string Id, string Label, string? Category = null, Color? Color = null);

/// <summary>Named category grouping multiple <see cref="ChordGroup"/> arcs under one shared series hue.</summary>
public sealed record ChordCategory(string Id, string Label, Color? Color = null);

/// <summary>What changed the isolated group of a <see cref="ChordDiagram"/>.</summary>
public enum ChordActiveGroupChangeSource
{
    /// <summary><see cref="ChordDiagram.ActiveGroupId"/> was set from code or a binding.</summary>
    Code,

    /// <summary>An outer ring arc was clicked or tapped.</summary>
    Arc,

    /// <summary>A chord ribbon was clicked or tapped.</summary>
    Ribbon,

    /// <summary>A legend row was clicked, tapped, or invoked.</summary>
    Legend,

    /// <summary>The keyboard locked or released isolation.</summary>
    Keyboard,
}

/// <summary>Coloring mode for bilateral chord ribbons.</summary>
public enum ChordRibbonColorMode
{
    /// <summary>Official Arc default: each ribbon takes the hue of its dominant sender.</summary>
    Dominant,

    /// <summary>Smooth linear gradient interpolating between source and target group hues.</summary>
    Gradient,
}

/// <summary>Arguments of <see cref="ChordDiagram.ActiveGroupChanged"/>.</summary>
public sealed class ChordActiveGroupChangedEventArgs : EventArgs
{
    public ChordActiveGroupChangedEventArgs(
        string? groupId,
        string? previousGroupId,
        ChordGroup? group,
        ChordActiveGroupChangeSource changeSource)
    {
        GroupId = groupId;
        PreviousGroupId = previousGroupId;
        Group = group;
        ChangeSource = changeSource;
    }

    /// <summary>Id of the isolated group, or null when isolation was cleared.</summary>
    public string? GroupId { get; }

    /// <summary>Id of the previously isolated group, or null.</summary>
    public string? PreviousGroupId { get; }

    /// <summary>The isolated group, or null when isolation was cleared or the id does not match a group.</summary>
    public ChordGroup? Group { get; }

    /// <summary>What changed the isolated group.</summary>
    public ChordActiveGroupChangeSource ChangeSource { get; }
}

/// <summary>Resolved outer arc group in a <see cref="ChordLayoutModel"/>.</summary>
public sealed class ChordModelGroup
{
    public required int Index { get; init; }
    public required string Id { get; init; }
    public required string Label { get; init; }
    public required ChordGroup Source { get; init; }
    public string? CategoryId { get; init; }
    public int CategoryIndex { get; init; } = -1;

    /// <summary>Total outbound flow (row sum of the matrix, excluding the diagonal).</summary>
    public double Sent { get; init; }

    /// <summary>Total inbound flow (column sum of the matrix, excluding the diagonal).</summary>
    public double Received { get; init; }

    /// <summary>Share of all flows that leave this group (0 to 1).</summary>
    public double SentShare { get; init; }

    /// <summary>Share of all flows that arrive at this group (0 to 1).</summary>
    public double ReceivedShare { get; init; }

    /// <summary>Start angle in clockwise radians from 12 o'clock.</summary>
    public double StartAngle { get; init; }

    /// <summary>End angle in clockwise radians from 12 o'clock.</summary>
    public double EndAngle { get; init; }

    /// <summary>Midpoint angle in clockwise radians from 12 o'clock.</summary>
    public double MidAngle => (StartAngle + EndAngle) * 0.5;

    /// <summary>Angular width of the arc in radians.</summary>
    public double SweepAngle => Math.Max(0.0, EndAngle - StartAngle);

    /// <summary>Connected ribbon indices ordered largest total flow first, then outbound descending, then partner index.</summary>
    public int[] RibbonIndices { get; init; } = [];
}

/// <summary>One bilateral chord ribbon connecting an unordered pair of groups (<c>GroupA &lt; GroupB</c>).</summary>
public sealed class ChordModelRibbon
{
    public required int Index { get; init; }

    /// <summary>Order-independent canonical pair key for matching across datasets.</summary>
    public string Key { get; init; } = string.Empty;

    public required int GroupA { get; init; }
    public required int GroupB { get; init; }
    public string GroupAId { get; init; } = string.Empty;
    public string GroupBId { get; init; } = string.Empty;

    /// <summary>Directed flow from <see cref="GroupA"/> to <see cref="GroupB"/>.</summary>
    public required double ValueAB { get; init; }

    /// <summary>Directed flow from <see cref="GroupB"/> to <see cref="GroupA"/>.</summary>
    public required double ValueBA { get; init; }

    /// <summary>Combined bidirectional flow carried by this ribbon.</summary>
    public double Total => ValueAB + ValueBA;

    /// <summary>Index of the group sending the larger share (ties favor <see cref="GroupA"/>).</summary>
    public int DominantGroup => ValueAB >= ValueBA ? GroupA : GroupB;

    /// <summary>Sub-arc start on <see cref="GroupA"/> in clockwise radians from 12 o'clock.</summary>
    public required double SourceStartAngle { get; init; }

    /// <summary>Sub-arc end on <see cref="GroupA"/> in clockwise radians from 12 o'clock.</summary>
    public required double SourceEndAngle { get; init; }

    /// <summary>Sub-arc start on <see cref="GroupB"/> in clockwise radians from 12 o'clock.</summary>
    public required double TargetStartAngle { get; init; }

    /// <summary>Sub-arc end on <see cref="GroupB"/> in clockwise radians from 12 o'clock.</summary>
    public required double TargetEndAngle { get; init; }

    public bool Connects(int groupIndex) => GroupA == groupIndex || GroupB == groupIndex;

    public int Other(int groupIndex) => GroupA == groupIndex ? GroupB : GroupA;

    public double OutboundFrom(int groupIndex) => GroupA == groupIndex ? ValueAB : ValueBA;

    public double InboundTo(int groupIndex) => GroupA == groupIndex ? ValueBA : ValueAB;
}

/// <summary>
/// Pure, deterministic bilateral chord matrix layout matching TKCode.Arc's <c>ChordLayoutModel</c> 1:1:
/// outbound-proportional outer arc spans with angular padding, reverse-cyclic non-crossing sub-arc sorting,
/// stable canonical pair keys for spring morphing across datasets, rounded annular sector geometry,
/// quadratic Bézier ribbons through the ring center, and zero-allocation point-in-ribbon hit testing.
/// </summary>
public sealed class ChordLayoutModel
{
    public const double Tau = Math.PI * 2.0;
    internal const int ArcSlots = 3;
    internal const int RibbonSlots = 5;

    private ChordLayoutModel(
        IReadOnlyList<ChordModelGroup> groups,
        IReadOnlyList<ChordCategory> categories,
        IReadOnlyList<ChordModelRibbon> ribbons,
        Dictionary<string, int> groupById,
        Dictionary<string, int> ribbonByKey,
        double total,
        bool hasCategories,
        double[,] flows)
    {
        Groups = groups;
        Categories = categories;
        Ribbons = ribbons;
        GroupById = groupById;
        RibbonByKey = ribbonByKey;
        Total = total;
        HasCategories = hasCategories;
        Flows = flows;
    }

    public IReadOnlyList<ChordModelGroup> Groups { get; }
    public IReadOnlyList<ChordCategory> Categories { get; }
    public IReadOnlyList<ChordModelRibbon> Ribbons { get; }
    internal Dictionary<string, int> GroupById { get; }
    internal Dictionary<string, int> RibbonByKey { get; }
    public double Total { get; }
    public bool HasCategories { get; }
    internal double[,] Flows { get; }
    public bool IsEmpty => Ribbons.Count == 0 || Total <= 0.0;

    public static string CanonicalKey(string idA, string idB)
        => string.CompareOrdinal(idA, idB) <= 0 ? idA + "\u0001" + idB : idB + "\u0001" + idA;

    /// <summary>Builds a complete chord layout from groups, a directed flow matrix, optional categories, and pad angle.</summary>
    public static ChordLayoutModel Build(
        IReadOnlyList<ChordGroup>? groups,
        IReadOnlyList<IReadOnlyList<double>>? matrix,
        IReadOnlyList<ChordCategory>? categories = null,
        double padAngle = 0.04)
    {
        var rawGroups = new List<ChordGroup>();
        var groupById = new Dictionary<string, int>(StringComparer.Ordinal);
        if (groups is not null)
        {
            for (int i = 0; i < groups.Count; i++)
            {
                var group = groups[i];
                if (group is null || string.IsNullOrEmpty(group.Id) || groupById.ContainsKey(group.Id))
                {
                    continue;
                }
                groupById[group.Id] = rawGroups.Count;
                rawGroups.Add(group);
            }
        }

        var resolvedCategories = new List<ChordCategory>();
        var categoryById = new Dictionary<string, int>(StringComparer.Ordinal);
        if (categories is not null)
        {
            for (int i = 0; i < categories.Count; i++)
            {
                var category = categories[i];
                if (category is null || string.IsNullOrEmpty(category.Id) || categoryById.ContainsKey(category.Id))
                {
                    continue;
                }
                categoryById[category.Id] = resolvedCategories.Count;
                resolvedCategories.Add(new ChordCategory(
                    category.Id,
                    string.IsNullOrEmpty(category.Label) ? category.Id : category.Label,
                    category.Color));
            }
        }

        bool hasCategories = resolvedCategories.Count > 0;
        for (int i = 0; i < rawGroups.Count; i++)
        {
            string? catId = rawGroups[i].Category;
            if (string.IsNullOrEmpty(catId))
            {
                continue;
            }
            hasCategories = true;
            if (!categoryById.ContainsKey(catId))
            {
                categoryById[catId] = resolvedCategories.Count;
                resolvedCategories.Add(new ChordCategory(catId, catId));
            }
        }

        int n = rawGroups.Count;
        var flows = new double[n, n];
        var sent = new double[n];
        var received = new double[n];
        double total = 0.0;

        if (n > 0 && matrix is not null)
        {
            int rowLimit = Math.Min(n, matrix.Count);
            for (int i = 0; i < rowLimit; i++)
            {
                var row = matrix[i];
                if (row is null)
                {
                    continue;
                }
                int colLimit = Math.Min(n, row.Count);
                for (int j = 0; j < colLimit; j++)
                {
                    if (i == j)
                    {
                        continue;
                    }
                    double value = row[j];
                    if (double.IsFinite(value) && value > 0.0)
                    {
                        flows[i, j] = value;
                        sent[i] += value;
                        received[j] += value;
                        total += value;
                    }
                }
            }
        }

        if (n == 0 || total <= 0.0)
        {
            var emptyGroups = new ChordModelGroup[n];
            for (int i = 0; i < n; i++)
            {
                var g = rawGroups[i];
                int catIndex = !string.IsNullOrEmpty(g.Category) && categoryById.TryGetValue(g.Category, out int ci) ? ci : -1;
                emptyGroups[i] = new ChordModelGroup
                {
                    Index = i,
                    Id = g.Id,
                    Label = string.IsNullOrEmpty(g.Label) ? g.Id : g.Label,
                    Source = g,
                    CategoryId = g.Category,
                    CategoryIndex = catIndex,
                };
            }
            return new ChordLayoutModel(
                emptyGroups,
                resolvedCategories,
                Array.Empty<ChordModelRibbon>(),
                groupById,
                new Dictionary<string, int>(StringComparer.Ordinal),
                0.0,
                hasCategories,
                flows);
        }

        int activeCount = 0;
        for (int i = 0; i < n; i++)
        {
            if (sent[i] > 0.0 || received[i] > 0.0)
            {
                activeCount++;
            }
        }

        double effectivePad = activeCount <= 1
            ? 0.0
            : Math.Min(Math.Max(0.0, double.IsFinite(padAngle) ? padAngle : 0.0), Tau * 0.35 / activeCount);
        double availableAngle = Tau - effectivePad * activeCount;
        double scale = availableAngle / total;

        var startAngle = new double[n];
        var endAngle = new double[n];
        double cursor = effectivePad * 0.5;
        for (int i = 0; i < n; i++)
        {
            if (sent[i] <= 0.0 && received[i] <= 0.0)
            {
                startAngle[i] = cursor;
                endAngle[i] = cursor;
                continue;
            }
            startAngle[i] = cursor;
            endAngle[i] = cursor + sent[i] * scale;
            cursor = endAngle[i] + effectivePad;
        }

        // Order each group's outbound sub-arcs in reverse-cyclic order so ribbons sharing a group never cross.
        var subStart = new double[n, n];
        var subEnd = new double[n, n];
        for (int i = 0; i < n; i++)
        {
            double subCursor = startAngle[i];
            for (int step = 1; step < n; step++)
            {
                int j = (i - step + n) % n;
                double span = flows[i, j] * scale;
                subStart[i, j] = subCursor;
                subEnd[i, j] = subCursor + span;
                subCursor += span;
            }
        }

        var ribbons = new List<ChordModelRibbon>();
        var ribbonByKey = new Dictionary<string, int>(StringComparer.Ordinal);
        var perGroupRibbons = new List<int>[n];
        for (int i = 0; i < n; i++)
        {
            perGroupRibbons[i] = new List<int>();
        }

        for (int a = 0; a < n; a++)
        {
            for (int b = a + 1; b < n; b++)
            {
                double ab = flows[a, b];
                double ba = flows[b, a];
                if (ab <= 0.0 && ba <= 0.0)
                {
                    continue;
                }
                int index = ribbons.Count;
                string idA = rawGroups[a].Id;
                string idB = rawGroups[b].Id;
                string key = CanonicalKey(idA, idB);
                var ribbon = new ChordModelRibbon
                {
                    Index = index,
                    Key = key,
                    GroupA = a,
                    GroupB = b,
                    GroupAId = idA,
                    GroupBId = idB,
                    ValueAB = ab,
                    ValueBA = ba,
                    SourceStartAngle = subStart[a, b],
                    SourceEndAngle = subEnd[a, b],
                    TargetStartAngle = subStart[b, a],
                    TargetEndAngle = subEnd[b, a],
                };
                ribbons.Add(ribbon);
                ribbonByKey[key] = index;
                perGroupRibbons[a].Add(index);
                perGroupRibbons[b].Add(index);
            }
        }

        var resolvedGroups = new ChordModelGroup[n];
        for (int i = 0; i < n; i++)
        {
            var g = rawGroups[i];
            int catIndex = !string.IsNullOrEmpty(g.Category) && categoryById.TryGetValue(g.Category, out int ci) ? ci : -1;
            int groupIdx = i;
            perGroupRibbons[i].Sort((left, right) =>
            {
                var rl = ribbons[left];
                var rr = ribbons[right];
                int cmp = rr.Total.CompareTo(rl.Total);
                if (cmp != 0) return cmp;
                cmp = rr.OutboundFrom(groupIdx).CompareTo(rl.OutboundFrom(groupIdx));
                if (cmp != 0) return cmp;
                return rl.Other(groupIdx).CompareTo(rr.Other(groupIdx));
            });

            resolvedGroups[i] = new ChordModelGroup
            {
                Index = i,
                Id = g.Id,
                Label = string.IsNullOrEmpty(g.Label) ? g.Id : g.Label,
                Source = g,
                CategoryId = g.Category,
                CategoryIndex = catIndex,
                Sent = sent[i],
                Received = received[i],
                SentShare = sent[i] / total,
                ReceivedShare = received[i] / total,
                StartAngle = startAngle[i],
                EndAngle = endAngle[i],
                RibbonIndices = perGroupRibbons[i].ToArray(),
            };
        }

        return new ChordLayoutModel(
            resolvedGroups,
            resolvedCategories,
            ribbons,
            groupById,
            ribbonByKey,
            total,
            hasCategories,
            flows);
    }

    // ---- geometry helpers --------------------------------------------------------------------------------------

    /// <summary>Converts a clockwise angle from 12 o'clock and radius into Cartesian coordinates.</summary>
    public static Point Polar(Point center, double radius, double angle)
        => new((float)(center.X + radius * Math.Sin(angle)), (float)(center.Y - radius * Math.Cos(angle)));

    /// <summary>Evaluates a quadratic Bézier curve at parameter <paramref name="t"/> in [0, 1].</summary>
    public static Point EvalQuad(Point p0, Point p1, Point p2, double t)
    {
        double u = 1.0 - t;
        return new Point(
            (float)(u * u * p0.X + 2.0 * u * t * p1.X + t * t * p2.X),
            (float)(u * u * p0.Y + 2.0 * u * t * p1.Y + t * t * p2.Y));
    }

    /// <summary>Visual center of a chord ribbon along its centerline quadratic Bézier.</summary>
    public static Point RibbonMidpoint(Point center, double radius, double sa0, double sa1, double ta0, double ta1)
        => EvalQuad(Polar(center, radius, (sa0 + sa1) * 0.5), center, Polar(center, radius, (ta0 + ta1) * 0.5), 0.5);

    /// <summary>Whether a tangential label of <paramref name="textWidth"/> fits comfortably along an arc of <paramref name="sweepAngle"/> radians.</summary>
    public static bool DoesLabelFit(double textWidth, double sweepAngle, double labelRadius)
    {
        if (textWidth <= 0.0 || sweepAngle < 0.12 || labelRadius <= 0.0)
        {
            return false;
        }
        return sweepAngle * labelRadius >= textWidth + 6.0;
    }

    /// <summary>
    /// Builds a rounded annular sector <see cref="VectorPath"/> matching TKCode.Arc's <c>ChartGeometry.Sector</c> 1:1.
    /// Angles <paramref name="startAngle"/> and <paramref name="endAngle"/> are clockwise radians from 12 o'clock.
    /// </summary>
    public static VectorPath? BuildSectorPath(
        Point center,
        double outerRadius,
        double innerRadius,
        double startAngle,
        double endAngle,
        double cornerRadius,
        double gap = 0.0)
    {
        double sweep = endAngle - startAngle;
        double turns = sweep / Tau;
        if (turns <= 1e-6 || outerRadius <= 0.5)
        {
            return null;
        }

        var pb = new PathBuilder();
        if (turns >= 1.0 - 1e-6)
        {
            pb.FillRule = FillRule.EvenOdd;
            pb.AddCircle(center, (float)outerRadius);
            if (innerRadius > 0.5)
            {
                pb.AddCircle(center, (float)innerRadius);
            }
            return pb.ToPath();
        }

        double p = Math.Min(gap * 0.5, (1.0 - turns) * Tau * outerRadius * 0.5);
        double a0 = startAngle - Math.PI * 0.5;
        double a1 = endAngle - Math.PI * 0.5;
        double half = (a1 - a0) * 0.5;
        double s = Math.Sin(Math.Min(half, Math.PI * 0.5));
        if (s * outerRadius <= p + 1e-6)
        {
            return null;
        }

        Point Side(double t, double angle, int sign) => new(
            (float)(center.X + t * Math.Cos(angle) - sign * p * Math.Sin(angle)),
            (float)(center.Y + t * Math.Sin(angle) + sign * p * Math.Cos(angle)));

        Point At(double r, double angle) => new(
            (float)(center.X + r * Math.Cos(angle)),
            (float)(center.Y + r * Math.Sin(angle)));

        double band = Math.Max(0.0, (outerRadius - innerRadius) * 0.5);
        double ro = Math.Max(0.0, Math.Min(Math.Min(cornerRadius, band),
            s >= 0.9999 ? double.PositiveInfinity : (s * outerRadius - p) / (1.0 + s)));
        double dO = outerRadius > ro + 1e-6 ? Math.Asin(Math.Clamp((p + ro) / (outerRadius - ro), -1.0, 1.0)) : 0.0;
        double tO = Math.Sqrt(Math.Max(0.0, (outerRadius - ro) * (outerRadius - ro) - (p + ro) * (p + ro)));

        pb.MoveTo(Side(tO, a0, 1));

        // Outer start fillet
        if (ro > 0.01)
        {
            var cStart = At(outerRadius - ro, a0 + dO);
            var pLine = Side(tO, a0, 1);
            var pArc = At(outerRadius, a0 + dO);
            AddFilletArc(pb, cStart, ro, pLine, pArc, clockwise: true);
        }

        // Main outer arc
        double oArcStart = a0 + dO;
        double oArcSweep = Math.Max(0.0, (a1 - dO) - oArcStart);
        if (oArcSweep > 1e-6)
        {
            pb.AddArc(center, (float)outerRadius, (float)outerRadius, (float)oArcStart, (float)oArcSweep, connect: true);
        }
        else
        {
            pb.LineTo(At(outerRadius, a1 - dO));
        }

        // Outer end fillet
        if (ro > 0.01)
        {
            var cEnd = At(outerRadius - ro, a1 - dO);
            var pArc = At(outerRadius, a1 - dO);
            var pLine = Side(tO, a1, -1);
            AddFilletArc(pb, cEnd, ro, pArc, pLine, clockwise: true);
        }

        if (innerRadius > 0.5 && (s * innerRadius > p + 1e-6 || s >= 0.9999))
        {
            double ri = Math.Max(0.0, Math.Min(Math.Min(cornerRadius, band),
                s >= 0.9999 ? double.PositiveInfinity : (s * innerRadius - p) / (1.0 - s)));
            double dI = Math.Asin(Math.Clamp((p + ri) / (innerRadius + ri), -1.0, 1.0));
            double tI = Math.Sqrt(Math.Max(0.0, (innerRadius + ri) * (innerRadius + ri) - (p + ri) * (p + ri)));

            pb.LineTo(Side(tI, a1, -1));

            // Inner end fillet (clockwise turn from end radial line onto inner CCW arc)
            if (ri > 0.01)
            {
                var cEndI = At(innerRadius + ri, a1 - dI);
                var pLine = Side(tI, a1, -1);
                var pArc = At(innerRadius, a1 - dI);
                AddFilletArc(pb, cEndI, ri, pLine, pArc, clockwise: true);
            }

            // Main inner arc (counter-clockwise back from a1 - dI to a0 + dI)
            double iArcStart = a1 - dI;
            double iArcSweep = Math.Max(0.0, iArcStart - (a0 + dI));
            if (iArcSweep > 1e-6)
            {
                pb.AddArc(center, (float)innerRadius, (float)innerRadius, (float)iArcStart, (float)(-iArcSweep), connect: true);
            }
            else
            {
                pb.LineTo(At(innerRadius, a0 + dI));
            }

            // Inner start fillet (clockwise turn from inner CCW arc back onto start radial line)
            if (ri > 0.01)
            {
                var cStartI = At(innerRadius + ri, a0 + dI);
                var pArc = At(innerRadius, a0 + dI);
                var pLine = Side(tI, a0, 1);
                AddFilletArc(pb, cStartI, ri, pArc, pLine, clockwise: true);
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

    /// <summary>Builds a closed bilateral chord ribbon <see cref="VectorPath"/> connecting two sub-arcs via quadratic center pull.</summary>
    public static VectorPath? BuildRibbonPath(Point center, double radius, double sa0, double sa1, double ta0, double ta1)
    {
        if (radius <= 0.5)
        {
            return null;
        }
        double spanA = sa1 - sa0;
        double spanB = ta1 - ta0;
        if (spanA <= 1e-6 && spanB <= 1e-6)
        {
            return null;
        }

        var p0 = Polar(center, radius, sa0);
        var q0 = Polar(center, radius, ta0);
        var pb = new PathBuilder();

        if (spanA > 1e-6)
        {
            pb.AddArc(center, (float)radius, (float)radius, (float)(sa0 - Math.PI * 0.5), (float)spanA, connect: false);
        }
        else
        {
            pb.MoveTo(p0);
        }

        pb.QuadTo(center, q0);

        if (spanB > 1e-6)
        {
            pb.AddArc(center, (float)radius, (float)radius, (float)(ta0 - Math.PI * 0.5), (float)spanB, connect: true);
        }

        pb.QuadTo(center, p0);
        pb.Close();
        return pb.ToPath();
    }

    /// <summary>Zero-allocation point-in-ribbon hit test matching <see cref="BuildRibbonPath"/> plus thin-ribbon tolerance.</summary>
    public static bool ContainsRibbonPoint(Point point, Point center, double radius, double sa0, double sa1, double ta0, double ta1)
    {
        if (radius <= 0.5)
        {
            return false;
        }
        double spanA = sa1 - sa0;
        double spanB = ta1 - ta0;
        if (spanA <= 1e-6 && spanB <= 1e-6)
        {
            return false;
        }

        Span<double> px = stackalloc double[64];
        Span<double> py = stackalloc double[64];
        int count = 0;

        var p0 = Polar(center, radius, sa0);
        var p1 = Polar(center, radius, sa1);
        if (spanA > 1e-6)
        {
            int arcSteps = Math.Clamp((int)Math.Ceiling(spanA / 0.35), 4, 16);
            for (int i = 0; i <= arcSteps; i++)
            {
                var pt = Polar(center, radius, sa0 + spanA * i / arcSteps);
                px[count] = pt.X;
                py[count] = pt.Y;
                count++;
            }
        }
        else
        {
            px[count] = p0.X;
            py[count] = p0.Y;
            count++;
        }

        var q0 = Polar(center, radius, ta0);
        var q1 = Polar(center, radius, ta1);
        const int CurveSteps = 10;
        for (int i = 1; i < CurveSteps; i++)
        {
            var pt = EvalQuad(p1, center, q0, i / (double)CurveSteps);
            px[count] = pt.X;
            py[count] = pt.Y;
            count++;
        }

        if (spanB > 1e-6)
        {
            int arcSteps = Math.Clamp((int)Math.Ceiling(spanB / 0.35), 4, 16);
            for (int i = 0; i <= arcSteps; i++)
            {
                var pt = Polar(center, radius, ta0 + spanB * i / arcSteps);
                px[count] = pt.X;
                py[count] = pt.Y;
                count++;
            }
        }
        else
        {
            px[count] = q0.X;
            py[count] = q0.Y;
            count++;
        }

        for (int i = 1; i < CurveSteps; i++)
        {
            var pt = EvalQuad(q1, center, p0, i / (double)CurveSteps);
            px[count] = pt.X;
            py[count] = pt.Y;
            count++;
        }

        if (PointInPolygon(point.X, point.Y, px[..count], py[..count]))
        {
            return true;
        }

        // Hairline tolerance so narrow ribbons remain easy to hover and click.
        var midA = Polar(center, radius, (sa0 + sa1) * 0.5);
        var midB = Polar(center, radius, (ta0 + ta1) * 0.5);
        var prev = midA;
        const double MaxDistSq = 3.5 * 3.5;
        for (int i = 1; i <= 12; i++)
        {
            var curr = EvalQuad(midA, center, midB, i / 12.0);
            if (DistanceToSegmentSquared(point, prev, curr) <= MaxDistSq)
            {
                return true;
            }
            prev = curr;
        }
        return false;
    }

    private static bool PointInPolygon(double x, double y, ReadOnlySpan<double> px, ReadOnlySpan<double> py)
    {
        bool inside = false;
        int n = px.Length;
        for (int i = 0, j = n - 1; i < n; j = i++)
        {
            double yi = py[i];
            double yj = py[j];
            if (((yi > y) != (yj > y)) && (x < (px[j] - px[i]) * (y - yi) / (yj - yi) + px[i]))
            {
                inside = !inside;
            }
        }
        return inside;
    }

    private static double DistanceToSegmentSquared(Point p, Point a, Point b)
    {
        double vx = b.X - a.X;
        double vy = b.Y - a.Y;
        double lenSq = vx * vx + vy * vy;
        if (lenSq <= 1e-12)
        {
            double dx0 = p.X - a.X;
            double dy0 = p.Y - a.Y;
            return dx0 * dx0 + dy0 * dy0;
        }
        double t = Math.Clamp(((p.X - a.X) * vx + (p.Y - a.Y) * vy) / lenSq, 0.0, 1.0);
        double projX = a.X + t * vx;
        double projY = a.Y + t * vy;
        double dx = p.X - projX;
        double dy = p.Y - projY;
        return dx * dx + dy * dy;
    }

    /// <summary>Tab-separated flow matrix from each row group to each column group, for assistive technology.</summary>
    public static string BuildFlowTable(ChordLayoutModel model, Func<double, string> format)
    {
        if (model.IsEmpty)
        {
            return string.Empty;
        }
        var builder = new StringBuilder("From \\ To");
        for (int j = 0; j < model.Groups.Count; j++)
        {
            builder.Append('\t').Append(model.Groups[j].Label);
        }
        for (int i = 0; i < model.Groups.Count; i++)
        {
            builder.Append('\n').Append(model.Groups[i].Label);
            for (int j = 0; j < model.Groups.Count; j++)
            {
                builder.Append('\t').Append(i == j ? "—" : format(model.Flows[i, j]));
            }
        }
        return builder.ToString();
    }
}
