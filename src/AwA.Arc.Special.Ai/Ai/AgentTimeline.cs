using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>Kind of work represented by an <see cref="AgentTimelineSpan"/>.</summary>
public enum AgentTimelineSpanKind
{
    Thinking,
    Tool,
    Waiting,
}

/// <summary>Completion outcome of an <see cref="AgentTimelineSpan"/>.</summary>
public enum AgentTimelineSpanStatus
{
    Ok,
    Failed,
}

/// <summary>Playback phase of <see cref="AgentTimeline"/>.</summary>
public enum AgentTimelinePhase
{
    Ready,
    Running,
    Paused,
    Finished,
    Live,
}

/// <summary>One orchestrated agent row inside <see cref="AgentTimeline"/>.</summary>
public sealed record AgentTimelineAgent(
    string Id,
    string Name,
    string Model,
    Color? Color = null);

/// <summary>One timed activity span on an agent row inside <see cref="AgentTimeline"/>.</summary>
public sealed record AgentTimelineSpan(
    string Id,
    string AgentId,
    string Label,
    AgentTimelineSpanKind Kind,
    double Start,
    double End,
    int Tokens = 0,
    AgentTimelineSpanStatus Status = AgentTimelineSpanStatus.Ok,
    string? Detail = null);

/// <summary>Directed handoff connector between two spans across agent rows.</summary>
public sealed record AgentTimelineHandoff(
    string FromSpanId,
    string ToSpanId,
    double At);

/// <summary>
/// Compact multi-agent orchestrated execution timeline: synchronized time axis, per-agent rows,
/// Thinking/Tool/Waiting bars, elbow handoff connectors, sweeping playhead replay, speed control,
/// and clickable span inspector card.
/// </summary>
public sealed partial class AgentTimeline : Component
{
    private static readonly TimeSpan FrameInterval = TimeSpan.FromMilliseconds(33);
    private static readonly Stroke s_dashedStroke = new(1f, dashes: [3f, 3f]);
    private static readonly double[] s_speeds = [1.0, 2.0, 4.0];

    private static readonly AgentTimelineAgent[] s_defaultAgents =
    [
        new("orch", "Coordinator", "claude-opus"),
        new("logs", "Log Reader", "claude-haiku"),
        new("code", "Code Patcher", "claude-sonnet"),
        new("qa", "Test Runner", "claude-haiku"),
    ];

    private static readonly AgentTimelineSpan[] s_defaultSpans =
    [
        new("sp1", "orch", "Triage incident", AgentTimelineSpanKind.Thinking, 0.0, 1.4, 820, Detail: "Parsed alert #891 and split investigation into logs + code."),
        new("sp2", "logs", "Query edge 5xx logs", AgentTimelineSpanKind.Tool, 1.4, 4.1, 1640, Detail: "Found 412 timeouts on /v1/invoices between 09:12–09:16."),
        new("sp3", "code", "Trace connection pool", AgentTimelineSpanKind.Thinking, 1.6, 3.2, 1180, Detail: "Located unclosed DB transaction in RetryMiddleware.cs."),
        new("sp4", "code", "Apply pool fix", AgentTimelineSpanKind.Tool, 3.2, 5.4, 960, Detail: "Wrapped retry scope in using block and capped max pool wait."),
        new("sp5", "orch", "Wait on subagents", AgentTimelineSpanKind.Waiting, 1.4, 5.4, 0, Detail: "Blocked awaiting Log Reader and Code Patcher."),
        new("sp6", "qa", "Run regression suite", AgentTimelineSpanKind.Tool, 5.4, 7.6, 740, Detail: "38/38 checkout & billing tests passed in 2.2s."),
        new("sp7", "orch", "Synthesize report", AgentTimelineSpanKind.Thinking, 7.6, 9.2, 680, Detail: "Summarized root cause, PR diff, and verification metrics."),
    ];

    private static readonly AgentTimelineHandoff[] s_defaultHandoffs =
    [
        new("sp1", "sp2", 1.4),
        new("sp1", "sp3", 1.6),
        new("sp4", "sp6", 5.4),
        new("sp6", "sp7", 7.6),
    ];

    private readonly State<double> _currentTime = new(0.0);
    private readonly State<bool> _playing = new(true);
    private readonly State<int> _speedIdx = new(0);
    private readonly State<string?> _selectedSpanId = new((string?)null);
    private readonly State<bool> _initialized = new(false);

    private IDisposable? _timer;
    private TimeSpan _lastClock;
    private bool _hasClock;

    public string Title { get; set; } = "Incident #891 · Multi-agent triage";
    public IReadOnlyList<AgentTimelineAgent>? Agents { get; set; }
    public IReadOnlyList<AgentTimelineSpan>? Spans { get; set; }
    public IReadOnlyList<AgentTimelineHandoff>? Handoffs { get; set; }
    public bool AutoPlay { get; set; } = true;
    public Action<AgentTimelineSpan?>? OnSpanSelected { get; set; }
    public Action? OnCompleted { get; set; }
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

    private void EnsureLoop(double totalDuration)
    {
        if (_timer is not null || !IsMounted || !_playing.Peek() || Root?.Clock is not { } clock) return;
        _lastClock = clock.Now;
        _hasClock = true;

        void ScheduleNext() => _timer = clock.Schedule(FrameInterval, OnFrame);

        void OnFrame()
        {
            _timer = null;
            if (!IsMounted || !_playing.Peek() || Root?.Clock is not { } clk) return;
            double dt = _hasClock ? (clk.Now - _lastClock).TotalSeconds : 0.033;
            _lastClock = clk.Now;
            if (dt <= 0.0001 || dt > 0.2) dt = 0.033;

            double speed = s_speeds[_speedIdx.Peek() % s_speeds.Length];
            double next = _currentTime.Peek() + dt * speed;
            if (next >= totalDuration)
            {
                _currentTime.Value = totalDuration;
                _playing.Value = false;
                OnCompleted?.Invoke();
                return;
            }
            _currentTime.Value = next;
            ScheduleNext();
        }

        ScheduleNext();
    }

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        var agents = Agents is { Count: > 0 } a ? a : s_defaultAgents;
        var spans = Spans is { Count: > 0 } s ? s : s_defaultSpans;
        var handoffs = Handoffs ?? s_defaultHandoffs;

        double totalDur = 1.0;
        double activeWorkSum = 0.0;
        int totalTokens = 0;
        for (int i = 0; i < spans.Count; i++)
        {
            if (spans[i].End > totalDur) totalDur = spans[i].End;
            if (spans[i].Kind != AgentTimelineSpanKind.Waiting)
            {
                activeWorkSum += Math.Max(0, spans[i].End - spans[i].Start);
            }
            totalTokens += spans[i].Tokens;
        }

        double now = _currentTime.Value;
        bool playing = _playing.Value;
        int speedIdx = _speedIdx.Value;
        string? selectedId = _selectedSpanId.Value;

        UseEffect(() =>
        {
            if (!_initialized.Peek())
            {
                _initialized.Value = true;
                _playing.Value = AutoPlay;
                if (!AutoPlay) _currentTime.Value = totalDur;
            }
            if (_playing.Peek()) EnsureLoop(totalDur);
            else StopLoop();
            return null;
        }, playing, speedIdx);

        double speedup = totalDur > 0 ? Math.Max(1.0, activeWorkSum / totalDur) : 1.0;
        double estCost = totalTokens * 0.000008;

        // Build agent index & color lookup
        var agentRow = new Dictionary<string, int>(StringComparer.Ordinal);
        var agentColors = new Color[agents.Count];
        for (int i = 0; i < agents.Count; i++)
        {
            agentRow[agents[i].Id] = i;
            agentColors[i] = agents[i].Color ?? (i == 0 ? tokens.Foreground : ArcSpecialAiParts.SeriesColor(tokens, i - 1));
        }

        var spanById = new Dictionary<string, AgentTimelineSpan>(StringComparer.Ordinal);
        for (int i = 0; i < spans.Count; i++) spanById[spans[i].Id] = spans[i];

        float rowH = 34f;
        float axisH = 22f;
        float canvasH = axisH + agents.Count * rowH + 10f;

        var canvas = new PaintSurface((dc, rect) =>
        {
            dc.Save();
            dc.Translate(rect.X, rect.Y);
            float padL = 8f, padR = 12f;
            float plotW = MathF.Max(40f, rect.Width - padL - padR);
            var gridStroke = new Stroke(1f);

            // Vertical time gridlines (0%, 25%, 50%, 75%, 100%)
            for (int g = 0; g <= 4; g++)
            {
                float gx = padL + plotW * (g / 4f);
                dc.DrawLine(new Point(gx, axisH), new Point(gx, rect.Height - 4f), tokens.BorderSubtle, gridStroke);
            }

            // Horizontal lane dividers
            for (int r = 0; r <= agents.Count; r++)
            {
                float gy = axisH + r * rowH;
                dc.DrawLine(new Point(padL, gy), new Point(padL + plotW, gy), tokens.BorderSubtle, gridStroke);
            }

            // Handoff elbow connectors
            var connStroke = new Stroke(1.3f, StrokeCap.Round, StrokeJoin.Round);
            for (int i = 0; i < handoffs.Count; i++)
            {
                var h = handoffs[i];
                if (h.At > now) continue;
                if (!spanById.TryGetValue(h.FromSpanId, out var fromSp) || !spanById.TryGetValue(h.ToSpanId, out var toSp)) continue;
                if (!agentRow.TryGetValue(fromSp.AgentId, out int rFrom) || !agentRow.TryGetValue(toSp.AgentId, out int rTo)) continue;

                float x = padL + (float)(h.At / totalDur) * plotW;
                float y0 = axisH + rFrom * rowH + rowH * 0.5f;
                float y1 = axisH + rTo * rowH + rowH * 0.5f;
                var c = ArcSpecialAiParts.WithAlpha(tokens.TextMuted, 0.55f);
                dc.DrawLine(new Point(x, y0), new Point(x, y1), c, connStroke);
                ArcSpecialAiParts.DrawCircle(dc, x, y0, 2.5f, tokens.TextSecondary);
                ArcSpecialAiParts.DrawCircle(dc, x, y1, 2.5f, tokens.Accent);
            }

            // Spans
            for (int i = 0; i < spans.Count; i++)
            {
                var sp = spans[i];
                if (sp.Start > now || !agentRow.TryGetValue(sp.AgentId, out int rIdx)) continue;
                double visEnd = Math.Min(sp.End, now);
                float x0 = padL + (float)(sp.Start / totalDur) * plotW;
                float x1 = padL + (float)(visEnd / totalDur) * plotW;
                float bw = MathF.Max(4f, x1 - x0);
                float by = axisH + rIdx * rowH + 7f;
                float bh = rowH - 14f;
                var baseCol = agentColors[rIdx];
                bool dimmed = selectedId is not null && !string.Equals(selectedId, sp.Id, StringComparison.Ordinal);
                float alphaMul = dimmed ? 0.28f : 1f;

                Color fill = sp.Kind switch
                {
                    AgentTimelineSpanKind.Tool => ArcSpecialAiParts.WithAlpha(baseCol, 0.90f * alphaMul),
                    AgentTimelineSpanKind.Thinking => ArcSpecialAiParts.WithAlpha(baseCol, 0.34f * alphaMul),
                    _ => ArcSpecialAiParts.WithAlpha(tokens.BorderStrong, 0.35f * alphaMul),
                };

                var rr = new RoundRect(new Rect(x0, by, bw, bh), 5f);
                dc.FillRoundRect(rr, fill);
                if (sp.Kind == AgentTimelineSpanKind.Waiting)
                {
                    dc.StrokeRoundRect(rr, ArcSpecialAiParts.WithAlpha(tokens.TextMuted, 0.55f * alphaMul), s_dashedStroke);
                }
                else if (string.Equals(selectedId, sp.Id, StringComparison.Ordinal))
                {
                    dc.StrokeRoundRect(rr, tokens.Accent, new Stroke(1.8f));
                }
            }

            // Sweeping playhead
            float headX = padL + (float)Math.Clamp(now / totalDur, 0.0, 1.0) * plotW;
            dc.DrawLine(new Point(headX, 6f), new Point(headX, rect.Height - 4f), tokens.Accent, new Stroke(1.6f));
            ArcSpecialAiParts.DrawCircle(dc, headX, 8f, 3.5f, tokens.Accent);

            dc.Restore();
        })
        {
            Width = 420f,
            Height = canvasH,
            Class = "block w-full",
        };
        canvas.Attributes["data-slot"] = "arc-agent-timeline-plot";

        // Left agent labels column
        var agentLabelNodes = new NodeList(agents.Count + 1)
        {
            new Div { Class = "h-[22px] flex items-center text-[10px] font-medium uppercase tracking-wider text-muted", Children = [new UIText("Agent")] },
        };
        for (int i = 0; i < agents.Count; i++)
        {
            var ag = agents[i];
            agentLabelNodes.Add(new Div
            {
                Key = ag.Id,
                Class = "flex h-[34px] items-center gap-2 pr-2",
                Children =
                [
                    new Span
                    {
                        Class = "size-2 rounded-pill shrink-0",
                        Style = "background:" + ArcSpecialAiParts.CssColor(agentColors[i]) + ";",
                    },
                    new Div
                    {
                        Class = "flex flex-col min-w-0",
                        Children =
                        [
                            new UIText(ag.Name) { Class = "truncate text-xs font-medium text-foreground leading-tight" },
                            new UIText(ag.Model) { Class = "truncate text-[10px] text-muted leading-tight" },
                        ],
                    },
                ],
            });
        }

        // Clickable span chips for inspection
        var spanPills = new NodeList(spans.Count);
        AgentTimelineSpan? selectedSpan = null;
        for (int i = 0; i < spans.Count; i++)
        {
            var sp = spans[i];
            bool isSel = string.Equals(selectedId, sp.Id, StringComparison.Ordinal);
            if (isSel) selectedSpan = sp;
            var btn = new UIButton(sp.Label)
            {
                Key = sp.Id,
                Class = ArcSpecialAiParts.Cn(
                    "rounded-pill border px-2 py-0.5 text-[11px] font-medium transition-colors cursor-pointer",
                    isSel
                        ? "border-accent bg-accent-subtle text-accent"
                        : "border-border-subtle bg-surface-muted/50 text-secondary hover:text-foreground"),
                OnClick = _ =>
                {
                    var next = isSel ? null : sp.Id;
                    _selectedSpanId.Value = next;
                    OnSpanSelected?.Invoke(next is null ? null : sp);
                },
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["data-slot"] = "arc-agent-timeline-span";
            spanPills.Add(btn);
        }

        // Playback toolbar
        var playBtn = new UIButton
        {
            Class = "inline-flex h-7 items-center gap-1 rounded-control border border-border bg-surface px-2.5 text-xs font-medium text-foreground hover:bg-surface-muted cursor-pointer",
            OnClick = _ =>
            {
                if (!playing && now >= totalDur - 0.05) _currentTime.Value = 0.0;
                _playing.Value = !playing;
            },
            Children =
            [
                ArcSpecialAiParts.Glyph(playing ? ArcIcons.Pause : ArcIcons.Play, "size-3"),
                new UIText(playing ? "Pause" : (now >= totalDur - 0.05 ? "Replay" : "Play")),
            ],
        };
        playBtn.Attributes["type"] = "button";
        playBtn.Attributes["data-slot"] = "arc-agent-timeline-play";

        var speedBtn = new UIButton(FormattableString.Invariant($"{s_speeds[speedIdx % s_speeds.Length]:0}x"))
        {
            Class = "inline-flex h-7 items-center rounded-control border border-border bg-surface px-2 text-xs font-medium text-secondary hover:bg-surface-muted tabular-nums cursor-pointer",
            OnClick = _ => _speedIdx.Value = (speedIdx + 1) % s_speeds.Length,
        };
        speedBtn.Attributes["type"] = "button";
        speedBtn.Attributes["data-slot"] = "arc-agent-timeline-speed";

        var header = new Div
        {
            Class = "flex flex-wrap items-center justify-between gap-2 border-b border-border-subtle pb-3",
            Children =
            [
                new Div
                {
                    Class = "flex flex-col gap-0.5",
                    Children =
                    [
                        new UIText(Title) { Class = "text-sm font-semibold text-foreground" },
                        new UIText(FormattableString.Invariant($"{now:0.0}s / {totalDur:0.0}s · {totalTokens:N0} tok · ${estCost:0.000} · {speedup:0.1}x speedup"))
                        {
                            Class = "text-[11px] text-muted tabular-nums",
                        },
                    ],
                },
                new Div { Class = "flex items-center gap-1.5", Children = [playBtn, speedBtn] },
            ],
        };

        var rootChildren = new NodeList
        {
            header,
            new Div
            {
                Class = "flex items-start gap-2",
                Children =
                [
                    new Div { Class = "w-[126px] shrink-0 flex flex-col", Children = agentLabelNodes },
                    new Div { Class = "flex-1 min-w-0", Children = [canvas] },
                ],
            },
            new Div { Class = "flex flex-wrap items-center gap-1.5 pt-1", Children = spanPills },
        };

        if (selectedSpan is not null)
        {
            rootChildren.Add(new Div
            {
                Class = "flex flex-col gap-1 rounded-panel border border-accent/30 bg-accent-subtle/40 px-3 py-2 text-xs",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between gap-2",
                        Children =
                        [
                            new UIText(selectedSpan.Label) { Class = "font-semibold text-foreground" },
                            new UIText(FormattableString.Invariant($"{selectedSpan.Start:0.1}s – {selectedSpan.End:0.1}s · {selectedSpan.Tokens} tok"))
                            {
                                Class = "text-[11px] text-muted tabular-nums",
                            },
                        ],
                    },
                    !string.IsNullOrEmpty(selectedSpan.Detail)
                        ? new UIText(selectedSpan.Detail) { Class = "text-secondary" }
                        : new Span(),
                ],
            });
        }

        return ArcSpecialAiParts.Style(
            new Div { Children = rootChildren },
            "arc-agent-timeline",
            "flex w-full flex-col gap-3 rounded-surface border border-border bg-surface p-5 shadow-resting text-foreground",
            Class,
            Rest);
    }
}
