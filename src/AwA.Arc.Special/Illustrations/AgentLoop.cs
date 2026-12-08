using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special;

/// <summary>Station along the <see cref="AgentLoop"/> orbital cycle.</summary>
public enum AgentLoopStation
{
    GatherContext,
    TakeAction,
    Verify,
}

/// <summary>Outcome of a single tool call inside <see cref="AgentLoop"/>.</summary>
public enum AgentLoopCallStatus
{
    Pending,
    Ok,
    Error,
}

/// <summary>Lifecycle phase of an <see cref="AgentLoop"/> run.</summary>
public enum AgentLoopPhase
{
    Running,
    Done,
    Stopped,
}

/// <summary>Single tool invocation performed during an <see cref="AgentLoop"/> iteration.</summary>
public sealed record AgentLoopCall(string Tool, string Action, string Result, AgentLoopCallStatus Status = AgentLoopCallStatus.Ok);

/// <summary>One Gather → Act → Verify iteration in an <see cref="AgentLoop"/> run.</summary>
public sealed record AgentLoopIteration(
    string ContextTitle,
    string ContextDetail,
    int Tokens,
    IReadOnlyList<AgentLoopCall> Calls,
    bool CheckPassed,
    string CheckNote);

/// <summary>
/// Animated explainer of the agent loop: an orbiting head with a luminous comet trail cycles around
/// Gather context, Take action, and Verify stations while context tokens accumulate, tool calls resolve,
/// and verification checks run — continuous orbital frames paint via <see cref="DrawingSurface"/> +
/// <see cref="DrawingSurfaceElement.InvalidatePaint"/> with zero DOM rebuilds per frame.
/// </summary>
public sealed partial class AgentLoop : Component
{
    private static readonly IReadOnlyList<AgentLoopIteration> DefaultIterations =
    [
        new(
            "Request from Lena",
            "Nightly export short on rows",
            1400,
            [new("Tracker", "Open ticket #418", "Rows missing since Mar 3")],
            false,
            "Cause not found yet"),
        new(
            "Ticket #418",
            "9 comments, opened Mar 3",
            5800,
            [
                new("Warehouse", "Count exported rows", "Query timed out after 30s", AgentLoopCallStatus.Error),
                new("Warehouse", "Check last 7 days", "41,920 rows, one table short"),
            ],
            true,
            "Largest table times out"),
        new(
            "Query output",
            "41,920 exported rows",
            8600,
            [
                new("Tracker", "Update status", "DATA-204 now in progress"),
                new("Chat", "Post update", "Posted in #data-team"),
            ],
            true,
            "Ticket and team updated"),
    ];

    private static readonly double[] SpeedChoices = [0.5, 1.0, 2.0];
    private static readonly string[] StationNames = ["Gather context", "Take action", "Verify"];
    private static readonly float[] StationAngles = [210f * MathF.PI / 180f, 330f * MathF.PI / 180f, 90f * MathF.PI / 180f];
    private static readonly float[] OrbitDash = [3f, 5f];

    private readonly Ref<Element> _surfaceRef = new();
    private readonly State<int> _stationKey = new(0);
    private readonly State<bool> _playing = new(true);
    private readonly State<double> _speed = new(1.0);
    private IDisposable? _timer;
    private double _storyTime;
    private int _lastStationKey = -1;
    private bool _userToggledPlay;

    public string Title { get; set; } = "Agent loop";
    public string ModelName { get; set; } = "Nimbus Pro 3";
    public string Task { get; set; } = "Find out why the nightly export is missing rows, then tell the data team.";
    public string Summary { get; set; } = "The export job timed out on the largest table. Batch size fixed, DATA-204 opened, team notified.";
    public IReadOnlyList<AgentLoopIteration>? Iterations { get; set; }
    public bool AutoPlay { get; set; } = true;
    public double Speed { get; set; } = 1.0;
    public Action<int, AgentLoopStation>? OnStationChanged { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnMount()
    {
        _speed.Value = Speed > 0 ? Speed : 1.0;
        if (!AutoPlay || ArcThemeManager.Peek().MotionLevel != ArcMotionLevel.Full)
        {
            _playing.Value = false;
            var list = GetIterations();
            _storyTime = list.Count * 3.0;
            SyncDiscreteState(list, invokeCallback: false);
            return;
        }
        _playing.Value = true;
        ScheduleTick();
    }

    protected override void OnUnmount()
    {
        _timer?.Dispose();
        _timer = null;
    }

    private IReadOnlyList<AgentLoopIteration> GetIterations()
        => Iterations is { Count: > 0 } custom ? custom : DefaultIterations;

    private void ScheduleTick()
    {
        if (_timer is not null || Root?.Clock is null) return;
        _timer = Root.Clock.Schedule(TimeSpan.FromMilliseconds(28), OnTick);
    }

    private void OnTick()
    {
        _timer = null;
        if (!IsMounted || !_playing.Peek() || ArcThemeManager.Peek().MotionLevel != ArcMotionLevel.Full) return;

        var list = GetIterations();
        double total = list.Count * 3.0;
        double spd = Math.Clamp(_speed.Peek(), 0.25, 4.0);
        _storyTime += 0.028 * spd * 0.72;
        if (_storyTime >= total + 1.8)
        {
            _storyTime = 0.0;
        }

        SyncDiscreteState(list, invokeCallback: true);
        (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        ScheduleTick();
    }

    private void SyncDiscreteState(IReadOnlyList<AgentLoopIteration> list, bool invokeCallback)
    {
        double total = list.Count * 3.0;
        bool isFinished = _storyTime >= total;
        double clamped = Math.Min(_storyTime, Math.Max(0, total - 0.001));
        int iterIdx = Math.Clamp((int)(clamped / 3.0), 0, list.Count - 1);
        int stIdx = isFinished ? 3 : Math.Clamp((int)(clamped - iterIdx * 3.0), 0, 2);
        int key = iterIdx * 10 + stIdx;
        if (key != _lastStationKey)
        {
            _lastStationKey = key;
            _stationKey.Value = key;
            if (invokeCallback && stIdx < 3)
            {
                OnStationChanged?.Invoke(iterIdx, (AgentLoopStation)stIdx);
            }
        }
    }

    private void TogglePlay()
    {
        _userToggledPlay = true;
        bool next = !_playing.Peek();
        _playing.Value = next;
        if (next)
        {
            var list = GetIterations();
            if (_storyTime >= list.Count * 3.0) _storyTime = 0.0;
            ScheduleTick();
        }
        else
        {
            _timer?.Dispose();
            _timer = null;
        }
    }

    private void StepForward()
    {
        _userToggledPlay = true;
        _playing.Value = false;
        _timer?.Dispose();
        _timer = null;
        var list = GetIterations();
        double total = list.Count * 3.0;
        double next = Math.Floor(_storyTime + 0.001) + 1.0;
        _storyTime = next > total ? 0.0 : next;
        SyncDiscreteState(list, invokeCallback: true);
        (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private void Restart()
    {
        _userToggledPlay = true;
        _storyTime = 0.0;
        _lastStationKey = -1;
        _playing.Value = true;
        SyncDiscreteState(GetIterations(), invokeCallback: true);
        (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        ScheduleTick();
    }

    protected override Node Build()
    {
        _ = _stationKey.Value;
        var list = GetIterations();
        bool isPlaying = _userToggledPlay ? _playing.Value : (AutoPlay && _playing.Value);
        double speed = _speed.Value;

        double total = list.Count * 3.0;
        bool isFinished = _storyTime >= total;
        int iterIdx = isFinished ? list.Count - 1 : Math.Clamp((int)(_storyTime / 3.0), 0, list.Count - 1);
        double localT = isFinished ? 3.0 : (_storyTime - iterIdx * 3.0);
        int stIdx = isFinished ? 2 : Math.Clamp((int)localT, 0, 2);
        var currentIter = list[iterIdx];
        var phase = !isFinished
            ? AgentLoopPhase.Running
            : (currentIter.CheckPassed ? AgentLoopPhase.Done : AgentLoopPhase.Stopped);

        int totalTokens = 0;
        for (int i = 0; i <= iterIdx; i++)
        {
            totalTokens += list[i].Tokens;
        }

        string statusLabel = phase switch
        {
            AgentLoopPhase.Done => "Done",
            AgentLoopPhase.Stopped => "Stopped",
            _ => FormattableString.Invariant($"Loop {iterIdx + 1}/{list.Count} · {StationNames[stIdx]}"),
        };
        string statusPillClass = phase switch
        {
            AgentLoopPhase.Done => "bg-success-subtle text-success border-success/30",
            AgentLoopPhase.Stopped => "bg-danger-subtle text-danger border-danger/30",
            _ => "bg-accent-subtle text-accent border-accent/30",
        };

        var header = new Div
        {
            Class = "flex flex-wrap items-center justify-between gap-2",
            Children =
            [
                new Div
                {
                    Class = "flex items-center gap-2",
                    Children =
                    [
                        ArcSpecialParts.Glyph(ArcIcons.Sparkles, "size-4 text-accent"),
                        new UIText(Title) { Class = "text-sm font-semibold text-foreground" },
                        new Span(ModelName) { Class = "rounded-pill bg-surface-muted px-2 py-0.5 text-[11px] font-medium text-secondary" },
                    ],
                },
                new Span(statusLabel)
                {
                    Class = ArcSpecialParts.Cn("rounded-pill border px-2.5 py-0.5 text-xs font-medium tabular-nums", statusPillClass),
                },
            ],
        };

        var surface = new DrawingSurface(ctx =>
        {
            var curList = GetIterations();
            double tot = curList.Count * 3.0;
            bool fin = _storyTime >= tot;
            int ii = fin ? curList.Count - 1 : Math.Clamp((int)(_storyTime / 3.0), 0, curList.Count - 1);
            double lt = fin ? 3.0 : (_storyTime - ii * 3.0);
            int si = fin ? 2 : Math.Clamp((int)lt, 0, 2);
            var ci = curList[ii];
            var ph = !fin ? AgentLoopPhase.Running : (ci.CheckPassed ? AgentLoopPhase.Done : AgentLoopPhase.Stopped);
            DrawOrbit(ctx.DrawingContext, ctx.ContentBox, ArcThemeManager.Tokens, fin ? 1.0 : lt / 3.0, si, ii, curList.Count, ph, ci.Calls.Count, _storyTime);
        })
        {
            Ref = _surfaceRef,
            Width = 264f,
            Height = 220f,
            Style = "width: 264px; height: 220px;",
            Class = "block shrink-0",
        };

        var callsNodes = new NodeList(currentIter.Calls.Count);
        for (int ci = 0; ci < currentIter.Calls.Count; ci++)
        {
            var call = currentIter.Calls[ci];
            bool activeCall = isFinished || stIdx >= 1;
            var icon = call.Status == AgentLoopCallStatus.Error ? ArcIcons.CircleX : ArcIcons.CircleCheck;
            string iconColor = call.Status == AgentLoopCallStatus.Error ? "text-danger" : "text-success";
            callsNodes.Add(new Div
            {
                Class = ArcSpecialParts.Cn(
                    "flex items-start justify-between gap-2 rounded-control border px-2.5 py-1.5 text-xs transition-opacity",
                    activeCall ? "border-border bg-surface-raised opacity-100" : "border-border-subtle bg-surface-muted/50 opacity-50"),
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-col min-w-0",
                        Children =
                        [
                            new UIText(FormattableString.Invariant($"{call.Tool} · {call.Action}"))
                            {
                                Class = "font-medium text-foreground truncate",
                            },
                            new UIText(call.Result) { Class = "text-[11px] text-secondary truncate" },
                        ],
                    },
                    ArcSpecialParts.Glyph(icon, ArcSpecialParts.Cn("size-3.5 mt-0.5 shrink-0", iconColor)),
                ],
            });
        }

        var detailCol = new Div
        {
            Class = "flex flex-1 min-w-[200px] flex-col gap-2.5",
            Children =
            [
                new Div
                {
                    Class = "flex items-center justify-between rounded-control border border-border-subtle bg-surface-muted/60 px-3 py-2",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex flex-col min-w-0",
                            Children =
                            [
                                new UIText(currentIter.ContextTitle) { Class = "text-xs font-semibold text-foreground truncate" },
                                new UIText(currentIter.ContextDetail) { Class = "text-[11px] text-secondary truncate" },
                            ],
                        },
                        new Span(FormattableString.Invariant($"{totalTokens:N0} tok"))
                        {
                            Class = "rounded-pill bg-surface px-2 py-0.5 text-[11px] font-semibold tabular-nums text-foreground border border-border-subtle shrink-0",
                        },
                    ],
                },
                new Div { Class = "flex flex-col gap-1.5", Children = callsNodes },
                new Div
                {
                    Class = ArcSpecialParts.Cn(
                        "flex items-center gap-2 rounded-control border px-2.5 py-1.5 text-xs",
                        (isFinished || stIdx >= 2)
                            ? (currentIter.CheckPassed
                                ? "border-success/35 bg-success-subtle text-success"
                                : "border-warning/40 bg-warning-subtle text-warning")
                            : "border-border-subtle bg-surface-muted/40 text-muted"),
                    Children =
                    [
                        ArcSpecialParts.Glyph(
                            currentIter.CheckPassed ? ArcIcons.Check : ArcIcons.TriangleAlert,
                            "size-3.5 shrink-0"),
                        new UIText(currentIter.CheckNote) { Class = "font-medium truncate" },
                    ],
                },
            ],
        };

        var speedRow = new Div { Class = "inline-flex items-center rounded-pill border border-border bg-surface-muted p-0.5 gap-0.5" };
        for (int i = 0; i < SpeedChoices.Length; i++)
        {
            double s = SpeedChoices[i];
            bool active = Math.Abs(speed - s) < 0.05;
            var btn = new UIButton
            {
                Class = ArcSpecialParts.Cn(
                    "rounded-pill px-2 py-0.5 text-[11px] font-medium cursor-pointer border-0 transition-colors",
                    active ? "bg-surface text-foreground shadow-resting" : "bg-transparent text-secondary hover:text-foreground"),
                OnClick = _ => { _speed.Value = s; },
                Children = [new UIText(FormattableString.Invariant($"{s:0.#}×"))],
            };
            btn.Attributes["type"] = "button";
            speedRow.Children.Add(btn);
        }

        var playBtn = MakeIconBtn(isPlaying ? ArcIcons.Pause : ArcIcons.Play, isPlaying ? "Pause" : "Play", "arc-agent-loop-play", TogglePlay);
        var stepBtn = MakeIconBtn(ArcIcons.ChevronRight, "Step", "arc-agent-loop-step", StepForward);
        var restartBtn = MakeIconBtn(ArcIcons.RotateCcw, "Restart", "arc-agent-loop-restart", Restart);

        var footer = new Div
        {
            Class = "flex flex-wrap items-center justify-between gap-2 border-t border-border-subtle pt-3",
            Children =
            [
                new UIText(isFinished ? Summary : Task)
                {
                    Class = "text-xs text-secondary flex-1 min-w-[180px]",
                },
                new Div
                {
                    Class = "flex items-center gap-1.5 shrink-0",
                    Children = [playBtn, stepBtn, restartBtn, speedRow],
                },
            ],
        };

        var root = new Div
        {
            Children =
            [
                header,
                new Div
                {
                    Class = "flex flex-wrap items-center gap-4",
                    Children = [surface, detailCol],
                },
                footer,
            ],
        };

        return ArcSpecialParts.Style(
            root,
            "arc-agent-loop",
            "flex flex-col gap-4 rounded-surface border border-border bg-surface p-5 shadow-resting",
            Class,
            Rest);
    }

    private static UIButton MakeIconBtn(AwAUI.Svg.SvgDocument glyph, string label, string slot, Action onClick)
    {
        var btn = new UIButton
        {
            Class = "inline-flex items-center gap-1 rounded-pill border border-border bg-surface-raised px-2.5 py-1 text-xs font-medium text-foreground hover:bg-surface-muted cursor-pointer transition-colors",
            OnClick = _ => onClick(),
            Children = [ArcSpecialParts.Glyph(glyph, "size-3.5"), new UIText(label)],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["data-slot"] = slot;
        return btn;
    }

    private static void DrawOrbit(
        DrawingContext dc,
        Rect bounds,
        ArcDesignTokens tokens,
        double orbitProgress,
        int activeStation,
        int iterIndex,
        int iterCount,
        AgentLoopPhase phase,
        int callCount,
        double storyTime)
    {
        float cx = bounds.Center.X;
        float cy = bounds.Center.Y;
        float r = MathF.Min(bounds.Width, bounds.Height) * 0.34f;

        Color ringAccent = phase == AgentLoopPhase.Done
            ? tokens.Success
            : phase == AgentLoopPhase.Stopped
                ? tokens.Danger
                : tokens.Accent;

        // Ambient radial backdrop halo
        var bgAura = new RadialGradientBrush(
            new Point(cx, cy),
            r * 1.48f,
            [
                new GradientStop(0f, ArcSpecialParts.WithAlpha(ringAccent, tokens.IsDark ? 0.16f : 0.10f)),
                new GradientStop(0.65f, ArcSpecialParts.WithAlpha(tokens.Series2, 0.04f)),
                new GradientStop(1f, ArcSpecialParts.WithAlpha(ringAccent, 0f)),
            ]);
        ArcSpecialParts.DrawCircle(dc, cx, cy, r * 1.48f, new Paint(bgAura));

        // Concentric precision guide tracks
        ArcSpecialParts.StrokeCircle(dc, cx, cy, r + 11f, ArcSpecialParts.WithAlpha(tokens.BorderStrong, 0.35f), new Stroke(1f, StrokeCap.Round, StrokeJoin.Round, 4f, OrbitDash));
        ArcSpecialParts.StrokeCircle(dc, cx, cy, r, ArcSpecialParts.WithAlpha(tokens.BorderStrong, 0.75f), new Stroke(2.4f));
        ArcSpecialParts.StrokeCircle(dc, cx, cy, r - 11f, ArcSpecialParts.WithAlpha(tokens.BorderSubtle, 0.55f), new Stroke(1f));

        // Central reasoning core with spoke connections to stations
        for (int i = 0; i < 3; i++)
        {
            float a = StationAngles[i];
            float sx = cx + MathF.Cos(a) * (r - 12f);
            float sy = cy + MathF.Sin(a) * (r - 12f);
            float ix = cx + MathF.Cos(a) * 20f;
            float iy = cy + MathF.Sin(a) * 20f;
            bool isActive = i == activeStation || phase == AgentLoopPhase.Done;
            dc.DrawLine(new Point(ix, iy), new Point(sx, sy), ArcSpecialParts.WithAlpha(isActive ? ringAccent : tokens.BorderStrong, isActive ? 0.45f : 0.22f), new Stroke(isActive ? 1.5f : 1f, StrokeCap.Round));
        }

        float pulse = phase == AgentLoopPhase.Running ? 1f + 0.08f * MathF.Sin((float)(storyTime * 4.2)) : 1f;
        var coreHalo = new RadialGradientBrush(
            new Point(cx, cy),
            30f * pulse,
            [
                new GradientStop(0f, ArcSpecialParts.WithAlpha(ringAccent, 0.34f)),
                new GradientStop(1f, ArcSpecialParts.WithAlpha(ringAccent, 0f)),
            ]);
        ArcSpecialParts.DrawCircle(dc, cx, cy, 30f * pulse, new Paint(coreHalo));
        ArcSpecialParts.DrawCircle(dc, cx, cy, 19f, tokens.SurfaceRaised);
        ArcSpecialParts.StrokeCircle(dc, cx, cy, 19f, ringAccent, new Stroke(2.2f));

        // Iteration progress pips inside core
        float dotSpan = (iterCount - 1) * 7.5f;
        for (int i = 0; i < iterCount; i++)
        {
            float dx = cx - dotSpan * 0.5f + i * 7.5f;
            Color c = i <= iterIndex ? ringAccent : tokens.BorderStrong;
            ArcSpecialParts.DrawCircle(dc, dx, cy, i == iterIndex ? 2.8f : 2.1f, c);
        }

        // Luminous orbital comet trail & head
        double startRad = StationAngles[0];
        double headRad = startRad + orbitProgress * Math.PI * 2.0;
        double trailSweep = Math.Min(Math.PI * 0.95, Math.Max(0.32, orbitProgress * Math.PI * 2.0));
        if (phase == AgentLoopPhase.Done)
        {
            ArcSpecialParts.StrokeCircle(dc, cx, cy, r, tokens.Success, new Stroke(3.6f));
        }
        else
        {
            const int segs = 12;
            for (int seg = 0; seg < segs; seg++)
            {
                double f0 = seg / (double)segs;
                double f1 = (seg + 1) / (double)segs;
                double a0 = headRad - trailSweep * (1.0 - f0);
                double sweep = trailSweep / segs;
                var arc = ArcSpecialParts.BuildArcPath(cx, cy, r, a0, sweep, 10);
                Color segCol = ArcSpecialParts.LerpColor(tokens.Series2, ringAccent, (float)f1);
                dc.StrokePath(
                    arc,
                    ArcSpecialParts.WithAlpha(segCol, (float)(0.08 + 0.90 * f1 * f1)),
                    new Stroke((float)(1.4 + 3.2 * f1), StrokeCap.Round));
            }

            float hx = cx + (float)Math.Cos(headRad) * r;
            float hy = cy + (float)Math.Sin(headRad) * r;
            var headGlow = new RadialGradientBrush(
                new Point(hx, hy),
                14f,
                [
                    new GradientStop(0f, ArcSpecialParts.WithAlpha(new Color(1f, 1f, 1f, 1f), 0.9f)),
                    new GradientStop(0.45f, ArcSpecialParts.WithAlpha(ringAccent, 0.55f)),
                    new GradientStop(1f, ArcSpecialParts.WithAlpha(ringAccent, 0f)),
                ]);
            ArcSpecialParts.DrawCircle(dc, hx, hy, 14f, new Paint(headGlow, tokens.IsDark ? BlendMode.Plus : BlendMode.SrcOver));
            ArcSpecialParts.DrawCircle(dc, hx, hy, 4.4f, ringAccent);
            ArcSpecialParts.DrawCircle(dc, hx, hy, 2.0f, new Color(1f, 1f, 1f, 0.95f));
        }

        // Three station nodes (Gather, Act, Verify)
        for (int i = 0; i < 3; i++)
        {
            float a = StationAngles[i];
            float sx = cx + MathF.Cos(a) * r;
            float sy = cy + MathF.Sin(a) * r;
            bool isActive = i == activeStation || phase == AgentLoopPhase.Done;
            Color nodeColor = i == 0 ? tokens.Series1 : i == 1 ? tokens.Series2 : (phase == AgentLoopPhase.Stopped ? tokens.Danger : tokens.Success);

            if (isActive)
            {
                float haloR = 16f + 3f * MathF.Sin((float)storyTime * 5f + i);
                ArcSpecialParts.DrawCircle(dc, sx, sy, haloR, ArcSpecialParts.WithAlpha(nodeColor, 0.22f));
                ArcSpecialParts.StrokeCircle(dc, sx, sy, haloR, ArcSpecialParts.WithAlpha(nodeColor, 0.35f), new Stroke(1.1f));
            }
            ArcSpecialParts.DrawCircle(dc, sx, sy, 10.5f, tokens.SurfaceRaised);
            ArcSpecialParts.StrokeCircle(dc, sx, sy, 10.5f, isActive ? nodeColor : tokens.BorderStrong, new Stroke(isActive ? 2.5f : 1.5f));
            ArcSpecialParts.DrawCircle(dc, sx, sy, 3.8f, isActive ? nodeColor : tokens.TextMuted);

            // Tool call telemetry pins branching off TakeAction station
            if (i == 1 && activeStation >= 1)
            {
                int pins = Math.Clamp(callCount, 1, 3);
                for (int p = 0; p < pins; p++)
                {
                    float pa = a + (p - (pins - 1) * 0.5f) * 0.38f;
                    float px = sx + MathF.Cos(pa) * 28f;
                    float py = sy + MathF.Sin(pa) * 28f;
                    var p0 = new Point(sx + MathF.Cos(pa) * 11f, sy + MathF.Sin(pa) * 11f);
                    var p1 = new Point(px, py);
                    dc.DrawLine(p0, p1, ArcSpecialParts.WithAlpha(tokens.Series2, 0.72f), new Stroke(1.8f, StrokeCap.Round));
                    float pulseT = (float)((storyTime * 1.8 + p * 0.33) % 1.0);
                    float bx = p0.X + (p1.X - p0.X) * pulseT;
                    float by = p0.Y + (p1.Y - p0.Y) * pulseT;
                    ArcSpecialParts.DrawCircle(dc, bx, by, 2.4f, new Color(1f, 1f, 1f, 0.85f));
                    ArcSpecialParts.DrawCircle(dc, px, py, 4.4f, tokens.SurfaceRaised);
                    ArcSpecialParts.StrokeCircle(dc, px, py, 4.4f, tokens.Series2, new Stroke(1.8f));
                }
            }
        }
    }
}
