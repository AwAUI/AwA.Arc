using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>Lifecycle phase of an AI response tracked by <see cref="GenerationStats"/>.</summary>
public enum GenerationStatus
{
    Idle = 0,
    Waiting = 1,
    Streaming = 2,
    Complete = 3,
    Error = 4,
}

/// <summary>Visual layout mode for <see cref="GenerationStats"/>.</summary>
public enum GenerationStatsVariant
{
    Card = 0,
    Inline = 1,
}

/// <summary>Token usage and timing metrics for a generation run.</summary>
public sealed record GenerationUsage(
    long InputTokens = 3_420,
    long CachedTokens = 1_840,
    long OutputTokens = 648,
    long ReasoningTokens = 210,
    double TimeToFirstTokenMs = 310,
    double DurationMs = 6_840);

/// <summary>Per-million-token rates in USD used to compute cost breakdown.</summary>
public sealed record GenerationPricing(
    double InputPerMillion = 3.00,
    double CachedInputPerMillion = 0.30,
    double OutputPerMillion = 15.00);

/// <summary>
/// AI generation telemetry card/strip displaying live throughput sparkline, TTFT, tokens/sec,
/// cost estimate, and an expandable token/rate/cost breakdown table.
/// </summary>
public sealed partial class GenerationStats : Component
{
    private static readonly Stroke s_sparkStroke = new(1.75f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly double[] s_defaultSamples =
    [
        34, 48, 62, 74, 86, 92, 95, 91, 88, 96, 99, 94, 90, 95, 97, 93,
    ];

    private readonly State<bool> _expanded = new(false);
    private readonly State<GenerationStatus> _simStatus = new(GenerationStatus.Complete);
    private readonly State<long> _simOutput = new(648);
    private readonly State<double> _simElapsedMs = new(6_840);
    private readonly State<int> _simCount = new(16);
    private readonly List<double> _simSamples = new(s_defaultSamples);
    private IDisposable? _timer;
    private bool _syncedExpanded;

    /// <summary>Explicit status. When null, plays a built-in simulated streaming telemetry pass.</summary>
    public GenerationStatus? Status { get; set; }

    /// <summary>Card or compact inline strip layout.</summary>
    public GenerationStatsVariant Variant { get; set; } = GenerationStatsVariant.Card;

    /// <summary>Model display name.</summary>
    public string ModelName { get; set; } = "Claude Sonnet 4";

    /// <summary>Explicit usage counts; defaults to realistic sample metrics when null.</summary>
    public GenerationUsage? Usage { get; set; }

    /// <summary>Per-million-token pricing; defaults to standard list pricing when null.</summary>
    public GenerationPricing? Pricing { get; set; }

    /// <summary>Optional throughput samples (tokens/sec) for the sparkline.</summary>
    public IReadOnlyList<double>? SpeedSamples { get; set; }

    /// <summary>Error message when status is <see cref="GenerationStatus.Error"/>.</summary>
    public string? ErrorText { get; set; }

    /// <summary>Initial expanded state of the token breakdown table.</summary>
    public bool IsExpanded { get; set; }

    /// <summary>Automatically runs a simulated stream pass on mount when <see cref="Status"/> is null.</summary>
    public bool AutoPlay { get; set; } = true;

    /// <summary>Invoked when the user expands or collapses the breakdown table.</summary>
    public Action<bool>? OnDetailsToggled { get; set; }

    /// <summary>Invoked when the user clicks Replay or Retry.</summary>
    public Action? OnRetry { get; set; }

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnMount()
    {
        if (Status is null && AutoPlay)
        {
            StartSimulation();
        }
    }

    protected override void OnUnmount()
    {
        _timer?.Dispose();
        _timer = null;
    }

    private void StartSimulation()
    {
        _timer?.Dispose();
        _timer = null;
        _simSamples.Clear();
        _simOutput.Value = 0;
        _simElapsedMs.Value = 0;
        _simCount.Value = 0;
        _simStatus.Value = GenerationStatus.Waiting;

        var clock = Root?.Clock;
        if (clock is null)
        {
            _simSamples.AddRange(s_defaultSamples);
            _simOutput.Value = 648;
            _simElapsedMs.Value = 6_840;
            _simCount.Value = _simSamples.Count;
            _simStatus.Value = GenerationStatus.Complete;
            return;
        }

        int step = 0;
        void ScheduleNext(int ms) => _timer = clock.Schedule(TimeSpan.FromMilliseconds(ms), OnTick);

        void OnTick()
        {
            _timer = null;
            if (!IsMounted) return;
            if (step == 0)
            {
                _simStatus.Value = GenerationStatus.Streaming;
            }
            if (step < s_defaultSamples.Length)
            {
                double speed = s_defaultSamples[step];
                _simSamples.Add(speed);
                step++;
                _simOutput.Value = (long)Math.Round(648.0 * step / s_defaultSamples.Length);
                _simElapsedMs.Value = 310.0 + step * 408.0;
                _simCount.Value = _simSamples.Count;
                ScheduleNext(110);
            }
            else
            {
                _simStatus.Value = GenerationStatus.Complete;
            }
        }

        ScheduleNext(310);
    }

    protected override Node Build()
    {
        if (!_syncedExpanded)
        {
            _syncedExpanded = true;
            _expanded.Value = IsExpanded;
        }

        var tokens = ArcThemeManager.Tokens;
        bool expanded = _expanded.Value;
        var effectiveStatus = Status ?? _simStatus.Value;
        var baseUsage = Usage ?? new GenerationUsage();
        var usage = Status is null
            ? baseUsage with { OutputTokens = _simOutput.Value, DurationMs = Math.Max(1, _simElapsedMs.Value) }
            : baseUsage;
        var pricing = Pricing ?? new GenerationPricing();
        IReadOnlyList<double> samples = SpeedSamples is { Count: > 0 }
            ? SpeedSamples
            : (Status is null ? _simSamples : s_defaultSamples);
        _ = _simCount.Value;

        long uncachedInput = Math.Max(0, usage.InputTokens - usage.CachedTokens);
        double inputCost = uncachedInput / 1_000_000.0 * pricing.InputPerMillion;
        double cachedCost = usage.CachedTokens / 1_000_000.0 * pricing.CachedInputPerMillion;
        double outputCost = (usage.OutputTokens + usage.ReasoningTokens) / 1_000_000.0 * pricing.OutputPerMillion;
        double totalCost = inputCost + cachedCost + outputCost;
        double tokPerSec = usage.DurationMs > usage.TimeToFirstTokenMs
            ? usage.OutputTokens / ((usage.DurationMs - usage.TimeToFirstTokenMs) / 1000.0)
            : (samples.Count > 0 ? samples[samples.Count - 1] : 0);

        double[] snap = new double[samples.Count];
        for (int i = 0; i < samples.Count; i++) snap[i] = samples[i];
        Color lineColor = effectiveStatus == GenerationStatus.Error ? tokens.Danger : tokens.Accent;

        var sparkline = new PaintSurface((dc, rect) =>
        {
            if (snap.Length < 2) return;
            double maxVal = 1.0;
            for (int i = 0; i < snap.Length; i++)
            {
                if (snap[i] > maxVal) maxVal = snap[i];
            }
            float padY = 3f;
            float usableH = Math.Max(1f, rect.Height - padY * 2f);
            float stepX = rect.Width / Math.Max(1, snap.Length - 1);

            var linePb = new PathBuilder();
            var areaPb = new PathBuilder();
            for (int i = 0; i < snap.Length; i++)
            {
                float x = i * stepX;
                float y = padY + (1f - (float)(snap[i] / maxVal)) * usableH;
                if (i == 0)
                {
                    linePb.MoveTo(x, y);
                    areaPb.MoveTo(x, rect.Height);
                    areaPb.LineTo(x, y);
                }
                else
                {
                    linePb.LineTo(x, y);
                    areaPb.LineTo(x, y);
                }
            }
            areaPb.LineTo(rect.Width, rect.Height).Close();

            var grad = new LinearGradientBrush(
                new Point(0, 0),
                new Point(0, rect.Height),
                [
                    new GradientStop(0f, ArcSpecialAiParts.WithAlpha(lineColor, 0.28f)),
                    new GradientStop(1f, ArcSpecialAiParts.WithAlpha(lineColor, 0.0f)),
                ]);
            dc.FillPath(areaPb.ToPath(), grad);
            dc.StrokePath(linePb.ToPath(), lineColor, s_sparkStroke);
        })
        {
            Width = 76f,
            Height = 22f,
            Class = "shrink-0",
        };
        sparkline.Attributes["data-slot"] = "arc-generation-stats-sparkline";

        string statusDot = effectiveStatus switch
        {
            GenerationStatus.Waiting or GenerationStatus.Streaming => "bg-accent arc-ai-pulse",
            GenerationStatus.Complete => "bg-success",
            GenerationStatus.Error => "bg-danger",
            _ => "bg-muted",
        };

        var toggleBtn = new UIButton
        {
            Class = "inline-flex h-7 items-center gap-1 rounded-pill border border-border-subtle bg-surface-muted px-2.5 text-[11px] font-medium text-secondary hover:text-foreground cursor-pointer",
            OnClick = _ =>
            {
                bool next = !_expanded.Peek();
                _expanded.Value = next;
                OnDetailsToggled?.Invoke(next);
            },
            Children =
            [
                new UIText(expanded ? "Hide" : "Breakdown"),
                ArcSpecialAiParts.Glyph(expanded ? ArcIcons.ChevronDown : ArcIcons.ChevronRight, "size-3 shrink-0"),
            ],
        };
        toggleBtn.Attributes["data-slot"] = "arc-generation-stats-toggle";

        var replayBtn = new UIButton
        {
            Class = "inline-flex h-7 items-center gap-1 rounded-pill border border-border-subtle bg-surface-muted px-2 text-[11px] font-medium text-secondary hover:text-foreground cursor-pointer",
            OnClick = _ =>
            {
                OnRetry?.Invoke();
                if (Status is null) StartSimulation();
            },
            Children =
            [
                ArcSpecialAiParts.Glyph(ArcIcons.RotateCcw, "size-3 shrink-0"),
                new UIText(effectiveStatus == GenerationStatus.Error ? "Retry" : "Replay"),
            ],
        };
        replayBtn.Attributes["data-slot"] = "arc-generation-stats-replay";

        var summaryBar = new Div
        {
            Class = "flex flex-wrap items-center justify-between gap-3",
            Children =
            [
                new Div
                {
                    Class = "flex items-center gap-2",
                    Children =
                    [
                        new Span { Class = ArcSpecialAiParts.Cn("size-2 rounded-pill", statusDot) },
                        new UIText(ModelName) { Class = "text-xs font-semibold text-foreground" },
                        new UIText(FormattableString.Invariant($"{tokPerSec:0.0} tok/s")) { Class = "text-xs font-medium text-accent tabular-nums" },
                        sparkline,
                    ],
                },
                new Div
                {
                    Class = "flex items-center gap-2.5 text-xs text-secondary tabular-nums",
                    Children =
                    [
                        new UIText(FormattableString.Invariant($"TTFT {usage.TimeToFirstTokenMs:0} ms")),
                        new UIText("·") { Class = "text-muted" },
                        new UIText(FormattableString.Invariant($"{usage.InputTokens + usage.OutputTokens + usage.ReasoningTokens:N0} tok")),
                        new UIText("·") { Class = "text-muted" },
                        new UIText(FormattableString.Invariant($"${totalCost:0.0000}")) { Class = "font-medium text-foreground" },
                        replayBtn,
                        toggleBtn,
                    ],
                },
            ],
        };

        var rootChildren = new NodeList { summaryBar };

        if (effectiveStatus == GenerationStatus.Error)
        {
            rootChildren.Add(new Div
            {
                Class = "flex items-center gap-2 rounded-control bg-danger-subtle px-3 py-2 text-xs text-danger",
                Children =
                [
                    ArcSpecialAiParts.Glyph(ArcIcons.CircleAlert, "size-3.5 shrink-0"),
                    new UIText(ErrorText ?? "Generation interrupted before completion."),
                ],
            });
        }

        if (expanded)
        {
            var table = new Div
            {
                Class = "flex flex-col gap-1.5 border-t border-border-subtle pt-3 text-xs",
                Children =
                [
                    BuildRow("Input (uncached)", uncachedInput, pricing.InputPerMillion, inputCost),
                    BuildRow("Cached input", usage.CachedTokens, pricing.CachedInputPerMillion, cachedCost),
                    BuildRow("Output", usage.OutputTokens, pricing.OutputPerMillion, usage.OutputTokens / 1_000_000.0 * pricing.OutputPerMillion),
                    BuildRow("Reasoning", usage.ReasoningTokens, pricing.OutputPerMillion, usage.ReasoningTokens / 1_000_000.0 * pricing.OutputPerMillion),
                ],
            };
            table.Attributes["data-slot"] = "arc-generation-stats-breakdown";
            rootChildren.Add(table);
        }

        string surfaceClasses = Variant == GenerationStatsVariant.Inline
            ? "flex w-full flex-col gap-2.5 rounded-panel border border-border-subtle bg-surface-muted/60 px-3.5 py-2.5"
            : "flex w-full max-w-2xl flex-col gap-3 rounded-surface border border-border bg-surface p-4 shadow-resting";

        var root = new Div { Children = rootChildren };
        return ArcSpecialAiParts.Style(root, "arc-generation-stats", surfaceClasses, Class, Rest);
    }

    private static Div BuildRow(string label, long tokenCount, double ratePerMillion, double cost)
        => new()
        {
            Class = "flex items-center justify-between gap-2 text-xs tabular-nums",
            Children =
            [
                new UIText(label) { Class = "text-secondary" },
                new Div
                {
                    Class = "flex items-center gap-4",
                    Children =
                    [
                        new UIText(FormattableString.Invariant($"{tokenCount:N0} tok")) { Class = "w-20 text-right text-foreground" },
                        new UIText(FormattableString.Invariant($"${ratePerMillion:0.00}/1M")) { Class = "w-16 text-right text-muted" },
                        new UIText(FormattableString.Invariant($"${cost:0.0000}")) { Class = "w-16 text-right font-medium text-foreground" },
                    ],
                },
            ],
        };
}
