using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>What an <see cref="AiSpark"/> is showing.</summary>
public enum AiSparkStatus
{
    Idle,
    Thinking,
    Writing,
    Done,
    Error,
}

/// <summary>Color tone for <see cref="AiSpark"/>.</summary>
public enum AiSparkTone
{
    Accent,
    Foreground,
    Muted,
    Soft,
}

/// <summary>Visual presentation variant of <see cref="AiSpark"/>.</summary>
public enum AiSparkVariant
{
    Mark,
    Pill,
    Avatar,
}

/// <summary>
/// Animated 8-ray Arc AI spark mark: four tapered primary rays and four lighter diagonal rays around a soft core,
/// with status-driven motion (breath, ripple spin, writing heartbeat with orbiting particles, done burst, error shake).
/// </summary>
public sealed partial class AiSpark : Component
{
    private static readonly TimeSpan FrameInterval = TimeSpan.FromMilliseconds(33);
    private static readonly AiSparkStatus[] s_tour =
    [
        AiSparkStatus.Idle,
        AiSparkStatus.Thinking,
        AiSparkStatus.Writing,
        AiSparkStatus.Done,
    ];

    private readonly State<int> _tick = new(0);
    private readonly State<int> _tourIndex = new(0);

    private IDisposable? _timer;
    private TimeSpan _lastClock;
    private bool _hasClock;
    private double _elapsed;
    private double _phaseTime;

    public AiSparkStatus? Status { get; set; }
    public float Size { get; set; } = 36f;
    public AiSparkTone Tone { get; set; } = AiSparkTone.Accent;
    public Color? MarkColor { get; set; }
    public AiSparkVariant Variant { get; set; } = AiSparkVariant.Pill;
    public string? Label { get; set; }
    public double Speed { get; set; } = 1.0;
    public bool Twinkle { get; set; } = true;
    public bool IsPaused { get; set; }
    public string? AccessibleName { get; set; }
    public Action<AiSparkStatus>? OnStatusChanged { get; set; }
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

            double spd = Math.Clamp(Speed, 0.2, 4.0);
            _elapsed += dt * spd;
            if (!Status.HasValue)
            {
                _phaseTime += dt;
                if (_phaseTime >= 2.6)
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

        UseEffect(() =>
        {
            if (IsPaused) StopLoop();
            else EnsureLoop();
            return null;
        }, IsPaused, Status);

        var activeStatus = Status ?? s_tour[tourIdx % s_tour.Length];
        float px = Math.Clamp(Size, 16f, 160f);
        float markBox = Variant == AiSparkVariant.Pill ? Math.Clamp(px * 0.62f, 18f, 28f) : px;
        double t = ArcThemeManager.MotionLevel == ArcMotionLevel.Off ? 0.0 : _elapsed;

        var baseColor = MarkColor ?? Tone switch
        {
            AiSparkTone.Foreground => tokens.Foreground,
            AiSparkTone.Muted => tokens.TextMuted,
            AiSparkTone.Soft => ArcSpecialAiParts.WithAlpha(tokens.Accent, 0.72f),
            _ => tokens.Accent,
        };
        if (activeStatus == AiSparkStatus.Error)
        {
            baseColor = tokens.Danger;
        }
        var diagColor = ArcSpecialAiParts.WithAlpha(baseColor, 0.48f);
        var coreColor = ArcSpecialAiParts.WithAlpha(baseColor, 0.92f);
        var tileColor = ArcSpecialAiParts.WithAlpha(baseColor, 0.13f);

        var canvas = new PaintSurface((dc, rect) =>
        {
            dc.Save();
            dc.Translate(rect.X, rect.Y);
            float dim = MathF.Min(rect.Width, rect.Height);
            float cx = rect.Width * 0.5f;
            float cy = rect.Height * 0.5f;

            if (Variant == AiSparkVariant.Avatar)
            {
                ArcSpecialAiParts.DrawCircle(dc, cx, cy, dim * 0.48f, tileColor);
                dim *= 0.62f;
            }

            float scale = dim / 100f;
            float shakeX = activeStatus == AiSparkStatus.Error
                ? (float)(Math.Sin(t * 24.0) * 4.5 * Math.Exp(-((t % 2.2) * 2.5)))
                : 0f;
            float spinRad = activeStatus switch
            {
                AiSparkStatus.Thinking => (float)(t * 1.45),
                AiSparkStatus.Writing => (float)(t * 0.55),
                _ => 0f,
            };

            dc.Save();
            dc.Translate(cx + shakeX * scale, cy);
            if (MathF.Abs(spinRad) > 0.001f)
            {
                dc.Transform(Matrix3x2.CreateRotation(spinRad));
            }

            // Draw 4 primary tapered rays
            for (int i = 0; i < 4; i++)
            {
                float angleDeg = i * 90f;
                float reach = PrimaryReach(activeStatus, i, t, Twinkle);
                DrawRay(dc, angleDeg, 4f * scale, reach * scale, 6.8f * scale, baseColor);
            }

            // Draw 4 diagonal rays (dots under 20px)
            for (int i = 0; i < 4; i++)
            {
                float angleDeg = 45f + i * 90f;
                if (dim < 20f)
                {
                    float rad = angleDeg * MathF.PI / 180f;
                    ArcSpecialAiParts.DrawCircle(dc, MathF.Cos(rad) * 24f * scale, MathF.Sin(rad) * 24f * scale, 3.6f * scale, diagColor);
                }
                else
                {
                    float reach = DiagonalReach(activeStatus, i, t);
                    DrawRay(dc, angleDeg, 13f * scale, reach * scale, 4.4f * scale, diagColor);
                }
            }

            // Soft core
            float corePulse = activeStatus switch
            {
                AiSparkStatus.Writing => 1f + (float)(Math.Sin(t * 7.0) * 0.16),
                AiSparkStatus.Done => 1.12f,
                _ => 1f + (float)(Math.Sin(t * 2.4) * 0.07),
            };
            ArcSpecialAiParts.DrawCircle(dc, 0f, 0f, 11.5f * corePulse * scale, coreColor);

            // Orbiting particles while Writing (when large enough)
            if (activeStatus == AiSparkStatus.Writing && dim >= 28f)
            {
                for (int p = 0; p < 2; p++)
                {
                    float a = (float)(t * 2.4 + p * Math.PI);
                    float px0 = MathF.Cos(a) * 44f * scale;
                    float py0 = MathF.Sin(a) * 44f * scale;
                    ArcSpecialAiParts.DrawCircle(dc, px0, py0, 3.2f * scale, ArcSpecialAiParts.WithAlpha(baseColor, 0.72f));
                }
            }

            dc.Restore();
            dc.Restore();
        })
        {
            Width = markBox,
            Height = markBox,
            Class = "block shrink-0",
        };
        canvas.Attributes["data-slot"] = "arc-ai-spark-mark";

        string statusText = Label ?? StatusText(activeStatus);
        var children = new NodeList { canvas };
        if (Variant == AiSparkVariant.Pill)
        {
            var lbl = new UIText(statusText)
            {
                Class = ArcSpecialAiParts.Cn(
                    "text-xs font-medium tracking-tight",
                    activeStatus == AiSparkStatus.Error ? "text-danger" : "text-foreground"),
            };
            lbl.Attributes["data-slot"] = "arc-ai-spark-label";
            children.Add(lbl);
        }

        var root = new Div
        {
            OnClick = _ =>
            {
                int next = (_tourIndex.Peek() + 1) % s_tour.Length;
                _tourIndex.Value = next;
                _phaseTime = 0;
                OnStatusChanged?.Invoke(s_tour[next]);
            },
            Children = children,
        };
        root.Attributes["data-status"] = StatusKey(activeStatus);
        root.AriaLabel = AccessibleName ?? statusText;

        string defaults = Variant switch
        {
            AiSparkVariant.Pill => "inline-flex items-center gap-2 rounded-pill border border-border bg-surface px-3 py-1.5 shadow-resting cursor-pointer select-none",
            AiSparkVariant.Avatar => "inline-flex items-center justify-center rounded-pill cursor-pointer select-none",
            _ => "inline-flex items-center justify-center cursor-pointer select-none",
        };

        return ArcSpecialAiParts.Style(root, "arc-ai-spark", defaults, Class, Rest);
    }

    private static float PrimaryReach(AiSparkStatus status, int index, double t, bool twinkle) => status switch
    {
        AiSparkStatus.Thinking => 35f + (float)(Math.Sin(t * 5.2 - index * 1.1) * 9.0),
        AiSparkStatus.Writing => 37f + (float)(Math.Sin(t * 7.5 + (index % 2) * 1.4) * 7.0),
        AiSparkStatus.Done => 44f + (float)(Math.Sin(t * 2.2) * 2.0),
        AiSparkStatus.Error => 28f,
        _ => twinkle ? 36f + (float)(Math.Sin(t * 2.1 + index * 1.57) * 5.0) : 38f,
    };

    private static float DiagonalReach(AiSparkStatus status, int index, double t) => status switch
    {
        AiSparkStatus.Thinking => 15f + (float)(Math.Cos(t * 5.2 - index * 1.1) * 5.5),
        AiSparkStatus.Writing => 17f + (float)(Math.Sin(t * 6.5 + index) * 4.5),
        AiSparkStatus.Done => 21f,
        AiSparkStatus.Error => 10f,
        _ => 14f + (float)(Math.Sin(t * 1.9 + index * 1.57) * 3.0),
    };

    private static void DrawRay(DrawingContext dc, float angleDeg, float start, float reach, float halfW, Color color)
    {
        float rad = (angleDeg - 90f) * MathF.PI / 180f;
        float ca = MathF.Cos(rad);
        float sa = MathF.Sin(rad);
        float px = -sa;
        float py = ca;

        float tipX = ca * (start + reach);
        float tipY = sa * (start + reach);
        float baseX = ca * start;
        float baseY = sa * start;
        float midX = ca * (start + reach * 0.28f);
        float midY = sa * (start + reach * 0.28f);

        var pb = new PathBuilder();
        pb.MoveTo(baseX, baseY);
        pb.QuadTo(new Point(midX + px * halfW, midY + py * halfW), new Point(tipX, tipY));
        pb.QuadTo(new Point(midX - px * halfW, midY - py * halfW), new Point(baseX, baseY));
        pb.Close();
        dc.FillPath(pb.ToPath(), color);
    }

    private static string StatusKey(AiSparkStatus s) => s switch
    {
        AiSparkStatus.Idle => "idle",
        AiSparkStatus.Thinking => "thinking",
        AiSparkStatus.Writing => "writing",
        AiSparkStatus.Done => "done",
        AiSparkStatus.Error => "error",
        _ => "idle",
    };

    private static string StatusText(AiSparkStatus s) => s switch
    {
        AiSparkStatus.Idle => "Ready",
        AiSparkStatus.Thinking => "Thinking",
        AiSparkStatus.Writing => "Writing",
        AiSparkStatus.Done => "Done",
        AiSparkStatus.Error => "Error",
        _ => "Ready",
    };
}
