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

/// <summary>One page inside a <see cref="PageCurl"/> booklet.</summary>
public sealed record PageCurlPage(
    string Title,
    string Subtitle,
    string Body,
    string Folio);

/// <summary>
/// Interactive two-page spread with a custom vector-rendered curled bottom-right corner, drag-to-turn
/// physics, underside sheen gradient, cast page shadow, and keyboard / button navigation.
/// </summary>
public sealed partial class PageCurl : Component
{
    private const double FrameDtSec = 1.0 / 60.0;
    private static readonly TimeSpan FrameInterval = TimeSpan.FromMilliseconds(16);
    private static readonly Stroke s_spineStroke = new(1f);

    private static readonly IReadOnlyList<PageCurlPage> s_defaultPages =
    [
        new("Chapter I", "Field Notes on Paper", "Every fold catches ambient light differently along its crease. Drag the bottom-right corner or click to turn the spread.", "01"),
        new("Chapter II", "Spring Geometry", "A damped harmonic oscillator keeps momentum across interruptions so half-turned sheets snap cleanly back into place.", "02"),
        new("Chapter III", "Typography & Margin", "Generous leading and crisp folios anchor the eye even while the corner curls away to reveal what follows.", "03"),
        new("Chapter IV", "Ink & Grain", "Subtle elevation cues and a soft gutter shadow separate left and right leaves without heavy borders.", "04"),
        new("Chapter V", "Colophon", "Typeset in semantic Arc tokens for light and dark surfaces, ready for touch, mouse, and keyboard.", "05"),
        new("Chapter VI", "Endpaper", "Reach the final spread and flip backwards at any time to revisit earlier notes.", "06"),
    ];

    private readonly State<int> _spread = new(0);
    private readonly State<bool> _dragging = new(false);
    private readonly Ref<Element> _bookRef = new();
    private readonly Ref<Element> _curlRef = new();

    private IDisposable? _timer;
    private TimeSpan _lastClock;
    private bool _hasLastClock;
    private double _curl = 0.14;
    private double _curlVel;
    private double _curlTarget = 0.14;

    public IReadOnlyList<PageCurlPage>? Pages { get; set; }
    public int? Spread { get; set; }
    public bool Tease { get; set; } = true;
    public bool ShowControls { get; set; } = true;
    public string Label { get; set; } = "Interactive booklet";
    public Action<int>? OnSpreadChanged { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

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

    private void InvalidateCurl() => (_curlRef.Current as DrawingSurfaceElement)?.InvalidatePaint();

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

            bool moving = ArcSpecialParts.StepSpring(ref _curl, ref _curlVel, _curlTarget, dt, ArcMotionPresets.Morph);
            InvalidateCurl();
            if (moving) ScheduleNext();
        }

        ScheduleNext();
    }

    private void AnimateCurlTo(double target)
    {
        _curlTarget = Math.Clamp(target, 0.0, 1.0);
        if (ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full)
        {
            EnsureTimer();
        }
        else
        {
            _curl = _curlTarget;
            InvalidateCurl();
        }
    }

    private void GoToSpread(int next, int maxSpread)
    {
        int clamped = Math.Clamp(next, 0, maxSpread);
        if (clamped == _spread.Peek())
        {
            AnimateCurlTo(Tease ? 0.14 : 0.0);
            return;
        }
        _spread.Value = clamped;
        _curl = 0.85;
        AnimateCurlTo(Tease && clamped < maxSpread ? 0.14 : 0.0);
        OnSpreadChanged?.Invoke(clamped);
    }

    protected override Node Build()
    {
        var pages = Pages is { Count: > 0 } ? Pages : s_defaultPages;
        int spreadCount = Math.Max(1, (pages.Count + 1) / 2);
        int curSpread = Math.Clamp(Spread ?? _spread.Value, 0, spreadCount - 1);
        bool dragging = _dragging.Value;

        var leftPage = pages[curSpread * 2];
        var rightPage = curSpread * 2 + 1 < pages.Count ? pages[curSpread * 2 + 1] : null;
        bool canNext = curSpread < spreadCount - 1;
        bool canPrev = curSpread > 0;

        var curlOverlay = new DrawingSurface(PaintCurl)
        {
            Ref = _curlRef,
            Width = 520f,
            Height = 260f,
            Class = "pointer-events-none absolute inset-0 h-full w-full",
        };

        var bookSurface = new Div
        {
            Ref = _bookRef,
            TabIndex = 0,
            Class = "relative grid w-full grid-cols-2 overflow-hidden rounded-panel border border-border bg-surface-raised shadow-raised select-none cursor-grab outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            Style = "min-height: 260px;",
            OnPointerEnter = _ =>
            {
                if (canNext && !_dragging.Peek()) AnimateCurlTo(0.24);
            },
            OnPointerLeave = _ =>
            {
                if (_dragging.Peek())
                {
                    _dragging.Value = false;
                }
                AnimateCurlTo(Tease && canNext ? 0.14 : 0.0);
            },
            OnPointerDown = e =>
            {
                if (!canNext) return;
                _dragging.Value = true;
                UpdateDragCurl(e);
            },
            OnPointerMove = e =>
            {
                if (!_dragging.Peek() || !canNext) return;
                UpdateDragCurl(e);
            },
            OnPointerUp = _ =>
            {
                if (!_dragging.Peek()) return;
                _dragging.Value = false;
                if (_curl >= 0.42 && canNext) GoToSpread(curSpread + 1, spreadCount - 1);
                else AnimateCurlTo(Tease && canNext ? 0.14 : 0.0);
            },
            OnKeyDown = e =>
            {
                if (string.Equals(e.Key, "ArrowRight", StringComparison.Ordinal) && canNext)
                {
                    e.PreventDefault();
                    GoToSpread(curSpread + 1, spreadCount - 1);
                }
                else if (string.Equals(e.Key, "ArrowLeft", StringComparison.Ordinal) && canPrev)
                {
                    e.PreventDefault();
                    GoToSpread(curSpread - 1, spreadCount - 1);
                }
            },
            Children =
            [
                BuildPageLeaf(leftPage),
                rightPage is not null ? BuildPageLeaf(rightPage) : new Div { Class = "p-6 bg-surface-muted/30" },
                curlOverlay,
            ],
        };
        bookSurface.Attributes["aria-label"] = Label;
        bookSurface.Attributes["data-slot"] = "arc-page-curl-book";
        bookSurface.Attributes["data-dragging"] = dragging ? "true" : "false";

        var rootChildren = new NodeList(2) { bookSurface };
        if (ShowControls)
        {
            var prevBtn = new UIButton
            {
                Class = ArcSpecialParts.Cn(
                    "inline-flex items-center gap-1 rounded-control border border-border bg-surface px-3 py-1.5 text-xs font-medium transition-colors",
                    canPrev ? "text-foreground hover:bg-surface-muted cursor-pointer" : "opacity-40 cursor-not-allowed"),
                OnClick = _ => { if (canPrev) GoToSpread(curSpread - 1, spreadCount - 1); },
                Children = [ArcSpecialParts.Glyph(ArcIcons.ChevronLeft, "size-3.5"), new UIText("Previous")],
            };
            prevBtn.Attributes["type"] = "button";
            prevBtn.Attributes["data-slot"] = "arc-page-curl-prev";

            var nextBtn = new UIButton
            {
                Class = ArcSpecialParts.Cn(
                    "inline-flex items-center gap-1 rounded-control border border-border bg-surface px-3 py-1.5 text-xs font-medium transition-colors",
                    canNext ? "text-foreground hover:bg-surface-muted cursor-pointer" : "opacity-40 cursor-not-allowed"),
                OnClick = _ => { if (canNext) GoToSpread(curSpread + 1, spreadCount - 1); },
                Children = [new UIText("Next"), ArcSpecialParts.Glyph(ArcIcons.ChevronRight, "size-3.5")],
            };
            nextBtn.Attributes["type"] = "button";
            nextBtn.Attributes["data-slot"] = "arc-page-curl-next";

            rootChildren.Add(new Div
            {
                Class = "flex items-center justify-between gap-2 pt-1",
                Children =
                [
                    prevBtn,
                    new UIText(FormattableString.Invariant($"Spread {curSpread + 1} of {spreadCount} · Drag corner to peel"))
                    {
                        Class = "text-xs tabular-nums text-muted",
                    },
                    nextBtn,
                ],
            });
        }

        return ArcSpecialParts.Style(
            new Div { Children = rootChildren },
            "arc-page-curl",
            "flex w-full max-w-xl flex-col gap-3 rounded-surface border border-border bg-surface p-4 text-foreground shadow-resting",
            Class,
            Rest);
    }

    private void PaintCurl(DrawingSurfacePaintContext ctx)
    {
        var dc = ctx.DrawingContext;
        var rect = ctx.ContentBox;
        var tokens = ArcThemeManager.Tokens;
        var pages = Pages is { Count: > 0 } ? Pages : s_defaultPages;
        int spreadCount = Math.Max(1, (pages.Count + 1) / 2);
        int curSpread = Math.Clamp(Spread ?? _spread.Peek(), 0, spreadCount - 1);
        bool canNext = curSpread < spreadCount - 1;
        float curlFrac = canNext ? (float)Math.Clamp(_curl, 0.0, 1.0) : 0f;

        float midX = rect.Width * 0.5f;
        var gutterBrush = new LinearGradientBrush(
            new Point(midX - 18f, 0f),
            new Point(midX + 18f, 0f),
            [
                new GradientStop(0f, ArcSpecialParts.WithAlpha(tokens.Foreground, 0f)),
                new GradientStop(0.5f, ArcSpecialParts.WithAlpha(tokens.Foreground, tokens.IsDark ? 0.25f : 0.09f)),
                new GradientStop(1f, ArcSpecialParts.WithAlpha(tokens.Foreground, 0f)),
            ]);
        dc.FillRect(new Rect(midX - 18f, 0f, 36f, rect.Height), gutterBrush);
        dc.DrawLine(new Point(midX, 0f), new Point(midX, rect.Height), tokens.BorderSubtle, s_spineStroke);

        if (curlFrac <= 0.01f) return;

        float maxCurl = MathF.Min(rect.Width * 0.45f, rect.Height * 0.85f);
        float size = 18f + curlFrac * maxCurl;
        float x1 = rect.Width;
        float y1 = rect.Height;
        float x0 = MathF.Max(midX + 6f, x1 - size);
        float y0 = MathF.Max(6f, y1 - size);

        var underPb = new PathBuilder();
        underPb.MoveTo(x0, y1);
        underPb.LineTo(x1, y0);
        underPb.LineTo(x1, y1);
        underPb.Close();
        dc.FillPath(underPb.ToPath(), tokens.SurfaceMuted);

        var shadowPb = new PathBuilder();
        shadowPb.MoveTo(x0 - 8f, y1);
        shadowPb.LineTo(x1, y0 - 8f);
        shadowPb.LineTo(x1, y0);
        shadowPb.LineTo(x0, y1);
        shadowPb.Close();
        dc.FillPath(shadowPb.ToPath(), ArcSpecialParts.WithAlpha(tokens.Foreground, tokens.IsDark ? 0.28f : 0.12f));

        var flapTri = new PathBuilder();
        flapTri.MoveTo(x0, y1);
        flapTri.LineTo(x1, y0);
        flapTri.LineTo(x0 + (x1 - x0) * 0.12f, y0 + (y1 - y0) * 0.12f);
        flapTri.Close();

        var sheenBrush = new LinearGradientBrush(
            new Point(x0, y0),
            new Point(x1, y1),
            [
                new GradientStop(0f, tokens.SurfaceRaised),
                new GradientStop(0.55f, ArcSpecialParts.LerpColor(tokens.SurfaceRaised, tokens.Border, 0.35f)),
                new GradientStop(1f, tokens.Surface),
            ]);
        dc.FillPath(flapTri.ToPath(), sheenBrush);
        dc.StrokePath(flapTri.ToPath(), tokens.Border, s_spineStroke);
    }

    private void UpdateDragCurl(PointerEvent e)
    {
        if (_bookRef.Current is not { } el) return;
        var rect = el.BoundingRect;
        if (!rect.IsFinite || rect.Width <= 0f) rect = el.GetBoundingClientRect();
        if (rect.Width <= 1f) return;
        double relX = Math.Clamp((rect.Right - e.Position.X) / (rect.Width * 0.65), 0.0, 1.0);
        _curl = relX;
        _curlTarget = relX;
        InvalidateCurl();
    }

    private static Node BuildPageLeaf(PageCurlPage page)
        => new Div
        {
            Class = "flex flex-col justify-between gap-4 p-6",
            Children =
            [
                new Div
                {
                    Class = "flex flex-col gap-1.5",
                    Children =
                    [
                        new UIText(page.Title) { Class = "text-[11px] font-semibold uppercase tracking-wider text-accent" },
                        new UIText(page.Subtitle) { Class = "text-base font-semibold text-foreground" },
                        new UIText(page.Body) { Class = "mt-1 text-xs leading-relaxed text-secondary" },
                    ],
                },
                new UIText(page.Folio) { Class = "text-[11px] font-mono tabular-nums text-muted" },
            ],
        };
}
