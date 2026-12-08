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

/// <summary>What a voice assistant is currently doing inside <see cref="VoiceOrb"/>.</summary>
public enum VoiceOrbState
{
    Idle,
    Listening,
    Thinking,
    Speaking,
}

/// <summary>One conversational turn for a <see cref="VoiceOrb"/> demo script.</summary>
public sealed record VoiceOrbScriptTurn(string User, string Assistant);

/// <summary>Curated demo transcript for <see cref="VoiceOrb"/>.</summary>
public static class VoiceOrbSamples
{
    private static readonly VoiceOrbScriptTurn[] s_weekendTrip =
    [
        new("Could you book a table for four near the harbor tonight?",
            "Booked. A table for four at 7:45, and Priya has the details."),
        new("What is the weather going to be like there?",
            "Mild and clear, 18 degrees. A light jacket should do after sunset."),
        new("Remind me to pick up the tickets before we go.",
            "Sure. I'll remind you at six to pick up the tickets."),
    ];

    /// <summary>Three weekend-trip voice exchanges.</summary>
    public static IReadOnlyList<VoiceOrbScriptTurn> WeekendTrip => s_weekendTrip;
}

/// <summary>
/// Glowing fluid voice assistant sphere that breathes at rest, ripples while listening,
/// sweeps a rim highlight while thinking, and pulses organically while speaking.
/// </summary>
public sealed partial class VoiceOrb : Component
{
    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(33);
    private static readonly SpringSpec s_shapeSpring = SpringSpec.FromPhysical(55, 17);
    private static readonly int[] s_orders = [2, 3, 4, 5, 7];
    private static readonly double[] s_wobble = [0.47 / 200, 0.25 / 200, 0, 0.14 / 200, 0];
    private static readonly double[] s_lobes = [0, 0, 0.56 / 200, 0.13 / 200, 0.39 / 200];
    private static readonly double[] s_drift = [0.35, -0.5, 0.8, -0.62, 1.1];

    private static readonly double[] s_idle = [0.302, 0.0085, 0, 1, 0, 1, 0, 0, 0.04, 1];
    private static readonly double[] s_listening = [0.31, 0.004, 0.03, 1.6, 0.45, 1.65, 1, 0, 0.12, 1];
    private static readonly double[] s_thinking = [0.275, 0.003, 0, 2.05, 0, 1.75, 0, 1, 1, 1];
    private static readonly double[] s_speaking = [0.31, 0.004, 0.022, 2, 1, 2.3, 0, 0, 0.6, 1];
    private static readonly double[] s_muted = [0.295, 0.004, 0, 1.2, 0, 0.55, 0, 0, 0.08, 0.35];
    private static readonly VoiceOrbState[] s_states = [VoiceOrbState.Idle, VoiceOrbState.Listening, VoiceOrbState.Thinking, VoiceOrbState.Speaking];

    private readonly State<VoiceOrbState> _state = new(VoiceOrbState.Idle);
    private readonly State<bool> _muted = new(false);
    private readonly State<int> _turnIndex = new(0);
    private readonly State<int> _frame = new(0);

    private readonly double[] _val = [0.302, 0.0085, 0, 1, 0, 1, 0, 0, 0.04, 1];
    private readonly double[] _vel = new double[10];
    private readonly double[] _phase = [0.4, 2.1, 4.0, 1.3, 5.2];
    private double _time;
    private double _bandAngle = -2.3;
    private double _ripplePhase;
    private double _envelope;
    private IDisposable? _timer;

    /// <summary>Optional controlled orb state.</summary>
    public VoiceOrbState? State { get; set; }

    /// <summary>Optional explicit microphone input level (0..1).</summary>
    public double? InputLevel { get; set; }

    /// <summary>Optional explicit assistant speech output level (0..1).</summary>
    public double? OutputLevel { get; set; }

    /// <summary>Optional controlled mute state.</summary>
    public bool? IsMuted { get; set; }

    /// <summary>Diameter of the orb canvas in logical pixels (default 192).</summary>
    public float Size { get; set; } = 192f;

    /// <summary>Primary tint color; defaults to the theme accent.</summary>
    public Color? Tint { get; set; }

    /// <summary>Secondary tint color; defaults to <see cref="ArcDesignTokens.Series2"/>.</summary>
    public Color? Tint2 { get; set; }

    /// <summary>Whether to render the state and mute controls beneath the orb (default true).</summary>
    public bool ShowControls { get; set; } = true;

    /// <summary>Whether to show the live caption line beneath the orb (default true).</summary>
    public bool ShowTranscript { get; set; } = true;

    /// <summary>Accessible name for the voice orb.</summary>
    public string Label { get; set; } = "Voice assistant";

    /// <summary>Optional script turns shown in the transcript caption.</summary>
    public IReadOnlyList<VoiceOrbScriptTurn>? Script { get; set; }

    /// <summary>Invoked when the orb state changes interactively.</summary>
    public Action<VoiceOrbState>? OnStateChanged { get; set; }

    /// <summary>Invoked when mute is toggled.</summary>
    public Action<bool>? OnMuteChanged { get; set; }

    /// <summary>Additional Tailwind classes merged onto the root container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        _timer?.Dispose();
        _timer = null;
    }

    protected override Node Build()
    {
        _ = _frame.Value;
        var currentState = State ?? _state.Value;
        bool muted = IsMuted ?? _muted.Value;
        var tokens = ArcThemeManager.Tokens;
        var motion = ArcThemeManager.MotionLevel;

        if (motion == ArcMotionLevel.Full)
        {
            EnsureTimer();
        }
        else
        {
            var snapTargets = TargetsOf(currentState, muted);
            Array.Copy(snapTargets, _val, _val.Length);
        }

        float size = Math.Clamp(Size, 96f, 360f);
        Color primary = Tint ?? tokens.Accent;
        Color secondary = Tint2 ?? tokens.Series2;
        Color neutral = tokens.TextMuted;

        var surface = new PaintSurface((dc, rect) => PaintOrb(dc, rect, primary, secondary, neutral, tokens.SurfaceRaised))
        {
            Width = size,
            Height = size,
            Class = "block pointer-events-none",
            Style = FormattableString.Invariant($"width:{size:0}px;height:{size:0}px;"),
        };
        surface.Attributes["data-slot"] = "arc-voice-orb-canvas";

        var orbTrigger = new UIButton
        {
            AriaLabel = Label,
            Class = "relative inline-flex items-center justify-center rounded-pill outline-none focus-visible:ring-2 focus-visible:ring-focus-ring cursor-pointer transition-transform active:scale-95",
            Style = FormattableString.Invariant($"width:{size:0}px;height:{size:0}px;"),
            OnClick = _ => CycleState(currentState),
            Children = [surface],
        };
        orbTrigger.Attributes["type"] = "button";
        orbTrigger.Attributes["data-slot"] = "arc-voice-orb-trigger";

        var children = new NodeList { orbTrigger };

        if (ShowTranscript)
        {
            var script = Script is { Count: > 0 } s ? s : VoiceOrbSamples.WeekendTrip;
            var turn = script[_turnIndex.Value % script.Count];
            string caption = currentState switch
            {
                VoiceOrbState.Listening => muted ? "Microphone muted" : turn.User,
                VoiceOrbState.Thinking => "Thinking through options...",
                VoiceOrbState.Speaking => turn.Assistant,
                _ => "Tap the orb to start a voice session.",
            };
            string captionClass = currentState switch
            {
                VoiceOrbState.Speaking => "text-sm font-medium text-foreground text-center max-w-[280px]",
                VoiceOrbState.Listening => "text-sm text-secondary text-center max-w-[280px]",
                _ => "text-xs text-muted text-center max-w-[280px]",
            };
            var transcript = new Div
            {
                Class = "min-h-[40px] flex items-center justify-center px-2",
                Children = [new UIText(caption) { Class = captionClass }],
            };
            transcript.Attributes["data-slot"] = "arc-voice-orb-transcript";
            children.Add(transcript);
        }

        if (ShowControls)
        {
            var stateButtons = new NodeList();
            for (int i = 0; i < s_states.Length; i++)
            {
                var st = s_states[i];
                bool active = st == currentState;
                var stBtn = new UIButton
                {
                    Key = st.ToString(),
                    Class = ArcSpecialParts.Cn(
                        "inline-flex h-7 items-center rounded-pill px-2.5 text-xs font-medium transition-colors outline-none focus-visible:ring-2 focus-visible:ring-focus-ring cursor-pointer",
                        active ? "bg-foreground text-background" : "text-secondary hover:bg-surface-muted hover:text-foreground"),
                    OnClick = _ => SelectState(st),
                    Children = [new UIText(StateLabel(st))],
                };
                stBtn.Attributes["type"] = "button";
                stBtn.Attributes["data-slot"] = "arc-voice-orb-state";
                stateButtons.Add(stBtn);
            }

            var muteBtn = new UIButton
            {
                AriaLabel = muted ? "Unmute microphone" : "Mute microphone",
                Class = ArcSpecialParts.Cn(
                    "inline-flex size-7 items-center justify-center rounded-pill border transition-colors outline-none focus-visible:ring-2 focus-visible:ring-focus-ring cursor-pointer",
                    muted
                        ? "border-danger bg-danger-subtle text-danger"
                        : "border-border bg-surface text-secondary hover:bg-surface-muted hover:text-foreground"),
                OnClick = _ =>
                {
                    bool next = !muted;
                    _muted.Value = next;
                    OnMuteChanged?.Invoke(next);
                },
                Children = [ArcSpecialParts.Glyph(ArcIcons.Mic, "size-3.5 pointer-events-none")],
            };
            muteBtn.Attributes["type"] = "button";
            muteBtn.Attributes["data-slot"] = "arc-voice-orb-mute";

            children.Add(new Div
            {
                Class = "flex flex-wrap items-center justify-center gap-1.5 rounded-pill border border-border bg-surface p-1 shadow-resting",
                Children = [.. stateButtons, muteBtn],
            });
        }

        var root = new Div
        {
            Role = Role.Region,
            AriaLabel = Label,
            Children = children,
        };
        return ArcSpecialParts.Style(
            root,
            "arc-voice-orb",
            "inline-flex flex-col items-center gap-3 rounded-surface border border-border bg-surface-raised p-5 text-foreground shadow-raised",
            Class,
            Rest);
    }

    private void CycleState(VoiceOrbState current)
    {
        var next = current switch
        {
            VoiceOrbState.Idle => VoiceOrbState.Listening,
            VoiceOrbState.Listening => VoiceOrbState.Thinking,
            VoiceOrbState.Thinking => VoiceOrbState.Speaking,
            _ => VoiceOrbState.Idle,
        };
        if (next == VoiceOrbState.Idle)
        {
            _turnIndex.Update(v => v + 1);
        }
        SelectState(next);
    }

    private void SelectState(VoiceOrbState next)
    {
        _state.Value = next;
        OnStateChanged?.Invoke(next);
    }

    private void EnsureTimer()
    {
        if (_timer is not null || Root?.Clock is null) return;
        _timer = Root.Clock.Schedule(s_frameInterval, StepFrame);
    }

    private void StepFrame()
    {
        _timer = null;
        if (ArcThemeManager.Peek().MotionLevel != ArcMotionLevel.Full) return;

        double dt = s_frameInterval.TotalSeconds;
        _time += dt;
        var st = State ?? _state.Peek();
        bool muted = IsMuted ?? _muted.Peek();
        double[] target = TargetsOf(st, muted);

        for (int i = 0; i < _val.Length; i++)
        {
            ArcSpecialParts.StepSpring(ref _val[i], ref _vel[i], target[i], dt, in s_shapeSpring);
        }

        double rawLevel = st switch
        {
            VoiceOrbState.Listening when !muted => InputLevel ?? SimulatedLevel(_time, 1.0),
            VoiceOrbState.Speaking => OutputLevel ?? SimulatedLevel(_time, 1.35),
            _ => 0.0,
        };
        double rate = rawLevel > _envelope ? 14.0 : 5.5;
        _envelope += (rawLevel - _envelope) * Math.Min(1.0, dt * rate);

        for (int i = 0; i < _phase.Length; i++)
        {
            _phase[i] += s_drift[i] * dt * (1.0 + _val[8] * 1.4);
        }
        _bandAngle += (160.0 * Math.PI / 180.0) * dt;
        _ripplePhase = (_ripplePhase + dt * (0.45 + _envelope * 0.75)) % 1.0;

        _frame.Update(v => v + 1);
        EnsureTimer();
    }

    private void PaintOrb(DrawingContext dc, Rect rect, Color tint1, Color tint2, Color neutral, Color highlightTint)
    {
        float size = MathF.Min(rect.Width, rect.Height);
        if (size <= 4f) return;
        float cx = rect.Center.X;
        float cy = rect.Center.Y;

        float sat = (float)Math.Clamp(_val[9], 0.1, 1.0);
        Color c1 = ArcSpecialParts.LerpColor(neutral, tint1, sat);
        Color c2 = ArcSpecialParts.LerpColor(neutral, tint2, sat);

        double breath = Math.Sin(_time * (2.0 * Math.PI / 5.027)) * _val[1];
        float baseR = (float)((_val[0] + breath + _val[2] * _envelope) * size);

        // Soft outer halo
        float haloR = size * 0.47f;
        float haloAlpha = (float)Math.Clamp(0.14 * _val[5] + 0.10 * _envelope, 0.05, 0.42);
        var haloBrush = new RadialGradientBrush(
            new Point(cx, cy),
            haloR,
            [
                new GradientStop(0.25f, ArcSpecialParts.WithAlpha(c1, haloAlpha)),
                new GradientStop(0.72f, ArcSpecialParts.WithAlpha(c2, haloAlpha * 0.45f)),
                new GradientStop(1f, ArcSpecialParts.WithAlpha(c2, 0f)),
            ]);
        ArcSpecialParts.DrawCircle(dc, cx, cy, haloR, (Paint)haloBrush);

        // Listening ripples
        if (_val[6] > 0.04)
        {
            for (int r = 0; r < 2; r++)
            {
                double u = (_ripplePhase + r * 0.5) % 1.0;
                float rr = baseR + (float)(u * (size * 0.46f - baseR));
                float a = (float)(Math.Sin(u * Math.PI) * 0.45 * _val[6] * (0.4 + 0.6 * _envelope));
                ArcSpecialParts.StrokeCircle(dc, cx, cy, rr, ArcSpecialParts.WithAlpha(c1, a), new Stroke(1.6f));
            }
        }

        // Organic harmonic outline
        const int points = 72;
        var pb = new PathBuilder();
        for (int i = 0; i <= points; i++)
        {
            double theta = i / (double)points * Math.PI * 2.0;
            double dr = 0.0;
            for (int h = 0; h < s_orders.Length; h++)
            {
                double amp = (s_wobble[h] * _val[3] + s_lobes[h] * _val[4] * (0.55 + 0.85 * _envelope)) * size * 3.8;
                dr += amp * Math.Sin(s_orders[h] * theta + _phase[h]);
            }
            float rad = MathF.Max(8f, baseR + (float)dr);
            float px = cx + (float)Math.Cos(theta) * rad;
            float py = cy + (float)Math.Sin(theta) * rad;
            if (i == 0) pb.MoveTo(px, py);
            else pb.LineTo(px, py);
        }
        pb.Close();
        var orbPath = pb.ToPath();

        // Swirled marble radial fill
        float fx = cx + MathF.Cos((float)_time * 0.9f) * baseR * 0.28f;
        float fy = cy + MathF.Sin((float)_time * 1.1f) * baseR * 0.28f;
        var bodyBrush = new RadialGradientBrush(
            new Point(cx, cy),
            baseR * 1.15f,
            new Point(fx, fy),
            baseR * 0.12f,
            [
                new GradientStop(0f, ArcSpecialParts.LerpColor(c1, Color.FromRgba(255, 255, 255, 255), 0.42f)),
                new GradientStop(0.55f, c1),
                new GradientStop(1f, ArcSpecialParts.LerpColor(c2, Color.FromRgba(12, 14, 24, 255), 0.35f)),
            ]);
        dc.FillPath(orbPath, (Paint)bodyBrush);

        // Specular sheen highlight
        var sheen = new RadialGradientBrush(
            new Point(cx - baseR * 0.28f, cy - baseR * 0.32f),
            baseR * 0.55f,
            [
                new GradientStop(0f, ArcSpecialParts.WithAlpha(highlightTint, 0.48f)),
                new GradientStop(1f, ArcSpecialParts.WithAlpha(highlightTint, 0f)),
            ]);
        dc.FillPath(orbPath, (Paint)sheen);

        // Thinking rotating bright rim band
        if (_val[7] > 0.04)
        {
            var arc = ArcSpecialParts.BuildArcPath(cx, cy, baseR + 3.5f, _bandAngle, Math.PI * 0.62, 32);
            dc.StrokePath(
                arc,
                ArcSpecialParts.WithAlpha(Color.FromRgba(255, 255, 255, 255), (float)(0.85 * _val[7])),
                new Stroke(3.2f, StrokeCap.Round));
        }
    }

    private static double[] TargetsOf(VoiceOrbState state, bool muted) => state switch
    {
        VoiceOrbState.Listening => muted ? s_muted : s_listening,
        VoiceOrbState.Thinking => s_thinking,
        VoiceOrbState.Speaking => s_speaking,
        _ => s_idle,
    };

    private static double SimulatedLevel(double t, double speed)
    {
        double a = 0.5 + 0.5 * Math.Sin(t * 4.2 * speed);
        double b = 0.5 + 0.5 * Math.Sin(t * 7.9 * speed + 1.3);
        double gate = Math.Sin(t * 1.4 * speed) > -0.35 ? 1.0 : 0.15;
        return Math.Clamp((0.25 + 0.55 * a * b) * gate, 0.05, 0.95);
    }

    private static string StateLabel(VoiceOrbState state) => state switch
    {
        VoiceOrbState.Listening => "Listen",
        VoiceOrbState.Thinking => "Think",
        VoiceOrbState.Speaking => "Speak",
        _ => "Idle",
    };
}
