using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>External build request status for <see cref="BuildingBlocks"/>.</summary>
public enum BuildingBlocksStatus
{
    Idle,
    Building,
    Done,
}

/// <summary>Visual stage of the animated mini-app build inside <see cref="BuildingBlocks"/>.</summary>
public enum BuildingBlocksPhase
{
    Idle,
    Layout,
    Components,
    Styling,
    Ready,
}

/// <summary>Preset stage width of <see cref="BuildingBlocks"/>.</summary>
public enum BuildingBlocksSize
{
    Small,
    Medium,
    Large,
}

/// <summary>Color treatment for <see cref="BuildingBlocks"/>.</summary>
public enum BuildingBlocksTone
{
    Accent,
    Monochrome,
}

/// <summary>
/// Animated "AI is building your app" visual: six rounded blocks (nav bar, hero card, chart, avatar row,
/// settings row, CTA button) snap into a mini-app layout, populate with content, and pick up semantic tinting.
/// </summary>
public sealed partial class BuildingBlocks : Component
{
    private static readonly TimeSpan FrameInterval = TimeSpan.FromMilliseconds(33);
    private static readonly Rect[] s_slots =
    [
        new(0.04f, 0.05f, 0.92f, 0.11f),   // 0: nav bar
        new(0.04f, 0.20f, 0.55f, 0.34f),   // 1: hero card
        new(0.62f, 0.20f, 0.34f, 0.46f),   // 2: chart card
        new(0.04f, 0.58f, 0.55f, 0.14f),   // 3: avatar row
        new(0.04f, 0.76f, 0.55f, 0.16f),   // 4: settings row
        new(0.62f, 0.70f, 0.34f, 0.22f),   // 5: CTA button
    ];

    private static readonly Point[] s_offsets =
    [
        new(0f, -0.07f),
        new(-0.07f, 0.02f),
        new(0.07f, -0.02f),
        new(-0.06f, 0.04f),
        new(0f, 0.07f),
        new(0.06f, 0.06f),
    ];

    private static readonly Point[] s_chartPts =
    [
        new(0.0f, 0.76f),
        new(0.18f, 0.56f),
        new(0.35f, 0.64f),
        new(0.52f, 0.36f),
        new(0.69f, 0.46f),
        new(0.84f, 0.18f),
        new(1.0f, 0.24f),
    ];

    private readonly State<int> _tick = new(0);
    private readonly State<BuildingBlocksPhase> _phase = new(BuildingBlocksPhase.Layout);

    private IDisposable? _timer;
    private TimeSpan _lastClock;
    private bool _hasClock;
    private double _elapsed;

    public BuildingBlocksStatus? Status { get; set; }
    public double DurationSeconds { get; set; } = 4.8;
    public bool IsLooping { get; set; } = true;
    public BuildingBlocksSize Size { get; set; } = BuildingBlocksSize.Medium;
    public float? StageWidth { get; set; }
    public BuildingBlocksTone Tone { get; set; } = BuildingBlocksTone.Accent;
    public Color? Tint { get; set; }
    public bool IsLabelVisible { get; set; } = true;
    public bool AllowsReplay { get; set; } = true;
    public Action<BuildingBlocksPhase>? OnPhaseChanged { get; set; }
    public Action? OnReplay { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        StopLoop();
    }

    private void StopLoop()
    {
        _timer?.Dispose();
        _timer = null;
        _hasClock = false;
    }

    private void EnsureLoop()
    {
        if (_timer is not null || !IsMounted || Root?.Clock is not { } clock) return;
        _lastClock = clock.Now;
        _hasClock = true;

        void ScheduleNext() => _timer = clock.Schedule(FrameInterval, OnFrame);

        void OnFrame()
        {
            _timer = null;
            if (!IsMounted || Root?.Clock is not { } clk) return;
            double dt = _hasClock ? (clk.Now - _lastClock).TotalSeconds : 0.033;
            _lastClock = clk.Now;
            if (dt <= 0.0001 || dt > 0.2) dt = 0.033;

            double dur = Math.Max(1.8, DurationSeconds);
            if (Status == BuildingBlocksStatus.Idle)
            {
                _elapsed = 0;
            }
            else if (Status == BuildingBlocksStatus.Done)
            {
                _elapsed = dur;
            }
            else
            {
                _elapsed += dt;
                if (_elapsed > dur + 1.4)
                {
                    if (IsLooping && !Status.HasValue) _elapsed = 0;
                    else _elapsed = dur;
                }
            }

            var nextPhase = ComputePhase(_elapsed / dur, Status);
            if (nextPhase != _phase.Peek())
            {
                _phase.Value = nextPhase;
                OnPhaseChanged?.Invoke(nextPhase);
            }

            _tick.Value = _tick.Peek() + 1;
            if (Status != BuildingBlocksStatus.Done && Status != BuildingBlocksStatus.Idle)
            {
                ScheduleNext();
            }
        }

        ScheduleNext();
    }

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        _ = _tick.Value;
        var currentPhase = _phase.Value;

        UseEffect(() =>
        {
            if (Status == BuildingBlocksStatus.Idle)
            {
                _elapsed = 0;
                _phase.Value = BuildingBlocksPhase.Idle;
                StopLoop();
            }
            else if (Status == BuildingBlocksStatus.Done)
            {
                _elapsed = Math.Max(1.8, DurationSeconds);
                _phase.Value = BuildingBlocksPhase.Ready;
                StopLoop();
            }
            else
            {
                EnsureLoop();
            }
            return null;
        }, Status, IsLooping);

        float stageW = StageWidth ?? Size switch
        {
            BuildingBlocksSize.Small => 280f,
            BuildingBlocksSize.Large => 460f,
            _ => 360f,
        };
        float stageH = stageW * 0.66f;
        double dur = Math.Max(1.8, DurationSeconds);
        double norm = Math.Clamp(_elapsed / dur, 0.0, 1.0);
        if (ArcThemeManager.MotionLevel == ArcMotionLevel.Off) norm = 1.0;

        var tint = Tint ?? (Tone == BuildingBlocksTone.Monochrome ? tokens.Foreground : tokens.Accent);
        var onTint = Tone == BuildingBlocksTone.Monochrome ? tokens.Background : tokens.AccentForeground;

        var canvas = new PaintSurface((dc, rect) =>
        {
            dc.Save();
            dc.Translate(rect.X, rect.Y);
            float w = rect.Width;
            float h = rect.Height;

            // Outer frame canvas
            dc.FillRoundRect(new RoundRect(new Rect(0, 0, w, h), 14f), tokens.SurfaceMuted);
            dc.StrokeRoundRect(new RoundRect(new Rect(0.5f, 0.5f, w - 1f, h - 1f), 14f), tokens.Border, new Stroke(1f));

            var edgeStroke = new Stroke(1f);
            float blockRadius = MathF.Max(6f, w * 0.022f);

            for (int i = 0; i < s_slots.Length; i++)
            {
                float flyStart = i * 0.045f;
                float flyU = EaseOutQuart(Math.Clamp((float)((norm - flyStart) / 0.24), 0f, 1f));
                float contentU = EaseOutCubic(Math.Clamp((float)((norm - 0.30 - i * 0.04) / 0.26), 0f, 1f));
                float styleU = EaseOutCubic(Math.Clamp((float)((norm - 0.64 - i * 0.03) / 0.22), 0f, 1f));

                if (flyU <= 0.01f) continue;

                var slot = s_slots[i];
                var off = s_offsets[i];
                float bx = (slot.X + off.X * (1f - flyU)) * w;
                float by = (slot.Y + off.Y * (1f - flyU)) * h;
                float bw = slot.Width * w;
                float bh = slot.Height * h;
                var bRect = new Rect(bx, by, bw, bh);

                Color cardFill = i == 5
                    ? Blend(ArcSpecialAiParts.WithAlpha(tint, 0.14f), tint, styleU)
                    : Blend(ArcSpecialAiParts.WithAlpha(tint, 0.10f), tokens.Surface, contentU);

                dc.FillRoundRect(new RoundRect(bRect, blockRadius), ArcSpecialAiParts.WithAlpha(cardFill, flyU));
                dc.StrokeRoundRect(new RoundRect(bRect, blockRadius), ArcSpecialAiParts.WithAlpha(tokens.Border, 0.85f * flyU), edgeStroke);

                if (contentU <= 0.02f) continue;

                var titleCol = ArcSpecialAiParts.WithAlpha(tokens.Foreground, 0.55f * contentU);
                var lineCol = ArcSpecialAiParts.WithAlpha(tokens.Foreground, 0.22f * contentU);
                var accentCol = ArcSpecialAiParts.WithAlpha(tint, (0.28f + 0.72f * styleU) * contentU);

                if (i == 0) // Nav bar
                {
                    ArcSpecialAiParts.DrawCircle(dc, bx + bh * 0.52f, by + bh * 0.5f, bh * 0.24f, accentCol);
                    dc.FillRoundRect(new RoundRect(new Rect(bx + bh * 0.95f, by + bh * 0.36f, bw * 0.16f, bh * 0.28f), 3f), titleCol);
                    dc.FillRoundRect(new RoundRect(new Rect(bx + bw * 0.68f, by + bh * 0.36f, bw * 0.11f, bh * 0.28f), 3f), lineCol);
                    dc.FillRoundRect(new RoundRect(new Rect(bx + bw * 0.83f, by + bh * 0.36f, bw * 0.12f, bh * 0.28f), 3f), accentCol);
                }
                else if (i == 1) // Hero card with mini mountain photo + text lines
                {
                    var photo = new Rect(bx + 8f, by + 8f, bw - 16f, bh * 0.54f);
                    dc.FillRoundRect(new RoundRect(photo, 6f), ArcSpecialAiParts.WithAlpha(tint, (0.08f + 0.12f * styleU) * contentU));
                    var hillPb = new PathBuilder();
                    hillPb.MoveTo(photo.X, photo.Bottom);
                    hillPb.LineTo(photo.X + photo.Width * 0.34f, photo.Y + photo.Height * 0.38f);
                    hillPb.LineTo(photo.X + photo.Width * 0.62f, photo.Y + photo.Height * 0.68f);
                    hillPb.LineTo(photo.X + photo.Width * 0.82f, photo.Y + photo.Height * 0.44f);
                    hillPb.LineTo(photo.Right, photo.Bottom);
                    hillPb.Close();
                    dc.FillPath(hillPb.ToPath(), ArcSpecialAiParts.WithAlpha(tint, (0.18f + 0.28f * styleU) * contentU));
                    ArcSpecialAiParts.DrawCircle(dc, photo.Right - photo.Width * 0.18f, photo.Y + photo.Height * 0.28f, MathF.Min(photo.Width, photo.Height) * 0.14f, accentCol);
                    dc.FillRoundRect(new RoundRect(new Rect(bx + 8f, photo.Bottom + 7f, bw * 0.56f, 5.5f), 3f), titleCol);
                    dc.FillRoundRect(new RoundRect(new Rect(bx + 8f, photo.Bottom + 16f, bw * 0.74f, 4.5f), 2.5f), lineCol);
                }
                else if (i == 2) // Sparkline chart card
                {
                    dc.FillRoundRect(new RoundRect(new Rect(bx + 8f, by + 9f, bw * 0.45f, 5.5f), 3f), titleCol);
                    float px0 = bx + 9f, py0 = by + 24f, pw = bw - 18f, ph = bh - 34f;
                    var linePb = new PathBuilder();
                    var areaPb = new PathBuilder();
                    int maxPts = Math.Max(2, (int)MathF.Ceiling(s_chartPts.Length * contentU));
                    for (int k = 0; k < maxPts; k++)
                    {
                        float cx = px0 + s_chartPts[k].X * pw;
                        float cy = py0 + s_chartPts[k].Y * ph;
                        if (k == 0)
                        {
                            linePb.MoveTo(cx, cy);
                            areaPb.MoveTo(cx, py0 + ph);
                            areaPb.LineTo(cx, cy);
                        }
                        else
                        {
                            linePb.LineTo(cx, cy);
                            areaPb.LineTo(cx, cy);
                        }
                        if (k == maxPts - 1)
                        {
                            areaPb.LineTo(cx, py0 + ph);
                            areaPb.Close();
                        }
                    }
                    dc.FillPath(areaPb.ToPath(), ArcSpecialAiParts.WithAlpha(tint, (0.10f + 0.14f * styleU) * contentU));
                    dc.StrokePath(linePb.ToPath(), accentCol, new Stroke(2f, StrokeCap.Round, StrokeJoin.Round));
                }
                else if (i == 3) // Avatar row
                {
                    float r = MathF.Min(bh * 0.30f, 10f);
                    for (int a = 0; a < 3; a++)
                    {
                        var avCol = ArcSpecialAiParts.WithAlpha(ArcSpecialAiParts.SeriesColor(tokens, a), (0.35f + 0.55f * styleU) * contentU);
                        ArcSpecialAiParts.DrawCircle(dc, bx + 14f + a * (r * 1.55f), by + bh * 0.5f, r, avCol);
                    }
                    dc.FillRoundRect(new RoundRect(new Rect(bx + bw * 0.50f, by + bh * 0.36f, bw * 0.38f, bh * 0.28f), 3f), lineCol);
                }
                else if (i == 4) // Settings row with toggle switch
                {
                    dc.FillRoundRect(new RoundRect(new Rect(bx + 9f, by + bh * 0.36f, bw * 0.44f, bh * 0.28f), 3f), titleCol);
                    float swW = 24f, swH = 13f;
                    float sx = bx + bw - swW - 9f;
                    float sy = by + (bh - swH) * 0.5f;
                    dc.FillRoundRect(new RoundRect(new Rect(sx, sy, swW, swH), swH * 0.5f), accentCol);
                    ArcSpecialAiParts.DrawCircle(dc, sx + 6.5f + 11f * styleU, sy + swH * 0.5f, 4.5f, tokens.Surface);
                }
                else if (i == 5) // CTA button
                {
                    var labelCol = Blend(titleCol, ArcSpecialAiParts.WithAlpha(onTint, 0.92f), styleU);
                    dc.FillRoundRect(
                        new RoundRect(new Rect(bx + bw * 0.24f, by + bh * 0.38f, bw * 0.52f, bh * 0.24f), 3f),
                        labelCol);
                }
            }

            dc.Restore();
        })
        {
            Width = stageW,
            Height = stageH,
            Class = "block w-full",
        };
        canvas.Attributes["data-slot"] = "arc-building-blocks-stage";

        var children = new NodeList { canvas };
        if (IsLabelVisible)
        {
            var footerItems = new NodeList
            {
                new Div
                {
                    Class = "inline-flex items-center gap-2 text-xs text-secondary",
                    Children =
                    [
                        ArcSpecialAiParts.Glyph(
                            currentPhase == BuildingBlocksPhase.Ready ? ArcIcons.CircleCheck : ArcIcons.Sparkles,
                            ArcSpecialAiParts.Cn("size-3.5 shrink-0", currentPhase == BuildingBlocksPhase.Ready ? "text-success" : "text-accent arc-ai-pulse")),
                        new UIText(PhaseLabel(currentPhase)) { Class = "font-medium text-foreground" },
                    ],
                },
            };

            if (AllowsReplay)
            {
                var replayBtn = new UIButton
                {
                    Class = "inline-flex items-center gap-1 rounded-pill border border-border bg-surface px-2.5 py-1 text-[11px] font-medium text-secondary hover:bg-surface-muted hover:text-foreground transition-colors cursor-pointer",
                    OnClick = _ =>
                    {
                        _elapsed = 0;
                        _phase.Value = BuildingBlocksPhase.Layout;
                        EnsureLoop();
                        OnReplay?.Invoke();
                    },
                    Children =
                    [
                        ArcSpecialAiParts.Glyph(ArcIcons.RotateCcw, "size-3 pointer-events-none"),
                        new UIText("Replay"),
                    ],
                };
                replayBtn.Attributes["type"] = "button";
                replayBtn.Attributes["data-slot"] = "arc-building-blocks-replay";
                footerItems.Add(replayBtn);
            }

            children.Add(new Div
            {
                Class = "flex items-center justify-between gap-3 pt-1",
                Children = footerItems,
            });
        }

        return ArcSpecialAiParts.Style(
            new Div { Children = children },
            "arc-building-blocks",
            "inline-flex flex-col gap-2.5 rounded-surface border border-border bg-surface p-4 shadow-resting text-foreground",
            Class,
            Rest);
    }

    private static BuildingBlocksPhase ComputePhase(double norm, BuildingBlocksStatus? status)
    {
        if (status == BuildingBlocksStatus.Idle) return BuildingBlocksPhase.Idle;
        if (status == BuildingBlocksStatus.Done || norm >= 0.94) return BuildingBlocksPhase.Ready;
        if (norm < 0.30) return BuildingBlocksPhase.Layout;
        if (norm < 0.64) return BuildingBlocksPhase.Components;
        return BuildingBlocksPhase.Styling;
    }

    private static string PhaseLabel(BuildingBlocksPhase phase) => phase switch
    {
        BuildingBlocksPhase.Idle => "Waiting for prompt",
        BuildingBlocksPhase.Layout => "Laying out blocks...",
        BuildingBlocksPhase.Components => "Adding components...",
        BuildingBlocksPhase.Styling => "Styling tokens...",
        BuildingBlocksPhase.Ready => "App preview ready",
        _ => "Building...",
    };

    private static float EaseOutCubic(float u) => 1f - MathF.Pow(1f - u, 3f);
    private static float EaseOutQuart(float u) => 1f - MathF.Pow(1f - u, 4f);
    private static Color Blend(Color a, Color b, float t)
        => new(a.R + (b.R - a.R) * t, a.G + (b.G - a.G) * t, a.B + (b.B - a.B) * t, a.A + (b.A - a.A) * t);
}
