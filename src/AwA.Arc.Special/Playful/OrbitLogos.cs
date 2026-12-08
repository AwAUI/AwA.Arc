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
    private readonly State<bool> _hovering = new(false);
    private readonly State<HashSet<string>> _connected = new(() => new HashSet<string>(StringComparer.Ordinal) { "github", "figma", "postgres", "vercel" });
    private readonly State<int> _tick = new(0);

    private IDisposable? _timer;
    private TimeSpan _lastClock;
    private bool _hasLastClock;
    private double _innerAngle;
    private double _outerAngle = 0.5;

    public string Label { get; set; } = "Integrations";
    public string CenterLabel { get; set; } = "Arc";
    public string AllLabel { get; set; } = "All";
    public IReadOnlyList<OrbitLogo>? Logos { get; set; }
    public string? SelectedId { get; set; }
    public double Speed { get; set; } = 1.0;
    public bool IsPaused { get; set; }
    public Action<OrbitLogo>? OnSelect { get; set; }
    public Action<OrbitLogo, bool>? OnConnect { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnMount()
    {
        if (ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full) EnsureTimer();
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

            if (!IsPaused && !_hovering.Peek() && Speed > 0.0)
            {
                _innerAngle += dt * (Math.PI * 2.0 / 64.0) * Speed;
                _outerAngle -= dt * (Math.PI * 2.0 / 88.0) * Speed;
                _tick.Value = _tick.Peek() + 1;
            }
            ScheduleNext();
        }

        ScheduleNext();
    }

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        var logos = Logos is { Count: > 0 } ? Logos : s_defaultLogos;
        string? selId = SelectedId ?? _selectedId.Value;
        string activeCat = _category.Value;
        var connectedSet = _connected.Value;
        _ = _tick.Value;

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

        // Partition into ring 0 and ring 1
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

        const float stageSize = 260f;
        const float cx = stageSize * 0.5f;
        const float cy = stageSize * 0.5f;
        const float rInner = 58f;
        const float rOuter = 104f;

        var positions = new (OrbitLogo Logo, float X, float Y, int Index)[logos.Count];
        float selX = cx, selY = cy;
        bool hasSelPos = false;

        for (int i = 0; i < inner.Count; i++)
        {
            double ang = _innerAngle + i * (Math.PI * 2.0 / inner.Count);
            float x = cx + (float)Math.Cos(ang) * rInner;
            float y = cy + (float)Math.Sin(ang) * rInner;
            positions[inner[i].Index] = (inner[i].Logo, x, y, inner[i].Index);
            if (inner[i].Index == selectedIndex) { selX = x; selY = y; hasSelPos = true; }
        }
        for (int i = 0; i < outer.Count; i++)
        {
            double ang = _outerAngle + i * (Math.PI * 2.0 / outer.Count);
            float x = cx + (float)Math.Cos(ang) * rOuter;
            float y = cy + (float)Math.Sin(ang) * rOuter;
            positions[outer[i].Index] = (outer[i].Logo, x, y, outer[i].Index);
            if (outer[i].Index == selectedIndex) { selX = x; selY = y; hasSelPos = true; }
        }

        var canvas = new PaintSurface((dc, _) =>
        {
            ArcSpecialParts.StrokeCircle(dc, cx, cy, rInner, tokens.Border, s_ringStroke);
            ArcSpecialParts.StrokeCircle(dc, cx, cy, rOuter, tokens.BorderSubtle, s_ringStroke);
            if (hasSelPos)
            {
                dc.DrawLine(new Point(cx, cy), new Point(selX, selY), tokens.Accent, s_connectorStroke);
                ArcSpecialParts.DrawCircle(dc, selX, selY, 21f, ArcSpecialParts.WithAlpha(tokens.Accent, 0.16f));
            }
            ArcSpecialParts.DrawCircle(dc, cx, cy, 24f, tokens.AccentSubtle);
            ArcSpecialParts.StrokeCircle(dc, cx, cy, 24f, tokens.Accent, s_connectorStroke);
        })
        {
            Width = stageSize,
            Height = stageSize,
        };

        var stageChildren = new NodeList(logos.Count + 2)
        {
            canvas,
            new Div
            {
                Class = "pointer-events-none absolute flex size-11 items-center justify-center rounded-pill bg-accent text-xs font-bold text-accent-foreground shadow-raised",
                Style = FormattableString.Invariant($"left: {cx - 22f:0.#}px; top: {cy - 22f:0.#}px;"),
                Children = [new UIText(CenterLabel)],
            },
        };

        for (int i = 0; i < positions.Length; i++)
        {
            var (logo, px, py, idx) = positions[i];
            bool isSel = idx == selectedIndex;
            bool matchesCat = string.Equals(activeCat, AllLabel, StringComparison.Ordinal) ||
                              string.Equals(logo.Category, activeCat, StringComparison.Ordinal);
            var tint = ArcSpecialParts.SeriesColor(tokens, idx, logo.Color);
            var nodeBtn = new UIButton
            {
                Key = logo.Id,
                Class = ArcSpecialParts.Cn(
                    "absolute flex size-9 items-center justify-center rounded-pill border text-[11px] font-bold shadow-resting transition-transform cursor-pointer",
                    isSel ? "border-accent bg-surface-raised text-foreground scale-110" : "border-border bg-surface text-secondary hover:scale-105",
                    matchesCat ? "opacity-100" : "opacity-35"),
                Style = FormattableString.Invariant($"left: {px - 18f:0.#}px; top: {py - 18f:0.#}px; color: {ArcSpecialParts.CssColor(tint)};"),
                OnClick = _ =>
                {
                    _selectedId.Value = logo.Id;
                    OnSelect?.Invoke(logo);
                },
                Children = [new UIText(logo.Monogram)],
            };
            nodeBtn.Attributes["type"] = "button";
            nodeBtn.Attributes["title"] = logo.Name;
            nodeBtn.Attributes["data-slot"] = "arc-orbit-logos-node";
            stageChildren.Add(nodeBtn);
        }

        var stage = new Div
        {
            Class = "relative shrink-0 select-none",
            Style = FormattableString.Invariant($"width: {stageSize:0}px; height: {stageSize:0}px;"),
            OnPointerEnter = _ => _hovering.Value = true,
            OnPointerLeave = _ => _hovering.Value = false,
            Children = stageChildren,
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
}
