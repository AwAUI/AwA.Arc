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

/// <summary>Display presentation mode of <see cref="TocProgress"/>.</summary>
public enum TocProgressDisplayMode
{
    Sidebar,
    Compact,
}

/// <summary>One heading entry inside <see cref="TocProgress"/>.</summary>
public sealed record TocProgressEntry(
    string Id,
    string Title,
    int Level = 2,
    double Position = 0.0);

/// <summary>
/// Table-of-contents reading progress rail: draws a continuous progress spine with a spring-animated
/// active section pill, remaining reading time, percentage readout, and clickable heading jumps.
/// </summary>
public sealed partial class TocProgress : Component
{
    private const double FrameDtSec = 1.0 / 60.0;
    private static readonly TimeSpan FrameInterval = TimeSpan.FromMilliseconds(16);
    private static readonly Stroke s_trackStroke = new(2.5f, StrokeCap.Round);
    private static readonly Stroke s_fillStroke = new(2.5f, StrokeCap.Round);

    private static readonly IReadOnlyList<TocProgressEntry> s_defaultEntries =
    [
        new("overview", "Overview", 2, 0.0),
        new("architecture", "Core architecture", 2, 0.22),
        new("motion-model", "Spring motion model", 3, 0.44),
        new("theming", "Semantic design tokens", 2, 0.68),
        new("accessibility", "Keyboard & reduced motion", 3, 0.88),
    ];

    private readonly State<int> _activeIndex = new(1);
    private readonly State<double> _progress = new(0.28);
    private readonly State<bool> _compactOpen = new(false);
    private readonly State<int> _displayPct = new(28);
    private readonly Ref<Element> _ringRef = new();
    private readonly Ref<Element> _railRef = new();

    private IDisposable? _timer;
    private TimeSpan _lastClock;
    private bool _hasLastClock;
    private double _springY = 1.0;
    private double _springYVel;
    private double _springProg = 0.28;
    private double _springProgVel;

    public string Title { get; set; } = "On this page";
    public IReadOnlyList<TocProgressEntry>? Entries { get; set; }
    public int? ActiveIndex { get; set; }
    public double? Progress { get; set; }
    public double ReadingTime { get; set; } = 6.0;
    public bool ShowsTimeLeft { get; set; } = true;
    public bool ShowsPercent { get; set; } = true;
    public TocProgressDisplayMode DisplayMode { get; set; } = TocProgressDisplayMode.Sidebar;
    public Action<int, TocProgressEntry>? OnActiveChanged { get; set; }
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

    private void InvalidateCanvases()
    {
        (_ringRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (_railRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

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

            double targetIdx = ActiveIndex ?? _activeIndex.Peek();
            double targetProg = Math.Clamp(Progress ?? _progress.Peek(), 0.0, 1.0);
            bool moving = false;
            moving |= ArcSpecialParts.StepSpring(ref _springY, ref _springYVel, targetIdx, dt, ArcMotionPresets.Snappy);
            moving |= ArcSpecialParts.StepSpring(ref _springProg, ref _springProgVel, targetProg, dt, ArcMotionPresets.Smooth);
            int pct = (int)Math.Round(Math.Clamp(_springProg, 0.0, 1.0) * 100.0);
            if (pct != _displayPct.Peek()) _displayPct.Value = pct;
            InvalidateCanvases();
            if (moving) ScheduleNext();
        }

        ScheduleNext();
    }

    private void SelectEntry(int idx, IReadOnlyList<TocProgressEntry> items)
    {
        if (idx < 0 || idx >= items.Count) return;
        _activeIndex.Value = idx;
        double pos = items[idx].Position > 0 || idx == 0
            ? Math.Clamp(items[idx].Position, 0.0, 1.0)
            : (items.Count > 1 ? idx / (double)(items.Count - 1) : 1.0);
        _progress.Value = pos;
        _compactOpen.Value = false;
        if (ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full)
        {
            EnsureTimer();
        }
        else
        {
            _springY = idx;
            _springProg = pos;
            _displayPct.Value = (int)Math.Round(pos * 100.0);
            InvalidateCanvases();
        }
        OnActiveChanged?.Invoke(idx, items[idx]);
    }

    protected override Node Build()
    {
        var items = Entries is { Count: > 0 } ? Entries : s_defaultEntries;
        int active = Math.Clamp(ActiveIndex ?? _activeIndex.Value, 0, items.Count - 1);
        double prog = Math.Clamp(Progress ?? _progress.Value, 0.0, 1.0);
        bool compactOpen = _compactOpen.Value;

        bool fullMotion = ArcThemeManager.MotionLevel == ArcMotionLevel.Full;
        int pct = fullMotion ? _displayPct.Value : (int)Math.Round(prog * 100.0);
        double visProgForText = pct / 100.0;
        double minsLeft = Math.Max(0.0, ReadingTime * (1.0 - visProgForText));
        string timeText = minsLeft < 0.5
            ? "Done"
            : FormattableString.Invariant($"{Math.Ceiling(minsLeft):0} min left");

        if (DisplayMode == TocProgressDisplayMode.Compact && !compactOpen)
        {
            var ring = new DrawingSurface(PaintCompactRing)
            {
                Ref = _ringRef,
                Width = 20f,
                Height = 20f,
                Style = "width: 20px; height: 20px;",
            };

            var pill = new UIButton
            {
                Class = "inline-flex items-center gap-2.5 rounded-pill border border-border bg-surface-raised px-3.5 py-2 text-xs font-medium text-foreground shadow-resting hover:bg-surface-muted cursor-pointer",
                OnClick = _ => _compactOpen.Value = true,
                Children =
                [
                    ring,
                    new UIText(items[active].Title) { Class = "font-semibold" },
                    new UIText(FormattableString.Invariant($"{pct}%")) { Class = "tabular-nums text-muted" },
                    ArcSpecialParts.Glyph(ArcIcons.ChevronDown, "size-3.5 text-muted"),
                ],
            };
            pill.Attributes["type"] = "button";
            pill.Attributes["data-slot"] = "arc-toc-progress-toggle";

            return ArcSpecialParts.Style(new Div { Children = [pill] }, "arc-toc-progress", "inline-flex", Class, Rest);
        }

        const float rowH = 30f;
        float railH = MathF.Max(60f, items.Count * rowH);
        var rail = new DrawingSurface(PaintRail)
        {
            Ref = _railRef,
            Width = 16f,
            Height = railH,
            Class = "shrink-0",
            Style = FormattableString.Invariant($"width: 16px; height: {railH:0}px;"),
        };

        var rowNodes = new NodeList(items.Count);
        for (int i = 0; i < items.Count; i++)
        {
            int idx = i;
            var entry = items[i];
            bool isActive = idx == active;
            string indent = entry.Level >= 3 ? "pl-3" : "pl-0";
            var btn = new UIButton
            {
                Key = entry.Id,
                Class = ArcSpecialParts.Cn(
                    "flex h-[30px] w-full items-center rounded-control px-2 text-left text-xs transition-colors cursor-pointer",
                    indent,
                    isActive ? "bg-accent-subtle font-semibold text-accent" : "text-secondary hover:bg-surface-muted hover:text-foreground"),
                OnClick = _ => SelectEntry(idx, items),
                Children = [new UIText(entry.Title) { Class = "truncate" }],
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["aria-current"] = isActive ? "true" : "false";
            btn.Attributes["data-slot"] = "arc-toc-progress-item";
            rowNodes.Add(btn);
        }

        var headerMeta = new NodeList(2);
        if (ShowsPercent)
        {
            headerMeta.Add(new Span(FormattableString.Invariant($"{pct}%"))
            {
                Class = "rounded-pill bg-accent-subtle px-2 py-0.5 text-[10px] font-semibold tabular-nums text-accent",
            });
        }
        if (ShowsTimeLeft)
        {
            headerMeta.Add(new UIText(timeText) { Class = "text-[11px] tabular-nums text-muted" });
        }

        var header = new Div
        {
            Class = "flex items-center justify-between gap-2 pb-2 border-b border-border-subtle",
            Children =
            [
                new Div
                {
                    Class = "flex items-center gap-1.5",
                    Children =
                    [
                        ArcSpecialParts.Glyph(ArcIcons.BookOpen, "size-3.5 text-muted"),
                        new UIText(Title) { Class = "text-xs font-semibold text-foreground" },
                    ],
                },
                new Div { Class = "flex items-center gap-1.5", Children = headerMeta },
            ],
        };

        var body = new Div
        {
            Class = "flex items-start gap-2 pt-2",
            Children =
            [
                rail,
                new Div { Class = "flex flex-1 flex-col", Children = rowNodes },
            ],
        };

        return ArcSpecialParts.Style(
            new Div { Children = [header, body] },
            "arc-toc-progress",
            "flex w-64 flex-col rounded-panel border border-border bg-surface p-3.5 text-foreground shadow-resting",
            Class,
            Rest);
    }

    private void PaintCompactRing(DrawingSurfacePaintContext ctx)
    {
        var dc = ctx.DrawingContext;
        var rect = ctx.ContentBox;
        var tokens = ArcThemeManager.Tokens;
        bool fullMotion = ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full;
        double prog = Math.Clamp(Progress ?? _progress.Peek(), 0.0, 1.0);
        double visProg = fullMotion ? Math.Clamp(_springProg, 0.0, 1.0) : prog;

        float cx = rect.Width * 0.5f;
        float cy = rect.Height * 0.5f;
        float r = MathF.Min(cx, cy) - 2f;
        ArcSpecialParts.StrokeCircle(dc, cx, cy, r, tokens.Border, s_trackStroke);
        if (visProg > 0.01)
        {
            var arc = ArcSpecialParts.BuildArcPath(cx, cy, r, -Math.PI * 0.5, Math.PI * 2.0 * visProg, 32);
            dc.StrokePath(arc, tokens.Accent, s_fillStroke);
        }
    }

    private void PaintRail(DrawingSurfacePaintContext ctx)
    {
        var dc = ctx.DrawingContext;
        var rect = ctx.ContentBox;
        var tokens = ArcThemeManager.Tokens;
        var items = Entries is { Count: > 0 } ? Entries : s_defaultEntries;
        int active = Math.Clamp(ActiveIndex ?? _activeIndex.Peek(), 0, items.Count - 1);
        double prog = Math.Clamp(Progress ?? _progress.Peek(), 0.0, 1.0);
        bool fullMotion = ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full;
        double visIdx = fullMotion ? _springY : active;
        double visProg = fullMotion ? Math.Clamp(_springProg, 0.0, 1.0) : prog;

        const float rowH = 30f;
        float x = rect.Width * 0.5f;
        float top = 8f;
        float bottom = rect.Height - 8f;
        float span = MathF.Max(1f, bottom - top);
        dc.DrawLine(new Point(x, top), new Point(x, bottom), tokens.Border, s_trackStroke);
        float fillEnd = top + span * (float)visProg;
        dc.DrawLine(new Point(x, top), new Point(x, fillEnd), tokens.Accent, s_fillStroke);

        float markerY = Math.Clamp((float)(visIdx * rowH + rowH * 0.5), top, bottom);
        ArcSpecialParts.DrawCircle(dc, x, markerY, 4.5f, tokens.Accent);
        ArcSpecialParts.DrawCircle(dc, x, markerY, 2f, tokens.Surface);
    }
}
