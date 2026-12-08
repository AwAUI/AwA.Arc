using System;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using AwAUI;
using AwAUI.Controls.Primitives;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Theme-reactive color palette passed to <see cref="Illustration"/> scenes.</summary>
public readonly record struct IllustrationPalette(
    Color Background,
    Color Surface,
    Color SurfaceMuted,
    Color Border,
    Color BorderStrong,
    Color Ink,
    Color Secondary,
    Color Muted,
    Color Accent,
    Color AccentSubtle,
    Color Success,
    Color SuccessSubtle,
    Color Warning,
    Color WarningSubtle,
    Color Danger,
    Color DangerSubtle,
    Color Series1,
    Color Series2,
    Color Series3,
    Color Series4)
{
    public static IllustrationPalette FromTokens(ArcDesignTokens t) => new(
        t.Background,
        t.Surface,
        t.SurfaceMuted,
        t.Border,
        t.BorderStrong,
        t.Foreground,
        t.TextSecondary,
        t.TextMuted,
        t.Accent,
        t.AccentSubtle,
        t.Success,
        t.SuccessSubtle,
        t.Warning,
        t.WarningSubtle,
        t.Danger,
        t.DangerSubtle,
        t.Series1,
        t.Series2,
        t.Series3,
        t.Series4);
}

/// <summary>
/// Shared framed host and base component for animated Arc technical illustrations
/// (<see cref="DataFlow"/>, <see cref="MultiRegionFailover"/>, <see cref="PaymentFlow"/>, <see cref="VectorSearch"/>).
/// Can also be used directly with <see cref="OnPaint"/> for custom animated architecture diagrams.
/// </summary>
[SuppressMessage("Design", "CA1001:Types that own disposable fields should be disposable", Justification = "Animation timer is disposed in Component.OnUnmount.")]
public partial class Illustration : Component
{
    private readonly ControllableState<bool> _playing = new();
    private readonly State<int> _captionBucket = new(0);
    private readonly Ref<Element> _canvasRef = new();
    private float _livePhase;
    private IDisposable? _timer;

    /// <summary>Header title displayed above the illustration canvas.</summary>
    public string? Title { get; set; }

    /// <summary>Optional badge pill rendered next to the title.</summary>
    public string? Badge { get; set; }

    /// <summary>Footer caption describing the current step or diagram summary.</summary>
    public string? Caption { get; set; }

    /// <summary>Canvas width in logical pixels (default 560).</summary>
    public float CanvasWidth { get; set; } = 560f;

    /// <summary>Canvas height in logical pixels (default 220).</summary>
    public float CanvasHeight { get; set; } = 220f;

    /// <summary>Controlled playback state.</summary>
    public bool? IsPlaying { get; set; }

    /// <summary>Initial uncontrolled playback state (default true).</summary>
    public bool DefaultPlaying { get; set; } = true;

    /// <summary>Invoked when playback pauses or resumes.</summary>
    public Action<bool>? IsPlayingChanged { get; set; }

    /// <summary>Shows the play/pause control button in the header (default true).</summary>
    public bool ShowControls { get; set; } = true;

    /// <summary>Custom vector scene callback when using <see cref="Illustration"/> directly.</summary>
    public Action<DrawingContext, Rect, float, IllustrationPalette>? OnPaint { get; set; }

    /// <summary>Additional Tailwind classes merged onto the outer card.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected float CurrentPhase => _livePhase;

    protected override void OnUnmount()
    {
        _timer?.Dispose();
        _timer = null;
    }

    protected virtual string SlotName => "arc-illustration";

    protected virtual string EffectiveTitle => Title ?? "System illustration";

    protected virtual string? EffectiveBadge => Badge;

    protected virtual string? EffectiveCaption(float phase) => Caption;

    protected virtual Node? BuildHeaderExtra() => null;

    protected virtual Node? BuildStageOverlay(float phase) => null;

    protected virtual Node? BuildFooterExtra(float phase) => null;

    protected virtual void OnTick(float nextPhase)
    {
    }

    protected virtual void PaintScene(DrawingContext dc, Rect bounds, float phase, IllustrationPalette palette)
    {
        if (OnPaint is not null)
        {
            OnPaint(dc, bounds, phase, palette);
            return;
        }

        // Default clean architecture grid & traveling node pulse
        PaintBackgroundGrid(dc, bounds, palette);
        float cy = bounds.Center.Y;
        float x1 = bounds.X + bounds.Width * 0.2f;
        float x2 = bounds.Center.X;
        float x3 = bounds.X + bounds.Width * 0.8f;

        PaintConnector(dc, new Point(x1 + 32f, cy), new Point(x2 - 32f, cy), palette.BorderStrong);
        PaintConnector(dc, new Point(x2 + 32f, cy), new Point(x3 - 32f, cy), palette.BorderStrong);

        float t1 = (phase * 2f) % 1f;
        float px = phase < 0.5f ? Lerp(x1 + 32f, x2 - 32f, t1) : Lerp(x2 + 32f, x3 - 32f, t1);
        dc.FillCircle(new Point(px, cy), 4.5f, palette.Accent);

        PaintNodeBox(dc, new Rect(x1 - 32f, cy - 22f, 64f, 44f), palette.Surface, palette.BorderStrong, highlighted: phase < 0.25f, palette.Accent);
        PaintNodeBox(dc, new Rect(x2 - 32f, cy - 22f, 64f, 44f), palette.Surface, palette.BorderStrong, highlighted: phase is >= 0.25f and < 0.75f, palette.Accent);
        PaintNodeBox(dc, new Rect(x3 - 32f, cy - 22f, 64f, 44f), palette.Surface, palette.BorderStrong, highlighted: phase >= 0.75f, palette.Success);
    }

    protected override Node Build()
    {
        var motion = ArcThemeManager.MotionLevel;
        bool playing = _playing.Sync(IsPlaying, DefaultPlaying, IsPlayingChanged);
        bool animate = playing && motion != ArcMotionLevel.Off;

        UseEffect(() =>
        {
            _timer?.Dispose();
            _timer = null;
            if (!animate || Root?.Clock is not { } clock) return null;
            ScheduleFrame(clock);
            return () =>
            {
                _timer?.Dispose();
                _timer = null;
            };
        }, animate);

        _ = _captionBucket.Value;
        float phase = _livePhase;
        float w = MathF.Max(260f, CanvasWidth);
        float h = MathF.Max(140f, CanvasHeight);

        var titleNodes = new NodeList(2)
        {
            new UIText(EffectiveTitle) { Class = "text-xs font-semibold text-foreground truncate" },
        };
        if (!string.IsNullOrEmpty(EffectiveBadge))
        {
            titleNodes.Add(new Span(EffectiveBadge!)
            {
                Class = "inline-flex shrink-0 items-center rounded-pill bg-accent-subtle px-2 py-0.5 text-[10px] font-semibold text-accent",
            });
        }

        var headerRight = new NodeList(2);
        if (BuildHeaderExtra() is { } extraHeader)
        {
            headerRight.Add(extraHeader);
        }
        if (ShowControls)
        {
            var playBtn = new UIButton
            {
                Class = "inline-flex h-7 items-center gap-1 rounded-pill border border-border bg-surface px-2.5 text-[11px] font-medium text-secondary hover:bg-surface-muted hover:text-foreground transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                OnClick = _ => _playing.Set(!playing),
                Children =
                [
                    ArcParts.Glyph(playing ? ArcIcons.Pause : ArcIcons.Play, "size-3 pointer-events-none"),
                    new UIText(playing ? "Pause" : "Play"),
                ],
            };
            playBtn.Attributes["type"] = "button";
            playBtn.Attributes["aria-label"] = playing ? "Pause illustration" : "Play illustration";
            playBtn.Attributes["data-slot"] = SlotName + "-play-toggle";
            headerRight.Add(playBtn);
        }

        var header = new Div
        {
            Class = "flex flex-wrap items-center justify-between gap-2 border-b border-border-subtle px-4 py-2.5",
            Children =
            [
                new Div { Class = "flex min-w-0 items-center gap-2", Children = titleNodes },
                new Div { Class = "flex items-center gap-1.5", Children = headerRight },
            ],
        };

        var surface = new DrawingSurface(ctx => PaintScene(ctx.DrawingContext, ctx.ContentBox, _livePhase, IllustrationPalette.FromTokens(ArcThemeManager.Tokens)))
        {
            Ref = _canvasRef,
            Width = w,
            Height = h,
            Class = "block w-full",
            Style = FormattableString.Invariant($"height: {h:0.##}px;"),
        };
        surface.Attributes["data-slot"] = SlotName + "-canvas";

        var stageChildren = new NodeList(2) { surface };
        if (BuildStageOverlay(phase) is { } overlay)
        {
            stageChildren.Add(overlay);
        }

        var stage = new Div
        {
            Class = "relative w-full overflow-hidden bg-surface-muted/35",
            Children = stageChildren,
        };

        var cardChildren = new NodeList(4) { header, stage };

        if (BuildFooterExtra(phase) is { } extraFooter)
        {
            cardChildren.Add(extraFooter);
        }

        string? caption = EffectiveCaption(phase);
        if (!string.IsNullOrEmpty(caption))
        {
            var footer = new Div
            {
                Class = "flex items-center justify-between gap-2 border-t border-border-subtle bg-surface-muted/30 px-4 py-2 text-xs text-secondary",
                Children = [new UIText(caption) { Class = "leading-relaxed" }],
            };
            footer.Attributes["data-slot"] = SlotName + "-caption";
            cardChildren.Add(footer);
        }

        var root = new Div
        {
            Role = Role.Region,
            AriaLabel = EffectiveTitle,
            Children = cardChildren,
        };
        root.Attributes["data-playing"] = playing ? "true" : "false";
        root.Attributes["data-phase"] = phase.ToString("0.###", CultureInfo.InvariantCulture);

        return ArcParts.Style(
            root,
            SlotName,
            "flex w-full flex-col overflow-hidden rounded-surface border border-border bg-surface shadow-resting",
            Class,
            Rest);
    }

    private void ScheduleFrame(UIClock clock)
    {
        _timer?.Dispose();
        _timer = clock.Schedule(TimeSpan.FromMilliseconds(50), () =>
        {
            _timer = null;
            if (!IsMounted || ArcThemeManager.MotionLevel == ArcMotionLevel.Off) return;
            float next = (_livePhase + 0.015f) % 1f;
            _livePhase = next;
            OnTick(next);
            (_canvasRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
            int nextBucket = (int)(next * 4f);
            if (nextBucket != _captionBucket.Peek())
            {
                _captionBucket.Value = nextBucket;
            }
            if (Root?.Clock is { } nextClock)
            {
                ScheduleFrame(nextClock);
            }
        });
    }

    protected static float Lerp(float a, float b, float t) => a + (b - a) * Math.Clamp(t, 0f, 1f);

    protected static void PaintBackgroundGrid(DrawingContext dc, Rect bounds, IllustrationPalette p)
    {
        var dotColor = new Color(p.BorderStrong.R, p.BorderStrong.G, p.BorderStrong.B, 0.35f);
        for (float y = bounds.Y + 16f; y < bounds.Bottom - 8f; y += 22f)
        {
            for (float x = bounds.X + 16f; x < bounds.Right - 8f; x += 22f)
            {
                dc.FillCircle(new Point(x, y), 1f, dotColor);
            }
        }
    }

    protected static void PaintConnector(DrawingContext dc, Point p0, Point p1, Color color, float width = 1.75f)
    {
        dc.DrawLine(p0, p1, color, new Stroke(width, StrokeCap.Round, StrokeJoin.Round));
    }

    protected static void PaintNodeBox(
        DrawingContext dc,
        Rect rect,
        Color fill,
        Color border,
        bool highlighted,
        Color highlightColor)
    {
        var rr = new RoundRect(rect, 10f);
        dc.FillRoundRect(rr, fill);
        dc.StrokeRoundRect(rr, highlighted ? highlightColor : border, new Stroke(highlighted ? 2f : 1.25f));
    }
}
