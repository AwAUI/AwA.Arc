using System;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Semantic color tone for <see cref="ProgressRing"/>.</summary>
public enum ProgressRingTone
{
    Accent,
    Success,
    Warning,
    Danger,
    Neutral,
}

/// <summary>
/// Circular progress ring rendered on <see cref="PaintSurface"/> with spring-smoothed determinate sweep,
/// indeterminate spinner mode, semantic tones, and centered numeric or custom content readout.
/// </summary>
[SuppressMessage("Design", "CA1001:Types that own disposable fields should be disposable", Justification = "MotionValue and timer are disposed in Component.OnUnmount.")]
public sealed partial class ProgressRing : Component
{
    private readonly MotionValue _motion = new(0);
    private readonly State<float> _spinDeg = new(0f);
    private bool _initialized;
    private IDisposable? _spinTimer;

    /// <summary>Current progress value clamped to [<see cref="Min"/>, <see cref="Max"/>].</summary>
    public double Value { get; set; }

    /// <summary>Minimum bound (default 0).</summary>
    public double Min { get; set; }

    /// <summary>Maximum bound (default 100).</summary>
    public double Max { get; set; } = 100.0;

    /// <summary>When true, renders a rotating indeterminate arc.</summary>
    public bool Indeterminate { get; set; }

    /// <summary>Outer ring diameter in logical pixels (default 56).</summary>
    public float Size { get; set; } = 56f;

    /// <summary>Stroke thickness in logical pixels (default 5).</summary>
    public float StrokeWidth { get; set; } = 5f;

    /// <summary>Semantic accent tone of the progress arc.</summary>
    public ProgressRingTone Tone { get; set; } = ProgressRingTone.Accent;

    /// <summary>Displays the formatted percentage inside the ring (default true when Size &gt;= 40 and not indeterminate).</summary>
    public bool? ShowValue { get; set; }

    /// <summary>Optional secondary label shown below the percentage or alongside the ring.</summary>
    public string? Label { get; set; }

    /// <summary>Optional custom formatter for the center readout.</summary>
    public Func<double, string>? ValueFormatter { get; set; }

    /// <summary>Optional custom node rendered centered inside the ring.</summary>
    public Node? CenterContent { get; set; }

    /// <summary>Additional Tailwind classes merged onto the root container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        _motion.Dispose();
        _spinTimer?.Dispose();
        _spinTimer = null;
    }

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        var motionLevel = ArcThemeManager.MotionLevel;
        float size = MathF.Max(20f, Size);
        float stroke = Math.Clamp(StrokeWidth, 2f, size * 0.25f);
        double min = Min;
        double max = Max > min ? Max : min + 1.0;
        double clamped = Math.Clamp(Value, min, max);
        double targetFraction = (clamped - min) / (max - min);
        bool indeterminate = Indeterminate;

        UseEffect(() =>
        {
            if (!_initialized)
            {
                _initialized = true;
                _motion.Jump(targetFraction);
                return null;
            }
            if (motionLevel != ArcMotionLevel.Full || indeterminate)
            {
                _motion.Jump(targetFraction);
            }
            else
            {
                _motion.AnimateTo(Root?.Clock, targetFraction, ArcSpring.Smooth);
            }
            return null;
        }, targetFraction, motionLevel, indeterminate);

        UseEffect(() =>
        {
            _spinTimer?.Dispose();
            _spinTimer = null;
            if (!indeterminate || motionLevel == ArcMotionLevel.Off || Root?.Clock is not { } clock)
            {
                return null;
            }
            ScheduleSpinTick(clock);
            return () =>
            {
                _spinTimer?.Dispose();
                _spinTimer = null;
            };
        }, indeterminate, motionLevel);

        double shownFraction = Math.Clamp(_initialized ? _motion.Value : targetFraction, 0.0, 1.0);
        float spinDeg = indeterminate ? _spinDeg.Value : 0f;
        Color trackColor = tokens.ControlTrack;
        Color fillColor = ResolveToneColor(tokens, Tone);

        string boxStyle = string.Format(CultureInfo.InvariantCulture, "width: {0:0.##}px; height: {0:0.##}px;", size);
        var surface = new PaintSurface((dc, bounds) =>
            DrawRing(dc, bounds, (float)shownFraction, indeterminate, spinDeg, stroke, trackColor, fillColor))
        {
            Width = size,
            Height = size,
            Style = boxStyle,
            Class = "block",
        };

        var ringChildren = new NodeList(2) { surface };
        bool showReadout = ShowValue ?? (size >= 40f && !indeterminate);

        if (CenterContent is not null)
        {
            ringChildren.Add(new Div
            {
                Class = "pointer-events-none absolute inset-0 flex items-center justify-center",
                Children = [CenterContent],
            });
        }
        else if (showReadout && !indeterminate)
        {
            string formatted = ValueFormatter is not null
                ? ValueFormatter(clamped)
                : Math.Round(shownFraction * 100.0).ToString("0", CultureInfo.InvariantCulture) + "%";
            string textSize = size >= 72f ? "text-sm" : size >= 48f ? "text-xs" : "text-[10px]";
            ringChildren.Add(new Div
            {
                Class = "pointer-events-none absolute inset-0 flex items-center justify-center",
                Children = [new UIText(formatted) { Class = ArcParts.Cn("font-semibold tabular-nums text-foreground", textSize) }],
            });
        }

        var ringBox = new Div
        {
            Class = "relative inline-flex shrink-0 items-center justify-center",
            Style = boxStyle,
            Children = ringChildren,
        };

        var containerChildren = new NodeList(2) { ringBox };
        if (!string.IsNullOrEmpty(Label))
        {
            containerChildren.Add(new UIText(Label) { Class = "text-xs font-medium text-secondary" });
        }

        var root = new Div
        {
            Role = Role.ProgressBar,
            AriaLabel = Label ?? "Progress",
            Children = containerChildren,
        };
        if (!indeterminate)
        {
            root.Attributes["aria-valuemin"] = min.ToString("R", CultureInfo.InvariantCulture);
            root.Attributes["aria-valuemax"] = max.ToString("R", CultureInfo.InvariantCulture);
            root.Attributes["aria-valuenow"] = clamped.ToString("R", CultureInfo.InvariantCulture);
        }
        root.Attributes["data-indeterminate"] = indeterminate ? "true" : "false";
        root.Attributes["data-tone"] = Tone.ToString().ToLowerInvariant();

        return ArcParts.Style(
            root,
            "arc-progress-ring",
            "inline-flex flex-col items-center gap-1.5",
            Class,
            Rest);
    }

    private void ScheduleSpinTick(UIClock clock)
    {
        _spinTimer?.Dispose();
        _spinTimer = clock.Schedule(TimeSpan.FromMilliseconds(32), () =>
        {
            _spinTimer = null;
            if (!IsMounted || !Indeterminate || ArcThemeManager.MotionLevel == ArcMotionLevel.Off)
            {
                return;
            }
            _spinDeg.Update(d => (d + 12f) % 360f);
            if (Root?.Clock is { } nextClock)
            {
                ScheduleSpinTick(nextClock);
            }
        });
    }

    private static Color ResolveToneColor(ArcDesignTokens t, ProgressRingTone tone) => tone switch
    {
        ProgressRingTone.Success => t.Success,
        ProgressRingTone.Warning => t.Warning,
        ProgressRingTone.Danger => t.Danger,
        ProgressRingTone.Neutral => t.Foreground,
        _ => t.Accent,
    };

    private static void DrawRing(
        DrawingContext dc,
        Rect bounds,
        float fraction,
        bool indeterminate,
        float spinDeg,
        float strokeWidth,
        Color trackColor,
        Color fillColor)
    {
        if (bounds.Width <= 0 || bounds.Height <= 0) return;
        float minSide = MathF.Min(bounds.Width, bounds.Height);
        float radius = MathF.Max(4f, (minSide - strokeWidth) * 0.5f - 1f);
        var center = bounds.Center;
        var stroke = new Stroke(strokeWidth, StrokeCap.Round, StrokeJoin.Round);

        // Full circular track
        var trackBuilder = new PathBuilder();
        trackBuilder.AddArc(center, radius, radius, 0f, MathF.PI * 2f - 0.001f);
        dc.StrokePath(trackBuilder.ToPath(), trackColor, stroke);

        if (indeterminate)
        {
            float startRad = (-90f + spinDeg) * (MathF.PI / 180f);
            float sweepRad = 110f * (MathF.PI / 180f);
            var pb = new PathBuilder();
            pb.AddArc(center, radius, radius, startRad, sweepRad);
            dc.StrokePath(pb.ToPath(), fillColor, stroke);
        }
        else if (fraction > 0.001f)
        {
            float startRad = -MathF.PI * 0.5f;
            float sweepRad = MathF.Min(0.9995f, fraction) * MathF.PI * 2f;
            var pb = new PathBuilder();
            pb.AddArc(center, radius, radius, startRad, sweepRad);
            dc.StrokePath(pb.ToPath(), fillColor, stroke);
        }
    }
}
