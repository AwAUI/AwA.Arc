using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;

namespace AwA.Arc.Special;

/// <summary>
/// Resolved luminous color palette for one ring of <see cref="ActivityRings"/>,
/// derived in OKLCH from the ring's base/series color so every sweep gradient,
/// leading-cap sheen, hover bloom, and start-cap glyph harmonizes in both Light and Dark themes.
/// </summary>
internal readonly record struct ActivityRingPalette(
    Color BaseColor,
    Color StartColor,
    Color MidColor,
    Color EndColor,
    Color GlowColor,
    Color ArrowColor,
    Color ArrowEmptyColor);

/// <summary>
/// Per-ring spring, stagger, legend-chase, and hover-emphasis state held by <see cref="ActivityRingsModel"/>.
/// Mutated in place every animation frame so frame ticks allocate zero objects.
/// </summary>
internal sealed class ActivityRingsTrackState
{
    public string Key = string.Empty;
    public string Label = string.Empty;
    public double Value;
    public double Goal = 100.0;
    public string? Unit;
    public Color? ExplicitColor;
    public Color? ExplicitEndColor;

    /// <summary>Currently displayed ring progress (1.0 = one full lap; up to <see cref="ActivityRings.MaxProgress"/>).</summary>
    public double Shown;

    /// <summary>Current angular progress velocity in laps/second (preserved across mid-flight target changes).</summary>
    public double Velocity;

    /// <summary>Target progress (<c>Value / Goal</c>, clamped to <c>[0, MaxProgress]</c>).</summary>
    public double Target;

    /// <summary>Remaining stagger delay in seconds before this ring begins filling (90 ms per ring on first view / Replay).</summary>
    public double DelayRemaining;

    /// <summary>Displayed progress for the 16 px legend mini-ring (<c>[0, 1]</c>, chasing at <c>0.18</c> per 1/60 s).</summary>
    public double LegendShown;

    /// <summary>Smoothed hover/focus emphasis (<c>0</c> resting, <c>1</c> highlighted).</summary>
    public double Emphasis;

    /// <summary>Smoothed opacity multiplier (<c>1</c> normal/highlighted, <c>~0.42</c> dimmed sibling while another ring is hovered).</summary>
    public double DimFactor = 1.0;

    /// <summary>Previous target used to detect <c>&lt; 1.0 -&gt; &gt;= 1.0</c> goal-crossing transitions after reveal.</summary>
    public double LastCommittedTarget;

    public bool HasCommitted;
}

/// <summary>
/// Pure algorithmic model for <see cref="ActivityRings"/>: exact <c>TKCode.Arc</c> progress &amp; lap-fraction math,
/// 90 ms staggered spring choreography (<c>visualDuration = 0.9 s</c>, <c>bounce = 0.18</c>), velocity-preserving
/// target updates, legend mini-ring chase, polar hit-testing, OKLCH sweep-gradient derivation, and accessibility text.
/// </summary>
internal sealed class ActivityRingsModel
{
    public const double MaxProgress = 4.0;
    public const double MinVisible = 0.0005;

    // Official TKCode.Arc ActivityRingsToken values
    public const float DefaultDiameter = 168f;
    public const float DefaultRingThickness = 15f;
    public const float DefaultRingGap = 3f;
    public const float DefaultLegendSpacing = 24f;
    public const float DefaultLegendRowSpacing = 12f;
    public const float DefaultSideLegendMinWidth = 340f;
    public const float DefaultLegendRingSize = 16f;
    public const float DefaultLegendRingThickness = 3f;
    public const float LegendTrackOpacity = 0.22f;
    public const double LegendChaseRate = 0.18;
    public const double DefaultFillDurationSeconds = 0.9;
    public const double DefaultFillBounce = 0.18;
    public const double DefaultRingStaggerSeconds = 0.09;

    private const double RestDelta = 0.0004;
    private const double RestVelocity = 0.002;
    private const double LegendRestDelta = 0.0005;
    private const double EmphasisRate = 0.24;
    private const double SiblingDimOpacity = 0.42;

    private readonly List<ActivityRingsTrackState> _tracks = [];
    private bool _revealed;
    private int _hoveredIndex = -1;
    private int _focusedIndex = -1;
    private double _readoutAlpha;
    private int _readoutRingIndex = -1;

    public IReadOnlyList<ActivityRingsTrackState> Tracks => _tracks;

    public bool IsRevealed => _revealed;

    public int HoveredIndex => _hoveredIndex;

    public int FocusedIndex => _focusedIndex;

    /// <summary>Active highlighted ring index (hover takes priority over focus; -1 when none).</summary>
    public int ActiveIndex => _hoveredIndex >= 0 ? _hoveredIndex : _focusedIndex;

    /// <summary>Smoothed opacity (0..1) of the center hover/focus readout.</summary>
    public double ReadoutAlpha => _readoutAlpha;

    /// <summary>Ring index whose metric is currently shown in the center hover/focus readout.</summary>
    public int ReadoutRingIndex => _readoutRingIndex;

    public static float TrackOpacityFor(bool isDark) => isDark ? 0.24f : 0.16f;

    public static Color OverlapShadowColorFor(bool isDark)
        => Color.FromRgba(0, 0, 0, isDark ? (byte)0x8C : (byte)0x59);

    public static SpringSpec CreateFillSpring(TimeSpan fillDuration, double fillBounce)
        => SpringSpec.FromVisual(
            Math.Max(0.05, fillDuration.TotalSeconds),
            Math.Clamp(fillBounce, 0.0, 0.9));

    /// <summary>
    /// Exact official <c>TKCode.Arc</c> progress formula: <c>value / goal</c> clamped to <c>[0, MaxProgress]</c>;
    /// returns <c>0</c> for non-positive goals, negative values, or <see cref="double.NaN"/>.
    /// </summary>
    public static double ProgressOf(double value, double goal)
    {
        if (!(goal > 0.0) || !(value > 0.0) || double.IsNaN(value) || double.IsNaN(goal))
        {
            return 0.0;
        }
        return Math.Min(MaxProgress, value / goal);
    }

    /// <summary>
    /// Exact official <c>ActivityRingsCanvas.Fraction</c>: part of the current lap covered
    /// (<c>0.4 -&gt; 0.4</c>, <c>1.3 -&gt; 0.3</c>, <c>1.0 -&gt; 1.0</c>, <c>2.0 -&gt; 1.0</c>, <c>0 -&gt; 0</c>).
    /// </summary>
    public static double Fraction(double progress)
    {
        if (progress <= 0.0 || double.IsNaN(progress))
        {
            return 0.0;
        }
        double fraction = progress - Math.Floor(progress);
        return fraction < MinVisible && progress >= 1.0 ? 1.0 : fraction;
    }

    /// <summary>
    /// Computes concentric ring layout geometry matching <c>ActivityRingsCanvas.Relayout</c>:
    /// outer ring first, shrinking smoothly when the available box is tighter than <c>Diameter</c>.
    /// </summary>
    public static void ResolveGeometry(
        float side,
        float requestedThickness,
        float requestedGap,
        int ringCount,
        out float outerRadius,
        out float thickness,
        out float gap)
    {
        thickness = Math.Clamp(requestedThickness, 1.5f, 48f);
        gap = Math.Clamp(requestedGap, 0f, 24f);

        float usableHalf = MathF.Max(0f, side * 0.5f - 0.5f);
        if (ringCount <= 0 || usableHalf <= 1f)
        {
            outerRadius = 0f;
            return;
        }

        // Keep exact requested thickness & gap whenever all rings fit with positive inner radius (r > thickness / 2).
        float neededSpan = ringCount * thickness + Math.Max(0, ringCount - 1) * gap;
        float minInnerHole = MathF.Min(side * 0.14f, MathF.Max(2f, thickness * 0.45f));
        if (neededSpan + minInnerHole > usableHalf)
        {
            float scale = MathF.Max(0.25f, (usableHalf - minInnerHole) / MathF.Max(1f, neededSpan));
            thickness *= scale;
            gap *= scale;
        }

        outerRadius = usableHalf - thickness * 0.5f;
    }

    /// <summary>Radius of ring <paramref name="index"/> (0 = outermost).</summary>
    public static float RingRadius(float outerRadius, float thickness, float gap, int index)
        => outerRadius - index * (thickness + gap);

    /// <summary>
    /// Polar hit-test on the concentric rings canvas; returns the ring index (<c>0..ringCount-1</c>)
    /// under <paramref name="localPoint"/> or <c>-1</c> if outside all ring bands.
    /// </summary>
    public static int HitTestRing(Point localPoint, Rect bounds, float requestedThickness, float requestedGap, int ringCount)
    {
        float side = MathF.Min(bounds.Width, bounds.Height);
        if (side <= 4f || ringCount <= 0)
        {
            return -1;
        }

        ResolveGeometry(side, requestedThickness, requestedGap, ringCount, out float outerRadius, out float thickness, out float gap);
        float dx = localPoint.X - bounds.Center.X;
        float dy = localPoint.Y - bounds.Center.Y;
        float dist = MathF.Sqrt(dx * dx + dy * dy);
        float halfBand = (thickness + gap) * 0.5f;

        int best = -1;
        float bestDist = float.MaxValue;
        for (int i = 0; i < ringCount; i++)
        {
            float r = RingRadius(outerRadius, thickness, gap, i);
            if (r <= thickness * 0.5f)
            {
                break;
            }
            float delta = MathF.Abs(dist - r);
            if (delta <= halfBand && delta < bestDist)
            {
                best = i;
                bestDist = delta;
            }
        }
        return best;
    }

    /// <summary>
    /// Derives a luminous Apple-Watch-grade sweep-gradient palette in OKLCH from <paramref name="baseColor"/>.
    /// The mid-arc preserves the exact series/explicit hue, while the start deepens slightly and the leading head
    /// lifts into a vibrant, warm-shifted luminous highlight.
    /// </summary>
    public static ActivityRingPalette DeriveRingPalette(Color baseColor, Color? explicitEndColor, bool isDark)
    {
        var (l, c, h) = Oklch.FromColor(baseColor);

        // Start cap (12 o'clock tail): slightly deeper & richer saturation for depth
        double startL = Math.Clamp(l - (isDark ? 0.055 : 0.045), 0.16, 0.92);
        double startC = Math.Min(0.32, c * 1.06);
        Color startColor = Oklch.ToColor(startL, startC, NormalizeHue(h - 7.0));

        // Leading head: luminous highlight shifted slightly toward adjacent brighter hue
        Color endColor;
        if (explicitEndColor.HasValue)
        {
            endColor = explicitEndColor.Value;
        }
        else
        {
            double endL = Math.Clamp(l + (isDark ? 0.095 : 0.08), 0.24, 0.95);
            double endC = Math.Min(0.34, c * 1.08);
            double hueShift = h is >= 25.0 and <= 150.0 ? 12.0 : 16.0;
            endColor = Oklch.ToColor(endL, endC, NormalizeHue(h + hueShift));
        }

        // Soft hover bloom color
        Color glowColor = Oklch.ToColor(
            Math.Clamp(l + (isDark ? 0.08 : 0.04), 0.25, 0.95),
            Math.Min(0.34, c * 1.12),
            NormalizeHue(h + 6.0));

        // High-contrast start-cap arrow glyph color (deep tone on luminous cap)
        Color arrowColor = Oklch.WithAlpha(Oklch.MixOklab(startColor, Color.Black, l > 0.62 ? 0.78 : 0.68), 0.76);
        Color arrowEmptyColor = Oklch.WithAlpha(baseColor, isDark ? 0.65 : 0.55);

        return new ActivityRingPalette(
            BaseColor: baseColor,
            StartColor: startColor,
            MidColor: baseColor,
            EndColor: endColor,
            GlowColor: glowColor,
            ArrowColor: arrowColor,
            ArrowEmptyColor: arrowEmptyColor);
    }

    /// <summary>
    /// Synchronizes the model tracks with <paramref name="rings"/>.
    /// On first view in Full motion, rings start at 0 with 90 ms stagger; on subsequent updates,
    /// springs preserve their velocity and fire <paramref name="onGoalReached"/> once when crossing
    /// from below 100% to at or above 100%.
    /// </summary>
    public bool Sync(
        IReadOnlyList<ActivityRing> rings,
        bool isFullMotion,
        TimeSpan ringStagger,
        Action<ActivityRing>? onGoalReached,
        bool isMountReveal,
        out bool changed)
    {
        bool firstReveal = !_revealed && isMountReveal;
        if (firstReveal)
        {
            _revealed = true;
        }

        changed = firstReveal || _tracks.Count != rings.Count;

        // Resize track list while preserving existing track instances & spring velocities by index
        while (_tracks.Count > rings.Count)
        {
            _tracks.RemoveAt(_tracks.Count - 1);
        }
        while (_tracks.Count < rings.Count)
        {
            _tracks.Add(new ActivityRingsTrackState());
        }

        if (_hoveredIndex >= rings.Count) _hoveredIndex = -1;
        if (_focusedIndex >= rings.Count) _focusedIndex = -1;
        if (_readoutRingIndex >= rings.Count) _readoutRingIndex = -1;

        double staggerSec = Math.Max(0.0, ringStagger.TotalSeconds);
        bool needsAnimation = false;

        for (int i = 0; i < rings.Count; i++)
        {
            var ring = rings[i];
            var track = _tracks[i];
            double target = ProgressOf(ring.Value, ring.Goal);
            double prevTarget = track.LastCommittedTarget;
            bool hadCommitted = track.HasCommitted;

            if (!hadCommitted
                || !prevTarget.Equals(target)
                || !track.Value.Equals(ring.Value)
                || !track.Goal.Equals(ring.Goal)
                || !string.Equals(track.Label, ring.Label, StringComparison.Ordinal)
                || !string.Equals(track.Unit, ring.Unit, StringComparison.Ordinal)
                || track.ExplicitColor != ring.Color
                || track.ExplicitEndColor != ring.EndColor)
            {
                changed = true;
            }

            track.Key = ring.Label + "#" + i.ToString(CultureInfo.InvariantCulture);
            track.Label = ring.Label;
            track.Value = ring.Value;
            track.Goal = ring.Goal;
            track.Unit = ring.Unit;
            track.ExplicitColor = ring.Color;
            track.ExplicitEndColor = ring.EndColor;
            track.Target = target;
            track.LastCommittedTarget = target;
            track.HasCommitted = true;

            if (!isFullMotion)
            {
                track.Shown = target;
                track.Velocity = 0.0;
                track.DelayRemaining = 0.0;
                track.LegendShown = Math.Min(1.0, target);
            }
            else if (firstReveal || !hadCommitted)
            {
                // First view: fill from empty one after another, outer ring first (90 ms apart)
                track.Shown = 0.0;
                track.Velocity = 0.0;
                track.DelayRemaining = staggerSec * i;
                track.LegendShown = 0.0;
                if (target > MinVisible)
                {
                    needsAnimation = true;
                }
            }
            else
            {
                // Later value change: continue smoothly from current Shown + Velocity (zero delay)
                if (Math.Abs(track.Shown - target) > RestDelta || Math.Abs(track.Velocity) > RestVelocity)
                {
                    needsAnimation = true;
                }
                if (Math.Abs(track.LegendShown - Math.Min(1.0, target)) > LegendRestDelta)
                {
                    needsAnimation = true;
                }
            }

            // Raise GoalReached only after first view when crossing < 1 -> >= 1
            if (_revealed && !firstReveal && hadCommitted && prevTarget < 1.0 && target >= 1.0)
            {
                onGoalReached?.Invoke(ring);
            }
        }

        if (!isFullMotion)
        {
            SnapEmphasis();
        }
        else if (NeedsEmphasisStep())
        {
            needsAnimation = true;
        }

        return needsAnimation;
    }

    /// <summary>Empties all rings and re-triggers the staggered first-view fill animation (or snaps when not Full motion).</summary>
    public bool Replay(bool isFullMotion, TimeSpan ringStagger)
    {
        double staggerSec = Math.Max(0.0, ringStagger.TotalSeconds);
        bool needsAnim = false;
        for (int i = 0; i < _tracks.Count; i++)
        {
            var track = _tracks[i];
            if (isFullMotion)
            {
                track.Shown = 0.0;
                track.Velocity = 0.0;
                track.DelayRemaining = staggerSec * i;
                track.LegendShown = 0.0;
                if (track.Target > MinVisible)
                {
                    needsAnim = true;
                }
            }
            else
            {
                track.Shown = track.Target;
                track.Velocity = 0.0;
                track.DelayRemaining = 0.0;
                track.LegendShown = Math.Min(1.0, track.Target);
            }
        }
        return needsAnim;
    }

    /// <summary>Updates the hovered ring index (<c>-1</c> clears hover). Returns true if the active index changed.</summary>
    public bool SetHoveredIndex(int index, bool isFullMotion)
    {
        int clamped = index >= 0 && index < _tracks.Count ? index : -1;
        if (_hoveredIndex == clamped)
        {
            return false;
        }
        _hoveredIndex = clamped;
        if (ActiveIndex >= 0)
        {
            _readoutRingIndex = ActiveIndex;
        }
        if (!isFullMotion)
        {
            SnapEmphasis();
        }
        return true;
    }

    /// <summary>Updates the keyboard-focused ring index (<c>-1</c> clears focus). Returns true if it changed.</summary>
    public bool SetFocusedIndex(int index, bool isFullMotion)
    {
        int clamped = index >= 0 && index < _tracks.Count ? index : -1;
        if (_focusedIndex == clamped)
        {
            return false;
        }
        _focusedIndex = clamped;
        if (ActiveIndex >= 0)
        {
            _readoutRingIndex = ActiveIndex;
        }
        if (!isFullMotion)
        {
            SnapEmphasis();
        }
        return true;
    }

    /// <summary>Snaps all springs and chase tracks immediately to their targets (used for Reduced/Off motion).</summary>
    public void SnapAll()
    {
        for (int i = 0; i < _tracks.Count; i++)
        {
            var t = _tracks[i];
            t.Shown = t.Target;
            t.Velocity = 0.0;
            t.DelayRemaining = 0.0;
            t.LegendShown = Math.Min(1.0, t.Target);
        }
        SnapEmphasis();
    }

    /// <summary>Advances all springs, stagger delays, legend chases, and hover emphasis by <paramref name="dt"/> seconds.</summary>
    public bool Step(double dt, in SpringSpec fillSpec)
    {
        if (dt <= 0.0)
        {
            return NeedsStep();
        }
        double clampedDt = Math.Min(dt, 0.05);
        double legendKeep = 1.0 - Math.Pow(1.0 - LegendChaseRate, clampedDt * 60.0);
        double emphasisKeep = 1.0 - Math.Pow(1.0 - EmphasisRate, clampedDt * 60.0);
        int active = ActiveIndex;

        bool moving = false;

        for (int i = 0; i < _tracks.Count; i++)
        {
            var track = _tracks[i];

            // 1. Stagger delay + closed-form harmonic oscillator spring
            if (track.DelayRemaining > 0.0)
            {
                track.DelayRemaining = Math.Max(0.0, track.DelayRemaining - clampedDt);
                moving = true;
            }
            else
            {
                double dx = track.Shown - track.Target;
                if (Math.Abs(dx) >= RestDelta || Math.Abs(track.Velocity) >= RestVelocity)
                {
                    var (nextDx, nextV) = SpringSolver.Evaluate(fillSpec, dx, track.Velocity, clampedDt);
                    double nextShown = Math.Clamp(track.Target + nextDx, 0.0, MaxProgress + 0.35);
                    if (Math.Abs(nextDx) < RestDelta && Math.Abs(nextV) < RestVelocity)
                    {
                        track.Shown = track.Target;
                        track.Velocity = 0.0;
                    }
                    else
                    {
                        track.Shown = nextShown;
                        track.Velocity = nextV;
                        moving = true;
                    }
                }
                else
                {
                    track.Shown = track.Target;
                    track.Velocity = 0.0;
                }
            }

            // 2. Legend mini-ring chase (exact official ArcRing ChaseRate = 0.18)
            double legendTarget = Math.Min(1.0, track.Target);
            if (track.DelayRemaining > 0.0)
            {
                moving = true;
            }
            else if (Math.Abs(legendTarget - track.LegendShown) >= LegendRestDelta)
            {
                double nextLegend = track.LegendShown + (legendTarget - track.LegendShown) * legendKeep;
                if (Math.Abs(legendTarget - nextLegend) < LegendRestDelta)
                {
                    track.LegendShown = legendTarget;
                }
                else
                {
                    track.LegendShown = nextLegend;
                    moving = true;
                }
            }
            else
            {
                track.LegendShown = legendTarget;
            }

            // 3. Hover/focus emphasis & sibling dimming
            double targetEmphasis = active == i ? 1.0 : 0.0;
            double targetDim = active < 0 || active == i ? 1.0 : SiblingDimOpacity;

            if (Math.Abs(targetEmphasis - track.Emphasis) >= 0.004)
            {
                track.Emphasis += (targetEmphasis - track.Emphasis) * emphasisKeep;
                moving = true;
            }
            else
            {
                track.Emphasis = targetEmphasis;
            }

            if (Math.Abs(targetDim - track.DimFactor) >= 0.004)
            {
                track.DimFactor += (targetDim - track.DimFactor) * emphasisKeep;
                moving = true;
            }
            else
            {
                track.DimFactor = targetDim;
            }
        }

        // 4. Center hover readout fade
        double targetReadout = active >= 0 ? 1.0 : 0.0;
        if (Math.Abs(targetReadout - _readoutAlpha) >= 0.004)
        {
            _readoutAlpha += (targetReadout - _readoutAlpha) * emphasisKeep;
            moving = true;
        }
        else
        {
            _readoutAlpha = targetReadout;
            if (active < 0)
            {
                _readoutRingIndex = -1;
            }
        }

        return moving;
    }

    public bool NeedsStep()
    {
        for (int i = 0; i < _tracks.Count; i++)
        {
            var t = _tracks[i];
            if (t.DelayRemaining > 0.0) return true;
            if (Math.Abs(t.Shown - t.Target) >= RestDelta || Math.Abs(t.Velocity) >= RestVelocity) return true;
            if (Math.Abs(Math.Min(1.0, t.Target) - t.LegendShown) >= LegendRestDelta) return true;
        }
        return NeedsEmphasisStep();
    }

    private bool NeedsEmphasisStep()
    {
        int active = ActiveIndex;
        for (int i = 0; i < _tracks.Count; i++)
        {
            double targetEmphasis = active == i ? 1.0 : 0.0;
            double targetDim = active < 0 || active == i ? 1.0 : SiblingDimOpacity;
            if (Math.Abs(targetEmphasis - _tracks[i].Emphasis) >= 0.004) return true;
            if (Math.Abs(targetDim - _tracks[i].DimFactor) >= 0.004) return true;
        }
        double targetReadout = active >= 0 ? 1.0 : 0.0;
        return Math.Abs(targetReadout - _readoutAlpha) >= 0.004;
    }

    private void SnapEmphasis()
    {
        int active = ActiveIndex;
        for (int i = 0; i < _tracks.Count; i++)
        {
            _tracks[i].Emphasis = active == i ? 1.0 : 0.0;
            _tracks[i].DimFactor = active < 0 || active == i ? 1.0 : SiblingDimOpacity;
        }
        _readoutAlpha = active >= 0 ? 1.0 : 0.0;
        _readoutRingIndex = active;
    }

    /// <summary>Snapshot of the progress each ring currently draws, outer ring first.</summary>
    public IReadOnlyList<double> GetShownProgress()
    {
        var shown = new double[_tracks.Count];
        for (int i = 0; i < shown.Length; i++)
        {
            shown[i] = _tracks[i].Shown;
        }
        return shown;
    }

    /// <summary>
    /// Exact official assistive description:
    /// <c>"Move: 380 of 520 kcal, 73 percent. Exercise: 22 of 30 min, 73 percent."</c>
    /// </summary>
    public string Describe()
    {
        if (_tracks.Count == 0)
        {
            return string.Empty;
        }
        var parts = new string[_tracks.Count];
        for (int i = 0; i < _tracks.Count; i++)
        {
            var t = _tracks[i];
            double percent = Math.Round(ProgressOf(t.Value, t.Goal) * 100.0);
            string unit = string.IsNullOrEmpty(t.Unit) ? string.Empty : " " + t.Unit;
            parts[i] = string.Format(
                CultureInfo.InvariantCulture,
                "{0}: {1:0.##} of {2:0.##}{3}, {4:0} percent.",
                t.Label,
                Math.Max(0.0, t.Value),
                Math.Max(0.0, t.Goal),
                unit,
                percent);
        }
        return string.Join(" ", parts);
    }

    private static double NormalizeHue(double h)
    {
        double m = h % 360.0;
        return m < 0.0 ? m + 360.0 : m;
    }
}
