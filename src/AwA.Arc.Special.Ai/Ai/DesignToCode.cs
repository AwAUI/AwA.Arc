using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>Pipeline phase of a <see cref="DesignToCode"/> conversion.</summary>
public enum DesignToCodePhase
{
    Empty,
    Ready,
    Analyzing,
    Writing,
    Done,
    Stopped,
    Error,
}

/// <summary>Output tab shown on the right side of <see cref="DesignToCode"/>.</summary>
public enum DesignToCodeView
{
    Code,
    Preview,
}

/// <summary>Detected UI region on the design canvas of <see cref="DesignToCode"/>.</summary>
public sealed record DesignToCodeRegion(
    string Id,
    string Label,
    float X,
    float Y,
    float W,
    float H);

/// <summary>
/// Split Design-to-Code generator: left pane renders the UI design wireframe with animated scanline and
/// interactive detected region overlays; right pane streams generated component code or switches to a live preview.
/// </summary>
public sealed partial class DesignToCode : Component
{
    private static readonly TimeSpan FrameInterval = TimeSpan.FromMilliseconds(45);
    private static readonly Stroke s_dashedStroke = new(1f, dashes: [3f, 3f]);

    private static readonly DesignToCodeRegion[] s_defaultRegions =
    [
        new("header", "Header", 0.08f, 0.08f, 0.84f, 0.16f),
        new("price", "Price Hero", 0.08f, 0.28f, 0.84f, 0.26f),
        new("perks", "Feature List", 0.08f, 0.58f, 0.84f, 0.18f),
        new("cta", "Primary CTA", 0.08f, 0.80f, 0.84f, 0.12f),
    ];

    private static readonly string[] s_defaultCodeLines =
    [
        "public sealed class ProPlanCard : Component",
        "{",
        "    protected override Node Build() => new Div",
        "    {",
        "        Class = \"rounded-surface border border-border bg-surface p-5\",",
        "        Children =",
        "        [",
        "            new Span(\"Pro Plan\") { Class = \"text-xs font-semibold text-accent\" },",
        "            new Text(\"$29 / seat\") { Class = \"text-2xl font-bold text-foreground\" },",
        "            new Text(\"Unlimited agents, SSO, and priority support.\"),",
        "            new Button(\"Upgrade now\") { Class = \"bg-accent text-accent-foreground\" },",
        "        ],",
        "    };",
        "}",
    ];

    private readonly State<DesignToCodePhase> _phase = new(DesignToCodePhase.Analyzing);
    private readonly State<DesignToCodeView> _view = new(DesignToCodeView.Code);
    private readonly State<float> _scanY = new(0f);
    private readonly State<int> _visibleLines = new(0);
    private readonly State<string?> _activeRegionId = new((string?)null);
    private readonly State<bool> _initialized = new(false);

    private IDisposable? _timer;

    public string SourceName { get; set; } = "pricing-card.fig";
    public string FileName { get; set; } = "ProPlanCard.cs";
    public string ModelName { get; set; } = "Claude Sonnet · Vision";
    public IReadOnlyList<DesignToCodeRegion>? Regions { get; set; }
    public IReadOnlyList<string>? CodeLines { get; set; }
    public bool AutoPlay { get; set; } = true;
    public Action<DesignToCodePhase>? OnPhaseChanged { get; set; }
    public Action<string>? OnCompleted { get; set; }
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
    }

    private void StartGeneration(IReadOnlyList<string> lines, IReadOnlyList<DesignToCodeRegion> regions)
    {
        StopTimer();
        _scanY.Value = 0f;
        _visibleLines.Value = 0;
        _activeRegionId.Value = regions.Count > 0 ? regions[0].Id : null;
        SetPhase(DesignToCodePhase.Analyzing);

        if (Root?.Clock is not { } clock || ArcThemeManager.MotionLevel == ArcMotionLevel.Off)
        {
            _scanY.Value = 1f;
            _visibleLines.Value = lines.Count;
            SetPhase(DesignToCodePhase.Done);
            OnCompleted?.Invoke(string.Join('\n', lines));
            return;
        }

        void ScheduleNext()
        {
            _timer = clock.Schedule(FrameInterval, () =>
            {
                _timer = null;
                if (!IsMounted) return;
                var cur = _phase.Peek();
                if (cur == DesignToCodePhase.Analyzing)
                {
                    float nextScan = _scanY.Peek() + 0.055f;
                    _scanY.Value = Math.Min(1f, nextScan);
                    if (nextScan >= 1f)
                    {
                        SetPhase(DesignToCodePhase.Writing);
                    }
                    ScheduleNext();
                }
                else if (cur == DesignToCodePhase.Writing)
                {
                    int nextLines = Math.Min(lines.Count, _visibleLines.Peek() + 1);
                    _visibleLines.Value = nextLines;
                    if (regions.Count > 0)
                    {
                        int rIdx = Math.Clamp((int)((nextLines / (double)Math.Max(1, lines.Count)) * regions.Count), 0, regions.Count - 1);
                        _activeRegionId.Value = regions[rIdx].Id;
                    }
                    if (nextLines >= lines.Count)
                    {
                        SetPhase(DesignToCodePhase.Done);
                        OnCompleted?.Invoke(string.Join('\n', lines));
                    }
                    else
                    {
                        ScheduleNext();
                    }
                }
            });
        }

        ScheduleNext();
    }

    private void SetPhase(DesignToCodePhase next)
    {
        _phase.Value = next;
        OnPhaseChanged?.Invoke(next);
    }

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        var regions = Regions is { Count: > 0 } r ? r : s_defaultRegions;
        var lines = CodeLines is { Count: > 0 } l ? l : s_defaultCodeLines;
        var phase = _phase.Value;
        var view = _view.Value;
        float scanY = _scanY.Value;
        int visLines = _visibleLines.Value;
        string? activeRegion = _activeRegionId.Value;

        UseEffect(() =>
        {
            if (!_initialized.Peek())
            {
                _initialized.Value = true;
                if (AutoPlay) StartGeneration(lines, regions);
                else
                {
                    _scanY.Value = 1f;
                    _visibleLines.Value = lines.Count;
                    _phase.Value = DesignToCodePhase.Done;
                }
            }
            return null;
        });

        // Left design canvas with wireframe mockup + scanline + region highlights
        var sketchCanvas = new PaintSurface((dc, rect) =>
        {
            dc.Save();
            dc.Translate(rect.X, rect.Y);
            float w = rect.Width;
            float h = rect.Height;

            dc.FillRoundRect(new RoundRect(new Rect(0, 0, w, h), 12f), tokens.SurfaceMuted);
            dc.StrokeRoundRect(new RoundRect(new Rect(0.5f, 0.5f, w - 1f, h - 1f), 12f), tokens.Border, new Stroke(1f));

            // Inner pricing card wireframe
            var card = new Rect(w * 0.08f, h * 0.07f, w * 0.84f, h * 0.86f);
            dc.FillRoundRect(new RoundRect(card, 10f), tokens.Surface);
            dc.StrokeRoundRect(new RoundRect(card, 10f), tokens.BorderSubtle, new Stroke(1f));

            // Mockup UI elements inside card
            dc.FillRoundRect(new RoundRect(new Rect(card.X + 12f, card.Y + 12f, 48f, 12f), 6f), ArcSpecialAiParts.WithAlpha(tokens.Accent, 0.25f));
            dc.FillRoundRect(new RoundRect(new Rect(card.X + 12f, card.Y + 34f, card.Width * 0.45f, 16f), 4f), ArcSpecialAiParts.WithAlpha(tokens.Foreground, 0.65f));
            dc.FillRoundRect(new RoundRect(new Rect(card.X + 12f, card.Y + 56f, card.Width * 0.72f, 7f), 3f), ArcSpecialAiParts.WithAlpha(tokens.Foreground, 0.22f));
            for (int k = 0; k < 3; k++)
            {
                float fy = card.Y + 80f + k * 15f;
                ArcSpecialAiParts.DrawCircle(dc, card.X + 16f, fy + 3f, 3.5f, ArcSpecialAiParts.WithAlpha(tokens.Success, 0.75f));
                dc.FillRoundRect(new RoundRect(new Rect(card.X + 25f, fy, card.Width * (0.58f - k * 0.07f), 6f), 3f), ArcSpecialAiParts.WithAlpha(tokens.Foreground, 0.25f));
            }
            dc.FillRoundRect(new RoundRect(new Rect(card.X + 12f, card.Bottom - 32f, card.Width - 24f, 20f), 6f), tokens.Accent);

            // Region overlays
            for (int i = 0; i < regions.Count; i++)
            {
                var rg = regions[i];
                bool isHot = string.Equals(activeRegion, rg.Id, StringComparison.Ordinal);
                var rr = new RoundRect(new Rect(rg.X * w, rg.Y * h, rg.W * w, rg.H * h), 6f);
                if (isHot)
                {
                    dc.FillRoundRect(rr, ArcSpecialAiParts.WithAlpha(tokens.Accent, 0.12f));
                    dc.StrokeRoundRect(rr, tokens.Accent, new Stroke(1.5f));
                }
                else if (phase != DesignToCodePhase.Analyzing || scanY >= rg.Y)
                {
                    dc.StrokeRoundRect(rr, ArcSpecialAiParts.WithAlpha(tokens.Accent, 0.32f), s_dashedStroke);
                }
            }

            // Active scanline during Analyzing
            if (phase == DesignToCodePhase.Analyzing)
            {
                float sy = scanY * h;
                dc.FillRect(new Rect(0, MathF.Max(0, sy - 16f), w, 16f), ArcSpecialAiParts.WithAlpha(tokens.Accent, 0.14f));
                dc.DrawLine(new Point(0, sy), new Point(w, sy), tokens.Accent, new Stroke(2f));
            }

            dc.Restore();
        })
        {
            Width = 210f,
            Height = 200f,
            Class = "block w-full",
        };
        sketchCanvas.Attributes["data-slot"] = "arc-design-to-code-canvas";

        // Region selector pills
        var regionPills = new NodeList(regions.Count);
        for (int i = 0; i < regions.Count; i++)
        {
            var rg = regions[i];
            bool hot = string.Equals(activeRegion, rg.Id, StringComparison.Ordinal);
            var btn = new UIButton(rg.Label)
            {
                Key = rg.Id,
                Class = ArcSpecialAiParts.Cn(
                    "rounded-pill border px-2 py-0.5 text-[10px] font-medium transition-colors cursor-pointer",
                    hot ? "border-accent bg-accent-subtle text-accent" : "border-border-subtle bg-surface-muted/50 text-secondary hover:text-foreground"),
                OnClick = _ => _activeRegionId.Value = hot ? null : rg.Id,
            };
            btn.Attributes["type"] = "button";
            regionPills.Add(btn);
        }

        // Right output pane (Code vs Live Preview)
        Node outputBody;
        if (view == DesignToCodeView.Preview)
        {
            outputBody = new Div
            {
                Class = "flex flex-col gap-2.5 rounded-panel border border-border bg-surface p-4 shadow-resting",
                Children =
                [
                    new Span("Pro Plan") { Class = "self-start rounded-pill bg-accent-subtle px-2 py-0.5 text-[10px] font-semibold text-accent" },
                    new UIText("$29 / seat") { Class = "text-lg font-bold tracking-tight text-foreground" },
                    new UIText("Unlimited agents, SSO, and priority support.") { Class = "text-xs text-secondary" },
                    new UIButton("Upgrade now")
                    {
                        Class = "mt-1 inline-flex h-8 items-center justify-center rounded-control border-0 bg-accent px-3 text-xs font-medium text-accent-foreground",
                    },
                ],
            };
        }
        else
        {
            int count = Math.Clamp(visLines, 0, lines.Count);
            string codeText = count > 0
                ? JoinFirstLines(lines, count) + (phase == DesignToCodePhase.Writing ? " ▍" : "")
                : "// Scanning design layout...";
            outputBody = new Div
            {
                Class = "min-h-[168px] rounded-panel border border-border-subtle bg-surface-muted/50 p-3 font-mono text-[11px] leading-relaxed text-foreground whitespace-pre-wrap",
                Children = [new UIText(codeText)],
            };
        }

        // Header toolbar
        var codeTab = MakeTab("Code", view == DesignToCodeView.Code, "arc-design-to-code-view-code", () => _view.Value = DesignToCodeView.Code);
        var previewTab = MakeTab("Preview", view == DesignToCodeView.Preview, "arc-design-to-code-view-preview", () => _view.Value = DesignToCodeView.Preview);

        bool busy = phase is DesignToCodePhase.Analyzing or DesignToCodePhase.Writing;
        var runBtn = new UIButton
        {
            Class = "inline-flex h-7 items-center gap-1 rounded-control border border-border bg-surface px-2.5 text-xs font-medium text-foreground hover:bg-surface-muted cursor-pointer",
            OnClick = _ =>
            {
                if (busy)
                {
                    StopTimer();
                    SetPhase(DesignToCodePhase.Stopped);
                }
                else
                {
                    StartGeneration(lines, regions);
                }
            },
            Children =
            [
                ArcSpecialAiParts.Glyph(busy ? ArcIcons.Pause : ArcIcons.RotateCcw, "size-3"),
                new UIText(busy ? "Stop" : "Regenerate"),
            ],
        };
        runBtn.Attributes["type"] = "button";
        runBtn.Attributes["data-slot"] = "arc-design-to-code-run";

        var header = new Div
        {
            Class = "flex flex-wrap items-center justify-between gap-2 border-b border-border-subtle pb-3",
            Children =
            [
                new Div
                {
                    Class = "flex items-center gap-2 min-w-0",
                    Children =
                    [
                        ArcSpecialAiParts.Glyph(ArcIcons.Sparkles, ArcSpecialAiParts.Cn("size-4 text-accent shrink-0", busy ? "arc-ai-pulse" : null)),
                        new Div
                        {
                            Class = "flex flex-col min-w-0",
                            Children =
                            [
                                new UIText(FormattableString.Invariant($"{SourceName} → {FileName}")) { Class = "truncate text-xs font-semibold text-foreground" },
                                new UIText(FormattableString.Invariant($"{ModelName} · {phase}")) { Class = "truncate text-[10px] text-muted" },
                            ],
                        },
                    ],
                },
                new Div
                {
                    Class = "flex items-center gap-2 shrink-0",
                    Children =
                    [
                        new Div { Class = "flex items-center gap-1 rounded-pill bg-surface-muted p-0.5", Children = [codeTab, previewTab] },
                        runBtn,
                    ],
                },
            ],
        };

        return ArcSpecialAiParts.Style(
            new Div
            {
                Children =
                [
                    header,
                    new Div
                    {
                        Class = "grid grid-cols-1 gap-4 md:grid-cols-2",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex flex-col gap-2",
                                Children =
                                [
                                    sketchCanvas,
                                    new Div { Class = "flex flex-wrap items-center gap-1", Children = regionPills },
                                ],
                            },
                            new Div { Class = "flex flex-col gap-2", Children = [outputBody] },
                        ],
                    },
                ],
            },
            "arc-design-to-code",
            "flex w-full flex-col gap-3 rounded-surface border border-border bg-surface p-5 shadow-resting text-foreground",
            Class,
            Rest);
    }

    private static string JoinFirstLines(IReadOnlyList<string> lines, int count)
    {
        if (count <= 0) return "";
        var arr = new string[count];
        for (int i = 0; i < count; i++) arr[i] = lines[i];
        return string.Join('\n', arr);
    }

    private static UIButton MakeTab(string label, bool active, string slot, Action onClick)
    {
        var btn = new UIButton(label)
        {
            Class = ArcSpecialAiParts.Cn(
                "rounded-pill border-0 px-2.5 py-1 text-[11px] font-medium transition-colors cursor-pointer",
                active ? "bg-surface text-foreground shadow-resting" : "bg-transparent text-muted hover:text-foreground"),
            OnClick = _ => onClick(),
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["data-slot"] = slot;
        return btn;
    }
}
