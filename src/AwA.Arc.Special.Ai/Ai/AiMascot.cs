using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>What the assistant behind an <see cref="AiMascot"/> is doing.</summary>
public enum AiMascotStatus
{
    Idle,
    Listening,
    Thinking,
    Writing,
    Done,
    Error,
}

/// <summary>Where an <see cref="AiMascot"/>'s body color comes from.</summary>
public enum AiMascotTone
{
    Accent,
    Ink,
    Soft,
}

/// <summary>When an <see cref="AiMascot"/>'s eyes follow the pointer.</summary>
public enum AiMascotPointerFollow
{
    Hover,
    Page,
    Never,
}

/// <summary>
/// Animated Arc AI pebble mascot with pill eyes, subtle form shade, contact shadow, and expressive companion dot.
/// Leave <see cref="Status"/> unset to tour through every state on a loop.
/// </summary>
public sealed partial class AiMascot : Component
{
    private static readonly TimeSpan FrameInterval = TimeSpan.FromMilliseconds(33);
    private static readonly AiMascotStatus[] s_tour =
    [
        AiMascotStatus.Idle,
        AiMascotStatus.Listening,
        AiMascotStatus.Thinking,
        AiMascotStatus.Writing,
        AiMascotStatus.Done,
        AiMascotStatus.Error,
    ];

    private readonly State<int> _tick = new(0);
    private readonly State<int> _tourIndex = new(0);
    private readonly State<float> _gazeX = new(0f);
    private readonly State<float> _gazeY = new(0f);
    private readonly Ref<Element> _stageRef = new();

    private IDisposable? _timer;
    private TimeSpan _lastClock;
    private bool _hasClock;
    private double _elapsed;
    private double _phaseTime;

    public AiMascotStatus? Status { get; set; }
    public float Size { get; set; } = 96f;
    public AiMascotTone Tone { get; set; } = AiMascotTone.Accent;
    public Color? BodyColor { get; set; }
    public Color? EyeColor { get; set; }
    public Color? DotColor { get; set; }
    public AiMascotPointerFollow FollowPointer { get; set; } = AiMascotPointerFollow.Hover;
    public bool ShowCompanion { get; set; } = true;
    public bool ShowGround { get; set; } = true;
    public bool IsPaused { get; set; }
    public string AssistantName { get; set; } = "Arc";
    public string? Label { get; set; }
    public Action<AiMascotStatus>? OnStatusChanged { get; set; }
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
        if (_timer is not null || !IsMounted || IsPaused || Root?.Clock is not { } clock) return;
        _lastClock = clock.Now;
        _hasClock = true;

        void ScheduleNext() => _timer = clock.Schedule(FrameInterval, OnFrame);

        void OnFrame()
        {
            _timer = null;
            if (!IsMounted || IsPaused || Root?.Clock is not { } clk) return;
            double dt = _hasClock ? (clk.Now - _lastClock).TotalSeconds : 0.033;
            _lastClock = clk.Now;
            if (dt <= 0.0001 || dt > 0.2) dt = 0.033;

            _elapsed += dt;
            if (!Status.HasValue)
            {
                _phaseTime += dt;
                if (_phaseTime >= 2.8)
                {
                    _phaseTime = 0;
                    int next = (_tourIndex.Peek() + 1) % s_tour.Length;
                    _tourIndex.Value = next;
                    OnStatusChanged?.Invoke(s_tour[next]);
                }
            }
            _tick.Value = _tick.Peek() + 1;
            ScheduleNext();
        }

        ScheduleNext();
    }

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        _ = _tick.Value;
        int tourIdx = _tourIndex.Value;
        float gx = _gazeX.Value;
        float gy = _gazeY.Value;

        UseEffect(() =>
        {
            if (IsPaused) StopLoop();
            else EnsureLoop();
            return null;
        }, IsPaused, Status);

        var activeStatus = Status ?? s_tour[tourIdx % s_tour.Length];
        float px = Math.Clamp(Size, 24f, 200f);
        bool compact = px < 56f;
        double t = ArcThemeManager.MotionLevel == ArcMotionLevel.Off ? 0.0 : _elapsed;

        var (bodyCol, eyeCol, dotCol, strokeCol) = ResolveColors(tokens, Tone, BodyColor, EyeColor, DotColor);
        if (activeStatus == AiMascotStatus.Error)
        {
            dotCol = tokens.Danger;
        }

        var canvas = new PaintSurface((dc, rect) =>
        {
            dc.Save();
            dc.Translate(rect.X, rect.Y);
            float scale = MathF.Min(rect.Width, rect.Height) / 100f;
            float ox = (rect.Width - 100f * scale) * 0.5f;
            float oy = (rect.Height - 100f * scale) * 0.5f;
            dc.Translate(ox, oy);

            // Compute status animation kinematics
            float bobY = activeStatus switch
            {
                AiMascotStatus.Idle => (float)(Math.Sin(t * 2.2) * 2.0),
                AiMascotStatus.Listening => (float)(Math.Sin(t * 3.4) * 1.4 - 1.5),
                AiMascotStatus.Thinking => (float)(Math.Sin(t * 2.6) * 2.4 - 1.0),
                AiMascotStatus.Writing => (float)(Math.Sin(t * 5.0) * 0.8 + 1.8),
                AiMascotStatus.Done => (float)(-Math.Abs(Math.Sin(t * 3.0)) * 2.6),
                AiMascotStatus.Error => 0f,
                _ => 0f,
            };
            float shakeX = activeStatus == AiMascotStatus.Error
                ? (float)(Math.Sin(t * 22.0) * 3.2 * Math.Exp(-((t % 2.4) * 2.2)))
                : 0f;

            // Ground shadow & writing line
            if (ShowGround)
            {
                float shadowScale = Math.Clamp(1f - bobY * 0.025f, 0.78f, 1.12f);
                float sw = 44f * shadowScale * scale;
                float sh = 7f * shadowScale * scale;
                dc.FillEllipse(
                    new Rect((50f - sw / scale * 0.5f) * scale, 86.5f * scale, sw, sh),
                    ArcSpecialAiParts.WithAlpha(tokens.Foreground, tokens.IsDark ? 0.22f : 0.10f));

                if (activeStatus == AiMascotStatus.Writing)
                {
                    float progress = (float)((t * 0.55) % 1.0);
                    float lx0 = 24f * scale;
                    float lx1 = (24f + 52f * progress) * scale;
                    dc.DrawLine(
                        new Point(lx0, 91f * scale),
                        new Point(lx1, 91f * scale),
                        ArcSpecialAiParts.WithAlpha(dotCol, 0.65f),
                        new Stroke(MathF.Max(1.5f, 2.2f * scale), StrokeCap.Round));
                }
            }

            // Companion dot position (orbits behind/in front during Thinking)
            float dotX = 85f;
            float dotY = 30f + (float)(Math.Sin(t * 2.5) * 3.5);
            float dotR = compact ? 5.2f : 4.4f;
            bool dotBehind = false;

            if (activeStatus == AiMascotStatus.Listening)
            {
                dotR = 4.6f + (float)(Math.Abs(Math.Sin(t * 6.0)) * 3.2);
                dotX = 84f;
                dotY = 34f;
            }
            else if (activeStatus == AiMascotStatus.Thinking)
            {
                double ang = t * 2.7;
                dotX = 50f + (float)(Math.Cos(ang) * 39.0);
                dotY = 44f + (float)(Math.Sin(ang) * 14.0);
                dotBehind = Math.Sin(ang) < 0;
                dotR = dotBehind ? 3.5f : 5.0f;
            }
            else if (activeStatus == AiMascotStatus.Writing)
            {
                float prog = (float)((t * 0.55) % 1.0);
                dotX = 24f + 52f * prog;
                dotY = 85f + (float)(Math.Sin(t * 14.0) * 1.4);
                dotR = 3.8f;
            }
            else if (activeStatus == AiMascotStatus.Done)
            {
                dotX = 84f;
                dotY = 26f + (float)(Math.Sin(t * 3.2) * 1.6);
            }
            else if (activeStatus == AiMascotStatus.Error)
            {
                dotX = 83f;
                dotY = 64f;
                dotR = 3.6f;
            }

            if (ShowCompanion && dotBehind)
            {
                ArcSpecialAiParts.DrawCircle(dc, dotX * scale, dotY * scale, dotR * scale, ArcSpecialAiParts.WithAlpha(dotCol, 0.72f));
            }

            // Pebble body path
            float bx = shakeX;
            float by = bobY;
            var bodyPb = new PathBuilder();
            bodyPb.MoveTo((50f + bx) * scale, (30f + by) * scale);
            bodyPb.CubicTo(new Point((69f + bx) * scale, (30f + by) * scale), new Point((81f + bx) * scale, (42f + by) * scale), new Point((81f + bx) * scale, (58f + by) * scale));
            bodyPb.CubicTo(new Point((81f + bx) * scale, (74f + by) * scale), new Point((68f + bx) * scale, (82f + by) * scale), new Point((50f + bx) * scale, (82f + by) * scale));
            bodyPb.CubicTo(new Point((32f + bx) * scale, (82f + by) * scale), new Point((19f + bx) * scale, (74f + by) * scale), new Point((19f + bx) * scale, (58f + by) * scale));
            bodyPb.CubicTo(new Point((19f + bx) * scale, (42f + by) * scale), new Point((31f + bx) * scale, (30f + by) * scale), new Point((50f + bx) * scale, (30f + by) * scale));
            bodyPb.Close();
            var bodyPath = bodyPb.ToPath();
            dc.FillPath(bodyPath, bodyCol);

            // Subtle lower-right form shade highlight
            dc.FillEllipse(
                new Rect((30f + bx) * scale, (35f + by) * scale, 26f * scale, 12f * scale),
                ArcSpecialAiParts.WithAlpha(eyeCol, Tone == AiMascotTone.Soft ? 0.08f : 0.14f));

            if (strokeCol.HasValue)
            {
                dc.StrokePath(bodyPath, strokeCol.Value, new Stroke(MathF.Max(1f, 1.5f * scale)));
            }

            // Eyes & expressions
            float eyeOffX = gx * 4.2f + activeStatus switch
            {
                AiMascotStatus.Thinking => (float)(Math.Cos(t * 2.7) * 2.4),
                AiMascotStatus.Writing => -4.5f + 9f * (float)((t * 0.55) % 1.0),
                _ => (float)(Math.Sin(t * 0.7) * 1.4),
            };
            float eyeOffY = gy * 3.0f + activeStatus switch
            {
                AiMascotStatus.Thinking => -4.2f,
                AiMascotStatus.Writing => 5.0f,
                AiMascotStatus.Listening => -1.5f,
                _ => 0f,
            };

            float leftEyeX = 39.5f + bx + eyeOffX;
            float rightEyeX = 60.5f + bx + eyeOffX;
            float eyeY = 54.5f + by + eyeOffY;

            if (activeStatus == AiMascotStatus.Done)
            {
                var squintStroke = new Stroke(MathF.Max(1.6f, 2.8f * scale), StrokeCap.Round, StrokeJoin.Round);
                DrawSquintArc(dc, leftEyeX, eyeY, scale, eyeCol, squintStroke);
                DrawSquintArc(dc, rightEyeX, eyeY, scale, eyeCol, squintStroke);
            }
            else
            {
                bool blinking = (t % 3.9) > 3.74;
                float eyeW = activeStatus == AiMascotStatus.Listening ? 6.6f : 5.8f;
                float eyeH = blinking ? 1.8f : (activeStatus == AiMascotStatus.Listening ? 12.2f : 10.4f);
                dc.FillRoundRect(
                    new RoundRect(new Rect((leftEyeX - eyeW * 0.5f) * scale, (eyeY - eyeH * 0.5f) * scale, eyeW * scale, eyeH * scale), eyeW * 0.5f * scale),
                    eyeCol);
                dc.FillRoundRect(
                    new RoundRect(new Rect((rightEyeX - eyeW * 0.5f) * scale, (eyeY - eyeH * 0.5f) * scale, eyeW * scale, eyeH * scale), eyeW * 0.5f * scale),
                    eyeCol);

                if (activeStatus == AiMascotStatus.Error)
                {
                    var browStroke = new Stroke(MathF.Max(1.4f, 2.4f * scale), StrokeCap.Round);
                    dc.DrawLine(new Point((leftEyeX - 4.5f) * scale, (eyeY - 8.5f) * scale), new Point((leftEyeX + 3.5f) * scale, (eyeY - 11.0f) * scale), eyeCol, browStroke);
                    dc.DrawLine(new Point((rightEyeX + 4.5f) * scale, (eyeY - 8.5f) * scale), new Point((rightEyeX - 3.5f) * scale, (eyeY - 11.0f) * scale), eyeCol, browStroke);
                }
            }

            // Foreground companion dot or sparkle
            if (ShowCompanion && !dotBehind)
            {
                if (activeStatus == AiMascotStatus.Done)
                {
                    DrawSparkleStar(dc, dotX * scale, dotY * scale, 7.5f * scale, dotCol);
                }
                else
                {
                    if (activeStatus == AiMascotStatus.Listening)
                    {
                        ArcSpecialAiParts.DrawCircle(dc, dotX * scale, dotY * scale, (dotR + 3.4f) * scale, ArcSpecialAiParts.WithAlpha(dotCol, 0.22f));
                    }
                    ArcSpecialAiParts.DrawCircle(dc, dotX * scale, dotY * scale, dotR * scale, dotCol);
                }
            }

            dc.Restore();
        })
        {
            Width = px,
            Height = px,
            Class = "block shrink-0",
        };

        string statusText = Label ?? StatusText(activeStatus);
        var stage = new Div
        {
            Ref = _stageRef,
            Class = "relative inline-flex items-center justify-center rounded-surface cursor-pointer select-none",
            OnPointerMove = FollowPointer == AiMascotPointerFollow.Never ? null : HandlePointerMove,
            OnPointerLeave = _ =>
            {
                _gazeX.Value = 0f;
                _gazeY.Value = 0f;
            },
            OnClick = _ =>
            {
                int next = (_tourIndex.Peek() + 1) % s_tour.Length;
                _tourIndex.Value = next;
                _phaseTime = 0;
                OnStatusChanged?.Invoke(s_tour[next]);
            },
            Children = [canvas],
        };
        stage.Attributes["data-slot"] = "arc-ai-mascot-stage";
        stage.Attributes["data-status"] = StatusKey(activeStatus);
        stage.AriaLabel = FormattableString.Invariant($"{AssistantName}: {statusText}");

        var rootChildren = new NodeList { stage };
        if (!compact)
        {
            var badge = new Span(statusText)
            {
                Class = ArcSpecialAiParts.Cn(
                    "inline-flex items-center gap-1.5 rounded-pill border px-2.5 py-0.5 text-[11px] font-medium",
                    activeStatus == AiMascotStatus.Error
                        ? "border-danger/30 bg-danger-subtle text-danger"
                        : "border-border-subtle bg-surface-muted/70 text-secondary"),
            };
            badge.Attributes["data-slot"] = "arc-ai-mascot-label";
            rootChildren.Add(badge);
        }

        return ArcSpecialAiParts.Style(
            new Div { Children = rootChildren },
            "arc-ai-mascot",
            "inline-flex flex-col items-center gap-2 text-foreground",
            Class,
            Rest);
    }

    private void HandlePointerMove(PointerEvent e)
    {
        if (_stageRef.Current is not { } el) return;
        var rect = el.BoundingRect;
        if (!rect.IsFinite || rect.Width <= 0f) rect = el.GetBoundingClientRect();
        float cx = rect.Left + rect.Width * 0.5f;
        float cy = rect.Top + rect.Height * 0.5f;
        float nx = Math.Clamp((e.Position.X - cx) / MathF.Max(20f, rect.Width * 0.5f), -1f, 1f);
        float ny = Math.Clamp((e.Position.Y - cy) / MathF.Max(20f, rect.Height * 0.5f), -1f, 1f);
        _gazeX.Value = nx;
        _gazeY.Value = ny;
    }

    private static (Color Body, Color Eye, Color Dot, Color? Border) ResolveColors(
        ArcDesignTokens tokens, AiMascotTone tone, Color? body, Color? eye, Color? dot)
    {
        var (b, e, d, border) = tone switch
        {
            AiMascotTone.Ink => (tokens.Foreground, tokens.Background, tokens.Accent, (Color?)null),
            AiMascotTone.Soft => (tokens.SurfaceMuted, tokens.Foreground, tokens.Accent, (Color?)tokens.Border),
            _ => (tokens.Accent, tokens.AccentForeground, tokens.Accent, (Color?)null),
        };
        return (body ?? b, eye ?? e, dot ?? d, border);
    }

    private static void DrawSquintArc(DrawingContext dc, float cx, float cy, float scale, Color color, Stroke stroke)
    {
        var pb = new PathBuilder();
        pb.MoveTo((cx - 4.8f) * scale, (cy + 1.6f) * scale);
        pb.QuadTo(new Point(cx * scale, (cy - 4.8f) * scale), new Point((cx + 4.8f) * scale, (cy + 1.6f) * scale));
        dc.StrokePath(pb.ToPath(), color, stroke);
    }

    private static void DrawSparkleStar(DrawingContext dc, float cx, float cy, float r, Color color)
    {
        var pb = new PathBuilder();
        pb.MoveTo(cx, cy - r);
        pb.CubicTo(new Point(cx + r * 0.14f, cy - r * 0.24f), new Point(cx + r * 0.24f, cy - r * 0.14f), new Point(cx + r, cy));
        pb.CubicTo(new Point(cx + r * 0.24f, cy + r * 0.14f), new Point(cx + r * 0.14f, cy + r * 0.24f), new Point(cx, cy + r));
        pb.CubicTo(new Point(cx - r * 0.14f, cy + r * 0.24f), new Point(cx - r * 0.24f, cy + r * 0.14f), new Point(cx - r, cy));
        pb.CubicTo(new Point(cx - r * 0.24f, cy - r * 0.14f), new Point(cx - r * 0.14f, cy - r * 0.24f), new Point(cx, cy - r));
        pb.Close();
        dc.FillPath(pb.ToPath(), color);
    }

    private static string StatusKey(AiMascotStatus s) => s switch
    {
        AiMascotStatus.Idle => "idle",
        AiMascotStatus.Listening => "listening",
        AiMascotStatus.Thinking => "thinking",
        AiMascotStatus.Writing => "writing",
        AiMascotStatus.Done => "done",
        AiMascotStatus.Error => "error",
        _ => "idle",
    };

    private static string StatusText(AiMascotStatus s) => s switch
    {
        AiMascotStatus.Idle => "Idle",
        AiMascotStatus.Listening => "Listening",
        AiMascotStatus.Thinking => "Thinking",
        AiMascotStatus.Writing => "Writing",
        AiMascotStatus.Done => "Done",
        AiMascotStatus.Error => "Error",
        _ => "Idle",
    };
}
