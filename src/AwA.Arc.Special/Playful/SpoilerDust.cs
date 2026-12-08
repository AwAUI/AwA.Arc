using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;
using UIInput = AwAUI.UI.Input;

namespace AwA.Arc.Special;

/// <summary>Presentation mode of <see cref="SpoilerDust"/>.</summary>
public enum SpoilerDustMode
{
    Inline,
    Card,
}

/// <summary>
/// Shimmering particle dust veil that conceals spoiler text or secrets until clicked,
/// scattering grains outward in a radial wave and optionally folding back when toggled.
/// </summary>
public sealed partial class SpoilerDust : Component
{
    private const double FrameDtSec = 1.0 / 60.0;
    private static readonly TimeSpan FrameInterval = TimeSpan.FromMilliseconds(16);

    private readonly State<bool> _revealed = new(false);
    private readonly Ref<Element> _boxRef = new();
    private readonly Ref<Element> _dustRef = new();

    private IDisposable? _timer;
    private TimeSpan _lastClock;
    private bool _hasLastClock;
    private double _timeSec;
    private double _wave = 0.0;
    private double _waveVel;
    private float _originX = 0.5f;
    private float _originY = 0.5f;

    public string Text { get; set; } = "The secret vault combination is 42-19-88, hidden behind the north portrait.";
    public string Hint { get; set; } = "Click to reveal spoiler";
    public string Label { get; set; } = "Hidden spoiler";
    public bool? IsRevealed { get; set; }
    public bool IsToggleable { get; set; } = true;
    public SpoilerDustMode Mode { get; set; } = SpoilerDustMode.Card;
    public int ParticleCount { get; set; } = 96;
    public Color? ParticleColor { get; set; }
    public bool AutoPlay { get; set; } = true;
    public Action<bool>? OnRevealedChanged { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnMount()
    {
        if (AutoPlay && !(IsRevealed ?? _revealed.Peek()) && ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full)
        {
            EnsureTimer();
        }
    }

    protected override void OnUnmount()
    {
        StopTimer();
    }

    private void StopTimer()
    {
        _timer?.Dispose();
        _timer = null;
        _hasLastClock = false;
    }

    private void InvalidateDust() => (_dustRef.Current as DrawingSurfaceElement)?.InvalidatePaint();

    private void EnsureTimer()
    {
        if (_timer is not null || !IsMounted || Root?.Clock is not { } clock) return;
        _lastClock = clock.Now;
        _hasLastClock = true;

        void ScheduleNext() => _timer = clock.Schedule(FrameInterval, OnFrame);

        void OnFrame()
        {
            _timer = null;
            if (!IsMounted || Root?.Clock is not { } clk) return;
            double dt = _hasLastClock ? (clk.Now - _lastClock).TotalSeconds : FrameDtSec;
            _lastClock = clk.Now;
            _hasLastClock = true;
            if (dt <= 0.0001 || dt > 0.1) dt = FrameDtSec;

            _timeSec += dt;
            bool rev = IsRevealed ?? _revealed.Peek();
            double target = rev ? 1.0 : 0.0;
            bool moving = ArcSpecialParts.StepSpring(ref _wave, ref _waveVel, target, dt, ArcMotionPresets.Smooth);
            InvalidateDust();

            bool fullMotion = ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full;
            if (moving || (!rev && AutoPlay && fullMotion)) ScheduleNext();
        }

        ScheduleNext();
    }

    private void Toggle(PointerEvent? e)
    {
        bool cur = IsRevealed ?? _revealed.Peek();
        if (cur && !IsToggleable) return;
        if (e is not null && _boxRef.Current is { } el)
        {
            var rect = el.BoundingRect;
            if (!rect.IsFinite || rect.Width <= 0f) rect = el.GetBoundingClientRect();
            if (rect.Width > 1f && rect.Height > 1f)
            {
                _originX = Math.Clamp((float)((e.Position.X - rect.Left) / rect.Width), 0f, 1f);
                _originY = Math.Clamp((float)((e.Position.Y - rect.Top) / rect.Height), 0f, 1f);
            }
        }
        bool next = !cur;
        _revealed.Value = next;
        if (ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full)
        {
            EnsureTimer();
        }
        else
        {
            _wave = next ? 1.0 : 0.0;
            InvalidateDust();
        }
        OnRevealedChanged?.Invoke(next);
    }

    protected override Node Build()
    {
        bool rev = IsRevealed ?? _revealed.Value;
        float surfaceH = Mode == SpoilerDustMode.Inline ? 40f : 96f;

        float surfaceW = Mode == SpoilerDustMode.Inline ? 280f : 380f;
        var dustCanvas = new DrawingSurface(PaintDust)
        {
            Ref = _dustRef,
            Width = surfaceW,
            Height = surfaceH,
            Class = "pointer-events-none absolute inset-0 h-full w-full",
        };

        var box = new Div
        {
            Ref = _boxRef,
            TabIndex = 0,
            Class = "relative overflow-hidden rounded-panel border border-border bg-surface-raised px-4 py-3 cursor-pointer select-none outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            Style = FormattableString.Invariant($"min-height: {surfaceH:0}px;"),
            OnPointerDown = e => Toggle(e),
            OnKeyDown = e =>
            {
                if (string.Equals(e.Key, "Enter", StringComparison.Ordinal) || string.Equals(e.Key, " ", StringComparison.Ordinal))
                {
                    e.PreventDefault();
                    Toggle(null);
                }
            },
            Children =
            [
                new UIText(Text)
                {
                    Class = "text-sm leading-relaxed text-foreground transition-opacity duration-300",
                    Style = rev ? "opacity: 1;" : "opacity: 0.08;",
                },
                dustCanvas,
                !rev
                    ? new Span(Hint)
                    {
                        Class = "pointer-events-none absolute bottom-2 right-2.5 rounded-pill bg-surface/85 px-2 py-0.5 text-[10px] font-medium text-secondary shadow-resting",
                    }
                    : new Span(IsToggleable ? "Click to hide" : "Revealed")
                    {
                        Class = "pointer-events-none absolute bottom-2 right-2.5 rounded-pill bg-accent-subtle px-2 py-0.5 text-[10px] font-medium text-accent",
                    },
            ],
        };
        box.Attributes["role"] = "button";
        box.Attributes["aria-label"] = Label;
        box.Attributes["aria-pressed"] = rev ? "true" : "false";
        box.Attributes["data-slot"] = "arc-spoiler-dust-veil";

        return ArcSpecialParts.Style(
            new Div
            {
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between gap-2",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex items-center gap-1.5 text-xs font-semibold text-foreground",
                                Children =
                                [
                                    ArcSpecialParts.Glyph(rev ? ArcIcons.Eye : ArcIcons.EyeOff, "size-3.5 text-accent"),
                                    new UIText(Label),
                                ],
                            },
                            new UIText(rev ? "Revealed" : "Concealed") { Class = "text-[11px] text-muted" },
                        ],
                    },
                    box,
                ],
            },
            "arc-spoiler-dust",
            "flex w-full max-w-md flex-col gap-2 rounded-surface border border-border bg-surface p-4 text-foreground shadow-resting",
            Class,
            Rest);
    }

    private void PaintDust(DrawingSurfacePaintContext ctx)
    {
        var dc = ctx.DrawingContext;
        var rect = ctx.ContentBox;
        var tokens = ArcThemeManager.Tokens;
        bool rev = IsRevealed ?? _revealed.Peek();
        bool fullMotion = ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full;
        double wave = fullMotion ? Math.Clamp(_wave, 0.0, 1.0) : (rev ? 1.0 : 0.0);
        if (wave >= 0.99) return;

        int count = Math.Clamp(ParticleCount, 24, 180);
        var baseColor = ParticleColor ?? tokens.Foreground;

        float veilAlpha = (float)(1.0 - wave);
        dc.FillRoundRect(
            new RoundRect(new Rect(0f, 0f, rect.Width, rect.Height), 10f),
            ArcSpecialParts.WithAlpha(tokens.SurfaceMuted, 0.88f * veilAlpha));

        float ox = _originX * rect.Width;
        float oy = _originY * rect.Height;
        float maxDist = MathF.Sqrt(rect.Width * rect.Width + rect.Height * rect.Height);

        for (int i = 0; i < count; i++)
        {
            uint h = (uint)(i * 2654435761u + 97u);
            float bx = ((h & 0xFFFFu) / 65535f) * rect.Width;
            float by = (((h >> 16) & 0xFFFFu) / 65535f) * rect.Height;
            float phase = (i % 19) * 0.37f;

            float driftX = MathF.Sin((float)_timeSec * 1.4f + phase) * 3.5f;
            float driftY = MathF.Cos((float)_timeSec * 1.1f + phase * 1.3f) * 2.5f;

            float dx = bx - ox;
            float dy = by - oy;
            float dist = MathF.Sqrt(dx * dx + dy * dy);
            float normDist = dist / MathF.Max(1f, maxDist);
            float localWave = Math.Clamp(((float)wave * 1.35f - normDist * 0.55f), 0f, 1f);

            float px = bx + driftX + dx * localWave * 0.45f;
            float py = by + driftY + dy * localWave * 0.45f - localWave * 10f;
            float shimmer = 0.45f + 0.55f * (0.5f + 0.5f * MathF.Sin((float)_timeSec * 3.2f + phase * 2f));
            float alpha = (1f - localWave) * shimmer * 0.78f;
            if (alpha <= 0.02f) continue;

            float r = (i % 3 == 0 ? 2.1f : 1.35f) * (1f - localWave * 0.4f);
            var col = (i % 7 == 0) ? tokens.Accent : baseColor;
            ArcSpecialParts.DrawCircle(dc, px, py, r, ArcSpecialParts.WithAlpha(col, alpha));
        }
    }
}
