using System;
using System.Collections.Generic;
using AwA.Arc.Motion;
using AwAUI;

namespace AwA.Arc.AdvancedCharts;

/// <summary>
/// 1:1 port of TKCode.Arc's <c>RaceBarEngine</c>: values by period, stable tie-breaking ranking at any continuous
/// timeline position, per-row under-damped spring overtaking physics, critically damped timeline glide / domain /
/// thumb springs, exponential presence &amp; hover dimming, and smooth nice-tick crossfading — zero per-frame allocations.
/// </summary>
internal sealed class RaceBarEngine
{
    /// <summary>Each row's slide between ranks: slightly under-damped so an overtake reads as one continuous move.</summary>
    private static readonly SpringSpec s_row = SpringSpec.FromVisual(0.5, 0.06);

    /// <summary>A glide along the timeline (step, seek, scrub, replay): critically damped, values never overshoot.</summary>
    private static readonly SpringSpec s_glide = SpringSpec.FromVisual(0.6, 0);

    /// <summary>X-axis domain spring: critically damped.</summary>
    private static readonly SpringSpec s_domain = SpringSpec.FromVisual(0.45, 0);

    /// <summary>Timeline thumb spring: critically damped.</summary>
    private static readonly SpringSpec s_thumb = SpringSpec.FromVisual(0.24, 0);

    /// <summary>Floating tooltip follow spring: Arc Snappy preset.</summary>
    private static readonly SpringSpec s_tooltipFollow = ArcMotionPresets.Snappy;

    private const double FadeSeconds = 0.09;
    private const double DimSeconds = 0.07;
    private const double TickCrossfadeSeconds = 0.24;
    private const double TooltipFadeSeconds = 0.16;
    private const double PeriodRollSeconds = 0.24;
    private const double PeriodCrossfadeSeconds = 0.14;
    internal const double DimmedOpacity = 0.42;

    private double[][] _values = [];

    /// <summary>The items, duplicates removed.</summary>
    public RaceBarItem[] Items { get; private set; } = [];

    /// <summary>The periods in order.</summary>
    public RaceBarFrame[] Frames { get; private set; } = [];

    /// <summary>The groups, duplicates removed.</summary>
    public RaceBarGroup[] Groups { get; private set; } = [];

    /// <summary>Series hue of each item (0 to 3), or -1 for the neutral bar of an item without a colored group.</summary>
    public int[] Hue { get; private set; } = [];

    /// <summary>Optional explicit bar color per item (from <see cref="RaceBarItem.Color"/>, <see cref="RaceBarEntry.Color"/>, or <see cref="RaceBarGroup.Color"/>).</summary>
    public Color?[] ExplicitColors { get; private set; } = [];

    /// <summary>The value drawn for each item at <see cref="Position"/>.</summary>
    public double[] Shown { get; private set; } = [];

    /// <summary>Rank of each item (0 is the leader).</summary>
    public int[] Rank { get; private set; } = [];

    /// <summary>Item index at each rank.</summary>
    public int[] Order { get; private set; } = [];

    /// <summary>Row of each item on screen, in row units (fractional while it slides).</summary>
    public double[] Row { get; private set; } = [];

    /// <summary>Velocity of each row, in rows per second.</summary>
    public double[] RowVelocity { get; private set; } = [];

    /// <summary>Presence of each row: 1 in the top set, 0 below it.</summary>
    public double[] Presence { get; private set; } = [];

    /// <summary>Dimming of each row while another one is being read.</summary>
    public double[] Dim { get; private set; } = [];

    public int ItemCount => Items.Length;

    public int FrameCount => Frames.Length;

    /// <summary>Where the race is: 2.5 is halfway between the third and the fourth period.</summary>
    public double Position { get; set; }

    public double PositionVelocity { get; set; }

    /// <summary>True while <see cref="Position"/> follows the glide spring to <see cref="GlideTarget"/>.</summary>
    public bool IsGliding { get; set; }

    public double GlideTarget { get; set; }

    /// <summary>The value at the right end of the plot.</summary>
    public double Domain { get; private set; } = 1;

    private double DomainVelocity { get; set; }

    /// <summary>Where the timeline's thumb is drawn, on its own critically damped spring.</summary>
    public double Thumb { get; private set; }

    private double ThumbVelocity { get; set; }

    /// <summary>Distance between axis ticks.</summary>
    public double TickStep { get; private set; } = 1;

    /// <summary>The step the axis is fading out of, or 0.</summary>
    public double PreviousTickStep { get; private set; }

    /// <summary>Crossfade from <see cref="PreviousTickStep"/> to <see cref="TickStep"/>, 0 to 1.</summary>
    public double TickMix { get; private set; } = 1;

    /// <summary>Floating tooltip animated position &amp; presence [0..1].</summary>
    public double TooltipX { get; private set; }
    public double TooltipY { get; private set; }
    private double _tooltipTargetX;
    private double _tooltipTargetY;
    private double _tooltipVelX;
    private double _tooltipVelY;
    public double TooltipPresence { get; private set; }
    private double _tooltipPresenceTarget;
    public bool TooltipOpen { get; private set; }

    /// <summary>Rolling period watermark state (behind the stage).</summary>
    public string PeriodText { get; private set; } = string.Empty;
    public string? PreviousPeriodText { get; private set; }
    public int PeriodDirection { get; private set; } = 1;
    public double PeriodRollProgress { get; private set; } = 1.0;
    private double _periodRollDuration = PeriodRollSeconds;

    /// <summary>Nothing is moving any more.</summary>
    public bool IsSettled { get; private set; } = true;

    /// <summary>Some rows of the last load also existed before it, so they can slide from where they were.</summary>
    public bool HasSurvivingRows { get; private set; }

    /// <summary>
    /// Replaces the data. Supports both explicit <paramref name="items"/> (official TKCode.Arc model) and
    /// inline <see cref="RaceBarFrame.Entries"/> (legacy AwA.Arc model). Rows that survive a data change
    /// keep their position, velocity, and presence on screen.
    /// </summary>
    public void Load(
        IReadOnlyList<RaceBarItem>? items,
        IReadOnlyList<RaceBarFrame>? frames,
        IReadOnlyList<RaceBarGroup>? groups)
    {
        var oldIndex = new Dictionary<string, int>(Items.Length, StringComparer.Ordinal);
        for (int i = 0; i < Items.Length; i++)
        {
            oldIndex[Items[i].Id] = i;
        }
        var oldRow = Row;
        var oldVelocity = RowVelocity;
        var oldPresence = Presence;

        // Deduplicate groups
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var groupList = new List<RaceBarGroup>();
        if (groups is not null)
        {
            for (int g = 0; g < groups.Count; g++)
            {
                var grp = groups[g];
                if (grp is not null && seen.Add(grp.Id))
                {
                    groupList.Add(grp);
                }
            }
        }
        Groups = groupList.ToArray();

        // Copy frames
        int fCount = frames?.Count ?? 0;
        var frameArr = fCount > 0 ? new RaceBarFrame[fCount] : Array.Empty<RaceBarFrame>();
        for (int f = 0; f < fCount; f++)
        {
            frameArr[f] = frames![f];
        }
        Frames = frameArr;

        // Resolve items: explicit Items win; otherwise derive from frames' Entries preserving frame 0 order
        seen.Clear();
        var itemList = new List<RaceBarItem>();
        if (items is { Count: > 0 })
        {
            for (int i = 0; i < items.Count; i++)
            {
                var item = items[i];
                if (item is not null && seen.Add(item.Id))
                {
                    itemList.Add(item);
                }
            }
        }
        else
        {
            for (int f = 0; f < Frames.Length; f++)
            {
                var entries = Frames[f].Entries;
                if (entries is null) continue;
                for (int e = 0; e < entries.Count; e++)
                {
                    var entry = entries[e];
                    if (entry is not null && seen.Add(entry.Id))
                    {
                        string label = string.IsNullOrEmpty(entry.Label) ? entry.Id : entry.Label;
                        itemList.Add(new RaceBarItem(entry.Id, label, entry.Group, entry.Color));
                    }
                }
            }
        }
        Items = itemList.ToArray();

        int count = Items.Length;
        var index = new Dictionary<string, int>(count, StringComparer.Ordinal);
        for (int i = 0; i < count; i++)
        {
            index[Items[i].Id] = i;
        }

        _values = new double[Frames.Length][];
        for (int f = 0; f < Frames.Length; f++)
        {
            var row = new double[count];
            var entries = Frames[f].Entries;
            if (entries is not null)
            {
                for (int e = 0; e < entries.Count; e++)
                {
                    var entry = entries[e];
                    if (entry is not null && index.TryGetValue(entry.Id, out int idx) && double.IsFinite(entry.Value))
                    {
                        row[idx] = entry.Value;
                        // Backfill explicit color if set on entry and not yet on item
                        if (entry.Color.HasValue && !Items[idx].Color.HasValue)
                        {
                            Items[idx].Color = entry.Color;
                        }
                    }
                }
            }
            _values[f] = row;
        }

        Hue = new int[count];
        ExplicitColors = new Color?[count];
        for (int i = 0; i < count; i++)
        {
            Hue[i] = HueOf(Items[i], out Color? groupColor);
            ExplicitColors[i] = Items[i].Color ?? groupColor;
        }

        Shown = new double[count];
        Rank = new int[count];
        Order = new int[count];
        Row = new double[count];
        RowVelocity = new double[count];
        Presence = new double[count];
        Dim = new double[count];

        bool anySurviving = false;
        for (int i = 0; i < count; i++)
        {
            Order[i] = i;
            Dim[i] = 1.0;
            if (oldIndex.TryGetValue(Items[i].Id, out int old) && old < oldRow.Length && !double.IsNaN(oldRow[old]))
            {
                Row[i] = oldRow[old];
                RowVelocity[i] = oldVelocity[old];
                Presence[i] = oldPresence[old];
                anySurviving = true;
            }
            else
            {
                Row[i] = double.NaN;
            }
        }
        HasSurvivingRows = oldIndex.Count > 0 && anySurviving;
        Position = FrameCount == 0 ? 0.0 : Math.Clamp(Position, 0.0, FrameCount - 1);
    }

    /// <summary>After a load: values and ranks at <see cref="Position"/>, and new rows wait just below the top set.</summary>
    public void Refresh(int barCount)
    {
        Sample();
        Rerank();
        for (int i = 0; i < Row.Length; i++)
        {
            if (double.IsNaN(Row[i]))
            {
                Row[i] = barCount;
            }
        }
    }

    private int HueOf(RaceBarItem item, out Color? groupColor)
    {
        groupColor = null;
        if (Groups.Length == 0)
        {
            return 0;
        }
        int coloredLimit = Math.Min(4, Groups.Length);
        for (int g = 0; g < coloredLimit; g++)
        {
            if (string.Equals(Groups[g].Id, item.Group, StringComparison.Ordinal))
            {
                groupColor = Groups[g].Color;
                return g;
            }
        }
        // Check if an explicit color was supplied on a >4 group
        for (int g = coloredLimit; g < Groups.Length; g++)
        {
            if (string.Equals(Groups[g].Id, item.Group, StringComparison.Ordinal))
            {
                groupColor = Groups[g].Color;
                break;
            }
        }
        return -1;
    }

    /// <summary>Index of an item by id, or -1.</summary>
    public int IndexOf(string? id)
    {
        if (string.IsNullOrEmpty(id)) return -1;
        for (int i = 0; i < Items.Length; i++)
        {
            if (string.Equals(Items[i].Id, id, StringComparison.Ordinal))
            {
                return i;
            }
        }
        return -1;
    }

    /// <summary>The value of an item at any position on the timeline (linear between periods).</summary>
    public double ValueAt(int item, double position)
    {
        if (FrameCount == 0 || item < 0 || item >= ItemCount)
        {
            return 0.0;
        }
        double p = Math.Clamp(position, 0.0, FrameCount - 1);
        int low = (int)Math.Floor(p);
        int high = Math.Min(low + 1, FrameCount - 1);
        double a = _values[low][item];
        return a + (_values[high][item] - a) * (p - low);
    }

    /// <summary>The ranked first item of a period, or -1.</summary>
    public int LeaderOf(int frame)
    {
        if (ItemCount == 0 || frame < 0 || frame >= FrameCount)
        {
            return -1;
        }
        var values = _values[frame];
        int best = 0;
        for (int i = 1; i < values.Length; i++)
        {
            if (values[i] > values[best])
            {
                best = i;
            }
        }
        return best;
    }

    /// <summary>The largest value anywhere in the data; sizes the column kept free for value text.</summary>
    public double LargestValue()
    {
        double largest = 0.0;
        for (int f = 0; f < _values.Length; f++)
        {
            var frame = _values[f];
            for (int i = 0; i < frame.Length; i++)
            {
                if (frame[i] > largest) largest = frame[i];
            }
        }
        return largest;
    }

    private void Sample()
    {
        for (int i = 0; i < Shown.Length; i++)
        {
            Shown[i] = ValueAt(i, Position);
        }
    }

    // Stable by construction: equal values always fall back to the order of Items, whichever way the timeline moved.
    // Insertion sort because the order is almost sorted from the frame before, and it allocates nothing.
    private void Rerank()
    {
        var order = Order;
        var shown = Shown;
        for (int a = 1; a < order.Length; a++)
        {
            int item = order[a];
            double value = shown[item];
            int b = a - 1;
            while (b >= 0 && (shown[order[b]] < value || (shown[order[b]] == value && order[b] > item)))
            {
                order[b + 1] = order[b];
                b--;
            }
            order[b + 1] = item;
        }
        for (int r = 0; r < order.Length; r++)
        {
            Rank[order[r]] = r;
        }
    }

    private double DomainTarget()
    {
        if (Order.Length == 0)
        {
            return 1.0;
        }
        double top = Shown[Order[0]];
        return top > 0.0 ? top : 1.0;
    }

    private void RetargetTicks(int tickCount)
    {
        double step = TickStepFor(Domain, tickCount);
        if (Math.Abs(step - TickStep) > step * 1e-9)
        {
            PreviousTickStep = TickMix > 0.5 ? TickStep : PreviousTickStep;
            TickStep = step;
            TickMix = 0.0;
        }
    }

    /// <summary>"Nice" step for about <paramref name="count"/> ticks: 1, 2 or 5 × 10ⁿ (from ChartsBMath.NiceStep).</summary>
    public static double NiceStep(double span, int count)
    {
        double raw = span / Math.Max(1, count);
        if (!(raw > 0.0) || double.IsInfinity(raw))
        {
            raw = 1.0;
        }
        double power = Math.Pow(10.0, Math.Floor(Math.Log10(raw)));
        double unit = raw / power;
        return (unit >= 5.0 ? 5.0 : unit >= 2.0 ? 2.0 : 1.0) * power;
    }

    // NiceStep rounds down, which can give half again as many ticks as asked: go up the 1, 2, 5 ladder until they fit.
    public static double TickStepFor(double domain, int tickCount)
    {
        double step = NiceStep(domain, tickCount);
        int guard = 0;
        while (domain / step > tickCount && guard++ < 16)
        {
            double power = Math.Pow(10.0, Math.Floor(Math.Log10(step) + 1e-9));
            double unit = step / power;
            step = (unit < 1.5 ? 2.0 : unit < 3.0 ? 5.0 : 10.0) * power;
        }
        return step;
    }

    /// <summary>Starts or snaps a period watermark roll.</summary>
    public void SetPeriod(string period, int direction, ArcMotionLevel motionLevel)
    {
        if (string.Equals(PeriodText, period, StringComparison.Ordinal))
        {
            return;
        }
        if (string.IsNullOrEmpty(PeriodText) || motionLevel == ArcMotionLevel.Off)
        {
            PreviousPeriodText = null;
            PeriodText = period;
            PeriodDirection = direction >= 0 ? 1 : -1;
            PeriodRollProgress = 1.0;
            return;
        }
        PreviousPeriodText = PeriodText;
        PeriodText = period;
        PeriodDirection = direction >= 0 ? 1 : -1;
        PeriodRollProgress = 0.0;
        _periodRollDuration = motionLevel == ArcMotionLevel.Full ? PeriodRollSeconds : PeriodCrossfadeSeconds;
        IsSettled = false;
    }

    /// <summary>Moves the floating tooltip target; first show jumps, subsequent moves glide on Snappy spring.</summary>
    public void ShowTooltip(double x, double y, bool fullMotion)
    {
        bool jump = (!TooltipOpen && TooltipPresence <= 0.001) || !fullMotion;
        _tooltipTargetX = x;
        _tooltipTargetY = y;
        if (jump)
        {
            TooltipX = x;
            TooltipY = y;
            _tooltipVelX = 0.0;
            _tooltipVelY = 0.0;
        }
        if (!TooltipOpen)
        {
            TooltipOpen = true;
            _tooltipPresenceTarget = 1.0;
            if (!fullMotion)
            {
                TooltipPresence = 1.0;
            }
        }
        if (fullMotion)
        {
            IsSettled = false;
        }
    }

    /// <summary>Hides the floating tooltip (fades out under full motion, snaps under reduced/off).</summary>
    public void HideTooltip(bool fullMotion)
    {
        if (!TooltipOpen && TooltipPresence <= 0.001)
        {
            return;
        }
        TooltipOpen = false;
        _tooltipPresenceTarget = 0.0;
        if (!fullMotion)
        {
            TooltipPresence = 0.0;
        }
        else
        {
            IsSettled = false;
        }
    }

    /// <summary>Puts everything where it belongs at <see cref="Position"/>, without motion.</summary>
    public void Place(int barCount, int reading, int tickCount)
    {
        IsGliding = false;
        PositionVelocity = 0.0;
        Sample();
        Rerank();
        for (int i = 0; i < Row.Length; i++)
        {
            Row[i] = Math.Min(Rank[i], barCount);
            RowVelocity[i] = 0.0;
            Presence[i] = Rank[i] < barCount ? 1.0 : 0.0;
            Dim[i] = reading >= 0 && reading != i ? DimmedOpacity : 1.0;
        }
        Domain = DomainTarget();
        DomainVelocity = 0.0;
        Thumb = Position;
        ThumbVelocity = 0.0;
        TickStep = TickStepFor(Domain, tickCount);
        PreviousTickStep = 0.0;
        TickMix = 1.0;
        TooltipX = _tooltipTargetX;
        TooltipY = _tooltipTargetY;
        _tooltipVelX = 0.0;
        _tooltipVelY = 0.0;
        TooltipPresence = _tooltipPresenceTarget;
        IsSettled = PeriodRollProgress >= 1.0;
    }

    /// <summary>Advances only the period roll crossfade under Reduced motion.</summary>
    public bool UpdateReducedOverlays(double dt)
    {
        if (PeriodRollProgress < 1.0)
        {
            PeriodRollProgress = Math.Min(1.0, PeriodRollProgress + dt / Math.Max(0.05, _periodRollDuration));
            if (PeriodRollProgress >= 1.0)
            {
                PreviousPeriodText = null;
            }
            return PeriodRollProgress < 1.0;
        }
        return false;
    }

    /// <summary>Advances every spring and smooth overlay by one frame.</summary>
    public void Update(double dt, int barCount, int reading, int tickCount)
    {
        bool moving = false;
        if (IsGliding)
        {
            var (x, v) = SpringSolver.Evaluate(s_glide, Position - GlideTarget, PositionVelocity, dt);
            if (Math.Abs(x) < 0.0008 && Math.Abs(v) < 0.02)
            {
                Position = GlideTarget;
                PositionVelocity = 0.0;
                IsGliding = false;
            }
            else
            {
                Position = GlideTarget + x;
                PositionVelocity = v;
                moving = true;
            }
        }
        Sample();
        Rerank();

        double fade = 1.0 - Math.Exp(-dt / FadeSeconds);
        double dim = 1.0 - Math.Exp(-dt / DimSeconds);
        for (int i = 0; i < Row.Length; i++)
        {
            double target = Math.Min(Rank[i], barCount);
            if (double.IsNaN(Row[i]))
            {
                Row[i] = barCount;
            }
            var (x, v) = SpringSolver.Evaluate(s_row, Row[i] - target, RowVelocity[i], dt);
            if (Math.Abs(x) < 0.002 && Math.Abs(v) < 0.02)
            {
                Row[i] = target;
                RowVelocity[i] = 0.0;
            }
            else
            {
                Row[i] = target + x;
                RowVelocity[i] = v;
                moving = true;
            }

            double presence = Rank[i] < barCount ? 1.0 : 0.0;
            Presence[i] += (presence - Presence[i]) * fade;
            if (Math.Abs(presence - Presence[i]) < 0.004)
            {
                Presence[i] = presence;
            }
            else
            {
                moving = true;
            }

            double dimTarget = reading >= 0 && reading != i ? DimmedOpacity : 1.0;
            Dim[i] += (dimTarget - Dim[i]) * dim;
            if (Math.Abs(dimTarget - Dim[i]) < 0.004)
            {
                Dim[i] = dimTarget;
            }
            else
            {
                moving = true;
            }
        }

        double domainTarget = DomainTarget();
        var (dx, dv) = SpringSolver.Evaluate(s_domain, Domain - domainTarget, DomainVelocity, dt);
        if (Math.Abs(dx) < domainTarget * 0.0005 && Math.Abs(dv) < domainTarget * 0.002)
        {
            Domain = domainTarget;
            DomainVelocity = 0.0;
        }
        else
        {
            Domain = domainTarget + dx;
            DomainVelocity = dv;
            moving = true;
        }

        var (tx, tv) = SpringSolver.Evaluate(s_thumb, Thumb - Position, ThumbVelocity, dt);
        if (Math.Abs(tx) < 0.001 && Math.Abs(tv) < 0.02)
        {
            Thumb = Position;
            ThumbVelocity = 0.0;
        }
        else
        {
            Thumb = Position + tx;
            ThumbVelocity = tv;
            moving = true;
        }

        RetargetTicks(tickCount);
        if (TickMix < 1.0)
        {
            TickMix = Math.Min(1.0, TickMix + dt / TickCrossfadeSeconds);
            moving = true;
        }

        // Tooltip follow spring (Snappy)
        var (ttx, ttvx) = SpringSolver.Evaluate(s_tooltipFollow, TooltipX - _tooltipTargetX, _tooltipVelX, dt);
        var (tty, ttvy) = SpringSolver.Evaluate(s_tooltipFollow, TooltipY - _tooltipTargetY, _tooltipVelY, dt);
        if (Math.Abs(ttx) < 0.25 && Math.Abs(tty) < 0.25 && Math.Abs(ttvx) < 0.5 && Math.Abs(ttvy) < 0.5)
        {
            TooltipX = _tooltipTargetX;
            TooltipY = _tooltipTargetY;
            _tooltipVelX = 0.0;
            _tooltipVelY = 0.0;
        }
        else
        {
            TooltipX = _tooltipTargetX + ttx;
            TooltipY = _tooltipTargetY + tty;
            _tooltipVelX = ttvx;
            _tooltipVelY = ttvy;
            moving = true;
        }

        // Tooltip presence fade (160ms Fast)
        if (Math.Abs(TooltipPresence - _tooltipPresenceTarget) > 0.002)
        {
            double step = dt / TooltipFadeSeconds;
            if (_tooltipPresenceTarget > TooltipPresence)
            {
                TooltipPresence = Math.Min(_tooltipPresenceTarget, TooltipPresence + step);
            }
            else
            {
                TooltipPresence = Math.Max(_tooltipPresenceTarget, TooltipPresence - step);
            }
            moving = true;
        }
        else
        {
            TooltipPresence = _tooltipPresenceTarget;
        }

        // Period watermark roll
        if (PeriodRollProgress < 1.0)
        {
            PeriodRollProgress = Math.Min(1.0, PeriodRollProgress + dt / Math.Max(0.05, _periodRollDuration));
            if (PeriodRollProgress >= 1.0)
            {
                PreviousPeriodText = null;
            }
            else
            {
                moving = true;
            }
        }

        IsSettled = !moving;
    }

    /// <summary>Marks that a spring has a new target, so the next frames run.</summary>
    public void Unsettle() => IsSettled = false;

    /// <summary>The ticks now on the axis, for inspection and tests.</summary>
    public IReadOnlyList<double> TickValues()
    {
        var ticks = new List<double>();
        for (int k = 0; k * TickStep <= Domain * (1.0 + 1e-9) && k < 64; k++)
        {
            ticks.Add(k * TickStep);
        }
        return ticks;
    }
}
