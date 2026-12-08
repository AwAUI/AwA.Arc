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

/// <summary>An integration item orbiting inside <see cref="OrbitLogos"/>.</summary>
public sealed record OrbitLogo(
    string Id,
    string Name,
    string Monogram,
    string Category,
    string Description,
    bool Connected = false,
    int Ring = 0,
    Color? Color = null);

/// <summary>
/// Dual-ring integrations orbit: brand badges rotate smoothly on inner and outer rings around a central hub,
/// pause on hover, filter by category chip, and open a connected detail card with accent tether.
/// </summary>
public sealed partial class OrbitLogos : Component
{
    private const double FrameDtSec = 1.0 / 60.0;
    private static readonly TimeSpan FrameInterval = TimeSpan.FromMilliseconds(16);
    private static readonly Stroke s_ringStroke = new(1.2f);
    private static readonly Stroke s_connectorStroke = new(2f, StrokeCap.Round);

    private static readonly IReadOnlyList<OrbitLogo> s_defaultLogos =
    [
        new("github", "GitHub", "GH", "Engineering", "Sync pull requests, checks, and release tags directly to workspaces.", true, 0),
        new("figma", "Figma", "FG", "Design", "Inspect frames, design tokens, and component variants inline.", true, 0),
        new("linear", "Linear", "LN", "Engineering", "Link issues and cycle milestones with bi-directional status updates.", false, 0),
        new("postgres", "Postgres", "PG", "Data", "Query live snapshots and stream schema diffs safely.", true, 1),
        new("slack", "Slack", "SL", "Ops", "Route deployment approvals and alert digests to channels.", false, 1),
        new("vercel", "Vercel", "VC", "Ops", "Preview branch deployments and inspect edge logs in one click.", true, 1),
        new("stripe", "Stripe", "ST", "Data", "Reconcile subscriptions, invoices, and webhook events.", false, 1),
        new("notion", "Notion", "NT", "Design", "Mirror architecture specs and meeting notes automatically.", false, 1),
    ];

    private readonly State<string?> _selectedId = new("github");
    private readonly State<string> _category = new("All");
    private readonly State<HashSet<string>> _connected = new(() => new HashSet<string>(StringComparer.Ordinal) { "github", "figma", "postgres", "vercel" });
    private readonly Ref<Element> _stageRef = new();
    private readonly Ref<Element> _canvasRef = new();

    private IDisposable? _timer;
    private TimeSpan _lastClock;
    private bool _hasLastClock;
    private bool _hovering;
    private int _hoveredIndex = -1;
    private double _innerAngle;
    private double _outerAngle = 0.5;

    public string Label { get; set; } = "Integrations";
    public string CenterLabel { get; set; } = "Arc";
    public string AllLabel { get; set; } = "All";
    public IReadOnlyList<OrbitLogo>? Logos { get; set; }
    public string? SelectedId { get; set; }
    public double Speed { get; set; } = 1.0;
    public bool IsPaused { get; set; }
    public bool AutoPlay { get; set; } = true;
    public Action<OrbitLogo>? OnSelect { get; set; }
    public Action<OrbitLogo, bool>? OnConnect { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnMount()
    {
        if (AutoPlay && !IsPaused && Speed > 0.0 && ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full)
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

    private void InvalidateCanvas() => (_canvasRef.Current as DrawingSurfaceElement)?.InvalidatePaint();

    private void EnsureTimer()
    {
        if (_timer is not null || !IsMounted || Root?.Clock is not { } clock) return;
        if (!AutoPlay || IsPaused || _hovering || Speed <= 0.0 || ArcThemeManager.Peek().MotionLevel != ArcMotionLevel.Full) return;
        _lastClock = clock.Now;
        _hasLastClock = true;

        void ScheduleNext() => _timer = clock.Schedule(FrameInterval, OnFrame);

        void OnFrame()
        {
            _timer = null;
            if (!IsMounted || Root?.Clock is not { } clk) return;
            if (!AutoPlay || IsPaused || _hovering || Speed <= 0.0 || ArcThemeManager.Peek().MotionLevel != ArcMotionLevel.Full) return;
            double dt = _hasLastClock ? (clk.Now - _lastClock).TotalSeconds : FrameDtSec;
            _lastClock = clk.Now;
            _hasLastClock = true;
            if (dt <= 0.0001 || dt > 0.1) dt = FrameDtSec;

            _innerAngle += dt * (Math.PI * 2.0 / 64.0) * Speed;
            _outerAngle -= dt * (Math.PI * 2.0 / 88.0) * Speed;
            InvalidateCanvas();
            ScheduleNext();
        }

        ScheduleNext();
    }

    protected override Node Build()
    {
        var logos = Logos is { Count: > 0 } ? Logos : s_defaultLogos;
        string? selId = SelectedId ?? _selectedId.Value;
        string activeCat = _category.Value;
        var connectedSet = _connected.Value;

        var categories = new List<string> { AllLabel };
        for (int i = 0; i < logos.Count; i++)
        {
            if (!categories.Contains(logos[i].Category)) categories.Add(logos[i].Category);
        }

        OrbitLogo? selected = null;
        int selectedIndex = -1;
        for (int i = 0; i < logos.Count; i++)
        {
            if (string.Equals(logos[i].Id, selId, StringComparison.Ordinal))
            {
                selected = logos[i];
                selectedIndex = i;
                break;
            }
        }

        const float stageSize = 260f;
        const float cx = stageSize * 0.5f;
        const float cy = stageSize * 0.5f;

        var canvas = new DrawingSurface(PaintOrbit)
        {
            Ref = _canvasRef,
            Width = stageSize,
            Height = stageSize,
            Style = FormattableString.Invariant($"width: {stageSize:0}px; height: {stageSize:0}px;"),
        };

        var stage = new Div
        {
            Ref = _stageRef,
            Class = "relative shrink-0 select-none cursor-pointer",
            Style = FormattableString.Invariant($"width: {stageSize:0}px; height: {stageSize:0}px;"),
            OnPointerEnter = _ =>
            {
                _hovering = true;
                StopTimer();
            },
            OnPointerMove = e =>
            {
                int hit = HitTestLogo(e, logos, stageSize);
                if (hit != _hoveredIndex)
                {
                    _hoveredIndex = hit;
                    InvalidateCanvas();
                }
            },
            OnPointerLeave = _ =>
            {
                _hovering = false;
                if (_hoveredIndex != -1)
                {
                    _hoveredIndex = -1;
                    InvalidateCanvas();
                }
                EnsureTimer();
            },
            OnClick = e =>
            {
                int hit = HitTestLogo(e, logos, stageSize);
                if (hit >= 0 && hit < logos.Count)
                {
                    _selectedId.Value = logos[hit].Id;
                    OnSelect?.Invoke(logos[hit]);
                    InvalidateCanvas();
                }
            },
            Children =
            [
                canvas,
                new Div
                {
                    Class = "pointer-events-none absolute flex size-11 items-center justify-center rounded-pill bg-accent text-xs font-bold text-accent-foreground shadow-raised",
                    Style = FormattableString.Invariant($"left: {cx - 22f:0.#}px; top: {cy - 22f:0.#}px;"),
                    Children = [new UIText(CenterLabel)],
                },
            ],
        };

        var chips = new NodeList(categories.Count);
        for (int i = 0; i < categories.Count; i++)
        {
            string cat = categories[i];
            bool isAct = string.Equals(cat, activeCat, StringComparison.Ordinal);
            var chip = new UIButton
            {
                Key = cat,
                Class = ArcSpecialParts.Cn(
                    "rounded-pill border px-2.5 py-1 text-[11px] font-medium transition-colors cursor-pointer",
                    isAct ? "border-accent bg-accent text-accent-foreground" : "border-border bg-surface text-secondary hover:bg-surface-muted"),
                OnClick = _ => _category.Value = cat,
                Children = [new UIText(cat)],
            };
            chip.Attributes["type"] = "button";
            chip.Attributes["data-slot"] = "arc-orbit-logos-chip";
            chips.Add(chip);
        }

        Node detailCard;
        if (selected is not null)
        {
            bool isConn = connectedSet.Contains(selected.Id);
            var connBtn = new UIButton
            {
                Class = ArcSpecialParts.Cn(
                    "inline-flex items-center gap-1.5 rounded-control px-3 py-1.5 text-xs font-semibold transition-colors cursor-pointer",
                    isConn ? "border border-border bg-surface-muted text-foreground hover:bg-surface" : "bg-accent text-accent-foreground hover:opacity-90"),
                OnClick = _ =>
                {
                    var next = new HashSet<string>(connectedSet, StringComparer.Ordinal);
                    bool nowConnected;
                    if (next.Contains(selected.Id)) { next.Remove(selected.Id); nowConnected = false; }
                    else { next.Add(selected.Id); nowConnected = true; }
                    _connected.Value = next;
                    OnConnect?.Invoke(selected, nowConnected);
                },
                Children =
                [
                    ArcSpecialParts.Glyph(isConn ? ArcIcons.Check : ArcIcons.Link2, "size-3.5"),
                    new UIText(isConn ? "Connected" : "Connect"),
                ],
            };
            connBtn.Attributes["type"] = "button";
            connBtn.Attributes["data-slot"] = "arc-orbit-logos-connect";

            var prevBtn = new UIButton
            {
                Class = "inline-flex size-7 items-center justify-center rounded-control border border-border bg-surface text-secondary hover:bg-surface-muted cursor-pointer",
                OnClick = _ =>
                {
                    int prev = (selectedIndex - 1 + logos.Count) % logos.Count;
                    _selectedId.Value = logos[prev].Id;
                    OnSelect?.Invoke(logos[prev]);
                },
                Children = [ArcSpecialParts.Glyph(ArcIcons.ChevronLeft, "size-3.5")],
            };
            prevBtn.Attributes["type"] = "button";

            var nextBtn = new UIButton
            {
                Class = "inline-flex size-7 items-center justify-center rounded-control border border-border bg-surface text-secondary hover:bg-surface-muted cursor-pointer",
                OnClick = _ =>
                {
                    int nxt = (selectedIndex + 1) % logos.Count;
                    _selectedId.Value = logos[nxt].Id;
                    OnSelect?.Invoke(logos[nxt]);
                },
                Children = [ArcSpecialParts.Glyph(ArcIcons.ChevronRight, "size-3.5")],
            };
            nextBtn.Attributes["type"] = "button";

            detailCard = new Div
            {
                Class = "flex flex-1 flex-col justify-between gap-3 rounded-panel border border-border bg-surface-raised p-4 shadow-resting",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-col gap-2",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex items-center justify-between gap-2",
                                Children =
                                [
                                    new UIText(selected.Name) { Class = "text-sm font-semibold text-foreground" },
                                    new Span(selected.Category) { Class = "rounded-pill bg-surface-muted px-2 py-0.5 text-[10px] font-medium text-secondary" },
                                ],
                            },
                            new UIText(selected.Description) { Class = "text-xs leading-relaxed text-secondary" },
                        ],
                    },
                    new Div
                    {
                        Class = "flex items-center justify-between gap-2 pt-2 border-t border-border-subtle",
                        Children =
                        [
                            connBtn,
                            new Div { Class = "flex items-center gap-1", Children = [prevBtn, nextBtn] },
                        ],
                    },
                ],
            };
        }
        else
        {
            detailCard = new Div
            {
                Class = "flex flex-1 flex-col justify-center gap-1 rounded-panel border border-border-subtle bg-surface-muted/40 p-4",
                Children =
                [
                    new UIText(Label) { Class = "text-sm font-semibold text-foreground" },
                    new UIText("Select any orbiting logo to inspect and connect.") { Class = "text-xs text-muted" },
                ],
            };
        }

        return ArcSpecialParts.Style(
            new Div
            {
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-wrap items-center justify-between gap-2",
                        Children =
                        [
                            new UIText(Label) { Class = "text-sm font-semibold text-foreground" },
                            new Div { Class = "flex flex-wrap items-center gap-1.5", Children = chips },
                        ],
                    },
                    new Div
                    {
                        Class = "flex flex-wrap items-center gap-5",
                        Children = [stage, detailCard],
                    },
                ],
            },
            "arc-orbit-logos",
            "flex w-full flex-col gap-4 rounded-surface border border-border bg-surface p-5 text-foreground shadow-resting",
            Class,
            Rest);
    }

    private (OrbitLogo Logo, float X, float Y, int Index)[] ComputePositions(IReadOnlyList<OrbitLogo> logos, float stageSize)
    {
        float cx = stageSize * 0.5f;
        float cy = stageSize * 0.5f;
        const float rInner = 58f;
        const float rOuter = 104f;

        var inner = new List<(OrbitLogo Logo, int Index)>();
        var outer = new List<(OrbitLogo Logo, int Index)>();
        for (int i = 0; i < logos.Count; i++)
        {
            if (logos[i].Ring == 0) inner.Add((logos[i], i));
            else outer.Add((logos[i], i));
        }
        if (inner.Count == 0 && outer.Count > 0)
        {
            inner.Add(outer[0]);
            outer.RemoveAt(0);
        }

        var positions = new (OrbitLogo Logo, float X, float Y, int Index)[logos.Count];
        for (int i = 0; i < inner.Count; i++)
        {
            double ang = _innerAngle + i * (Math.PI * 2.0 / inner.Count);
            positions[inner[i].Index] = (inner[i].Logo, cx + (float)Math.Cos(ang) * rInner, cy + (float)Math.Sin(ang) * rInner, inner[i].Index);
        }
        for (int i = 0; i < outer.Count; i++)
        {
            double ang = _outerAngle + i * (Math.PI * 2.0 / outer.Count);
            positions[outer[i].Index] = (outer[i].Logo, cx + (float)Math.Cos(ang) * rOuter, cy + (float)Math.Sin(ang) * rOuter, outer[i].Index);
        }
        return positions;
    }

    private int HitTestLogo(PointerEvent e, IReadOnlyList<OrbitLogo> logos, float stageSize)
    {
        if (_stageRef.Current is not { } el) return -1;
        var rect = el.BoundingRect;
        if (!rect.IsFinite || rect.Width <= 0f) rect = el.GetBoundingClientRect();
        if (rect.Width <= 1f || rect.Height <= 1f) return -1;
        float mx = (float)((e.Position.X - rect.Left) * (stageSize / rect.Width));
        float my = (float)((e.Position.Y - rect.Top) * (stageSize / rect.Height));
        var positions = ComputePositions(logos, stageSize);
        int best = -1;
        float bestD2 = 24f * 24f;
        for (int i = 0; i < positions.Length; i++)
        {
            float dx = mx - positions[i].X;
            float dy = my - positions[i].Y;
            float d2 = dx * dx + dy * dy;
            if (d2 < bestD2)
            {
                bestD2 = d2;
                best = positions[i].Index;
            }
        }
        return best;
    }

    private void PaintOrbit(DrawingSurfacePaintContext ctx)
    {
        var dc = ctx.DrawingContext;
        var rect = ctx.ContentBox;
        var tokens = ArcThemeManager.Tokens;
        var logos = Logos is { Count: > 0 } ? Logos : s_defaultLogos;
        string? selId = SelectedId ?? _selectedId.Peek();
        string activeCat = _category.Peek();

        float stageSize = MathF.Min(rect.Width, rect.Height);
        float cx = rect.Width * 0.5f;
        float cy = rect.Height * 0.5f;
        const float rInner = 58f;
        const float rOuter = 104f;

        var positions = ComputePositions(logos, stageSize);
        int selectedIndex = -1;
        for (int i = 0; i < logos.Count; i++)
        {
            if (string.Equals(logos[i].Id, selId, StringComparison.Ordinal))
            {
                selectedIndex = i;
                break;
            }
        }

        ArcSpecialParts.StrokeCircle(dc, cx, cy, rInner, tokens.Border, s_ringStroke);
        ArcSpecialParts.StrokeCircle(dc, cx, cy, rOuter, tokens.BorderSubtle, s_ringStroke);

        if (selectedIndex >= 0 && selectedIndex < positions.Length)
        {
            var sel = positions[selectedIndex];
            dc.DrawLine(new Point(cx, cy), new Point(sel.X, sel.Y), tokens.Accent, s_connectorStroke);
            ArcSpecialParts.DrawCircle(dc, sel.X, sel.Y, 24f, ArcSpecialParts.WithAlpha(tokens.Accent, 0.16f));
        }

        ArcSpecialParts.DrawCircle(dc, cx, cy, 25f, tokens.AccentSubtle);
        ArcSpecialParts.StrokeCircle(dc, cx, cy, 25f, tokens.Accent, s_connectorStroke);

        var shadowBlack = Color.FromRgba(0, 0, 0, 255);
        for (int i = 0; i < positions.Length; i++)
        {
            var (logo, px, py, idx) = positions[i];
            bool isSel = idx == selectedIndex;
            bool isHov = idx == _hoveredIndex;
            bool matchesCat = string.Equals(activeCat, AllLabel, StringComparison.Ordinal) ||
                              string.Equals(logo.Category, activeCat, StringComparison.Ordinal);
            float alpha = matchesCat ? 1f : 0.35f;
            float r = isSel ? 19.5f : (isHov ? 18.5f : 17.5f);
            var tint = ArcSpecialParts.SeriesColor(tokens, idx, logo.Color);

            ArcSpecialParts.DrawCircle(dc, px, py + 1.5f, r, ArcSpecialParts.WithAlpha(shadowBlack, 0.14f * alpha));
            ArcSpecialParts.DrawCircle(dc, px, py, r, ArcSpecialParts.WithAlpha(isSel ? tokens.SurfaceRaised : tokens.Surface, alpha));
            ArcSpecialParts.DrawCircle(dc, px, py, r - 3.5f, ArcSpecialParts.WithAlpha(tint, 0.14f * alpha));
            ArcSpecialParts.StrokeCircle(
                dc,
                px,
                py,
                r,
                ArcSpecialParts.WithAlpha(isSel ? tokens.Accent : tokens.Border, alpha),
                isSel ? s_connectorStroke : s_ringStroke);

            DrawMonogram(dc, logo.Monogram, px, py, ArcSpecialParts.WithAlpha(tint, alpha));
        }
    }

    private static void DrawMonogram(DrawingContext dc, string monogram, float cx, float cy, Color color)
    {
        if (string.IsNullOrEmpty(monogram)) return;
        string upper = monogram.ToUpperInvariant();
        int count = Math.Min(upper.Length, 2);
        const float cell = 1.65f;
        float glyphW = 5f * cell;
        float gap = 2.2f;
        float totalW = count * glyphW + (count - 1) * gap;
        float startX = cx - totalW * 0.5f;
        float startY = cy - (7f * cell) * 0.5f;

        for (int ci = 0; ci < count; ci++)
        {
            var rows = GetGlyph5x7(upper[ci]);
            float gx = startX + ci * (glyphW + gap);
            for (int r = 0; r < 7; r++)
            {
                int mask = rows[r];
                for (int c = 0; c < 5; c++)
                {
                    if ((mask & (1 << (4 - c))) == 0) continue;
                    dc.FillRect(new Rect(gx + c * cell, startY + r * cell, cell * 0.95f, cell * 0.95f), color);
                }
            }
        }
    }

    private static ReadOnlySpan<byte> GetGlyph5x7(char ch) => ch switch
    {
        'A' => [0x0E, 0x11, 0x11, 0x1F, 0x11, 0x11, 0x11],
        'B' => [0x1E, 0x11, 0x11, 0x1E, 0x11, 0x11, 0x1E],
        'C' => [0x0E, 0x11, 0x10, 0x10, 0x10, 0x11, 0x0E],
        'D' => [0x1C, 0x12, 0x11, 0x11, 0x11, 0x12, 0x1C],
        'E' => [0x1F, 0x10, 0x10, 0x1E, 0x10, 0x10, 0x1F],
        'F' => [0x1F, 0x10, 0x10, 0x1E, 0x10, 0x10, 0x10],
        'G' => [0x0E, 0x11, 0x10, 0x17, 0x11, 0x11, 0x0F],
        'H' => [0x11, 0x11, 0x11, 0x1F, 0x11, 0x11, 0x11],
        'I' => [0x0E, 0x04, 0x04, 0x04, 0x04, 0x04, 0x0E],
        'J' => [0x07, 0x02, 0x02, 0x02, 0x12, 0x12, 0x0C],
        'K' => [0x11, 0x12, 0x14, 0x18, 0x14, 0x12, 0x11],
        'L' => [0x10, 0x10, 0x10, 0x10, 0x10, 0x10, 0x1F],
        'M' => [0x11, 0x1B, 0x15, 0x15, 0x11, 0x11, 0x11],
        'N' => [0x11, 0x19, 0x15, 0x13, 0x11, 0x11, 0x11],
        'O' => [0x0E, 0x11, 0x11, 0x11, 0x11, 0x11, 0x0E],
        'P' => [0x1E, 0x11, 0x11, 0x1E, 0x10, 0x10, 0x10],
        'Q' => [0x0E, 0x11, 0x11, 0x11, 0x15, 0x12, 0x0D],
        'R' => [0x1E, 0x11, 0x11, 0x1E, 0x14, 0x12, 0x11],
        'S' => [0x0F, 0x10, 0x10, 0x0E, 0x01, 0x01, 0x1E],
        'T' => [0x1F, 0x04, 0x04, 0x04, 0x04, 0x04, 0x04],
        'U' => [0x11, 0x11, 0x11, 0x11, 0x11, 0x11, 0x0E],
        'V' => [0x11, 0x11, 0x11, 0x11, 0x11, 0x0A, 0x04],
        'W' => [0x11, 0x11, 0x11, 0x15, 0x15, 0x1B, 0x11],
        'X' => [0x11, 0x11, 0x0A, 0x04, 0x0A, 0x11, 0x11],
        'Y' => [0x11, 0x11, 0x0A, 0x04, 0x04, 0x04, 0x04],
        'Z' => [0x1F, 0x01, 0x02, 0x04, 0x08, 0x10, 0x1F],
        _ => [0x0E, 0x11, 0x11, 0x11, 0x11, 0x11, 0x0E],
    };
}
