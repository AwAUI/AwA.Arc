using System;
using System.Globalization;
using System.Numerics;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>Behavioral state of <see cref="GhostMascot"/>.</summary>
public enum GhostMascotStatus
{
    Idle = 0,
    Listening = 1,
    Thinking = 2,
    Writing = 3,
    Done = 4,
    Error = 5,
}

/// <summary>Color treatment for <see cref="GhostMascot"/>.</summary>
public enum GhostMascotTone
{
    Neutral = 0,
    Accent = 1,
    Muted = 2,
}

/// <summary>
/// Animated floating ghost assistant mascot with a traveling two-wave hem, expressive eyes,
/// thinking swirl, writing pen, completion sparkle, and smooth state transitions.
/// </summary>
public sealed partial class GhostMascot : Component
{
    private static readonly GhostMascotStatus[] s_showcaseOrder =
    [
        GhostMascotStatus.Idle,
        GhostMascotStatus.Listening,
        GhostMascotStatus.Thinking,
        GhostMascotStatus.Writing,
        GhostMascotStatus.Done,
        GhostMascotStatus.Error,
    ];

    private readonly State<int> _frame = new(0);
    private readonly State<GhostMascotStatus> _showcaseStatus = new(GhostMascotStatus.Idle);

    private IDisposable? _timer;
    private double _timeSec;
    private double _showcaseElapsed;
    private int _showcaseIndex;
    private GhostMascotStatus _lastObserved = GhostMascotStatus.Idle;

    /// <summary>Explicit status. Leave null to cycle through all states automatically.</summary>
    public GhostMascotStatus? Status { get; set; }

    /// <summary>Square canvas size in logical pixels (24 to 180).</summary>
    public float Size { get; set; } = 96f;

    /// <summary>Color tone for the sheet and mark accents.</summary>
    public GhostMascotTone Tone { get; set; } = GhostMascotTone.Accent;

    /// <summary>Optional custom sheet fill color.</summary>
    public Color? SheetColor { get; set; }

    /// <summary>Optional custom eye/feature color.</summary>
    public Color? EyeColor { get; set; }

    /// <summary>Shows the soft ground shadow below the floating ghost.</summary>
    public bool ShowGround { get; set; } = true;

    /// <summary>Shows a compact status caption below the mascot.</summary>
    public bool ShowStatusLabel { get; set; } = true;

    /// <summary>Pauses all motion on the current pose.</summary>
    public bool IsPaused { get; set; }

    /// <summary>Assistant name for accessibility labels.</summary>
    public string AssistantName { get; set; } = "Assistant";

    /// <summary>Invoked when the displayed status changes (e.g. during showcase cycling or click).</summary>
    public Action<GhostMascotStatus>? OnStatusChanged { get; set; }

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnMount() => EnsureLoop();

    protected override void OnUnmount()
    {
        _timer?.Dispose();
        _timer = null;
    }

    private void EnsureLoop()
    {
        if (_timer is not null || !IsMounted || Root?.Clock is not { } clock) return;

        void ScheduleNext() => _timer = clock.Schedule(TimeSpan.FromMilliseconds(33), OnTick);

        void OnTick()
        {
            _timer = null;
            if (!IsMounted) return;
            if (!IsPaused && ArcThemeManager.Peek().MotionLevel != ArcMotionLevel.Off)
            {
                const double dt = 0.033;
                _timeSec += dt;
                if (Status is null)
                {
                    _showcaseElapsed += dt;
                    if (_showcaseElapsed >= 2.6)
                    {
                        _showcaseElapsed = 0;
                        _showcaseIndex = (_showcaseIndex + 1) % s_showcaseOrder.Length;
                        var next = s_showcaseOrder[_showcaseIndex];
                        _showcaseStatus.Value = next;
                        OnStatusChanged?.Invoke(next);
                    }
                }
                _frame.Value = _frame.Peek() + 1;
            }
            ScheduleNext();
        }

        ScheduleNext();
    }

    private static (float Y, float Slope) HemWave(float x, float baseline, float amp, float phase)
    {
        float u = (x - 24f) / 52f;
        float k1 = 2f * MathF.PI * 2.0f;
        float k2 = 2f * MathF.PI * 3.0f;
        float a1 = 2.4f * amp;
        float a2 = 1.1f * amp;
        float y = baseline + a1 * MathF.Sin(k1 * u + phase) + a2 * MathF.Sin(k2 * u - phase * 1.3f);
        float dy = (a1 * k1 * MathF.Cos(k1 * u + phase) + a2 * k2 * MathF.Cos(k2 * u - phase * 1.3f)) / 52f;
        return (y, dy);
    }

    private static VectorPath BuildSheet(float baseline, float halfWidth, float amp, float phase)
    {
        const float cx = 50f;
        const float headY = 42f;
        const float headR = 24f;
        const int segs = 12;

        float left = cx - headR;
        float right = cx + headR;
        float xl = cx - halfWidth;
        float xr = cx + halfWidth;
        float k = 0.5522847f * headR;

        var pb = new PathBuilder();
        pb.MoveTo(left, headY);
        pb.CubicTo(new Point(left, headY - k), new Point(cx - k, headY - headR), new Point(cx, headY - headR));
        pb.CubicTo(new Point(cx + k, headY - headR), new Point(right, headY - k), new Point(right, headY));

        var (yr, _) = HemWave(xr, baseline, amp, phase);
        var (yl, _) = HemWave(xl, baseline, amp, phase);
        pb.CubicTo(new Point(right, headY + 14f), new Point(xr, yr - 14f), new Point(xr, yr));

        float step = (xl - xr) / segs;
        for (int i = 1; i <= segs; i++)
        {
            float x1 = i == segs ? xl : xr + step * i;
            var (y1, _) = HemWave(x1, baseline, amp, phase);
            pb.LineTo(x1, y1);
        }

        pb.CubicTo(new Point(xl, yl - 14f), new Point(left, headY + 14f), new Point(left, headY));
        return pb.Close().ToPath();
    }

    private static VectorPath BuildStar(float cx, float cy, float r)
    {
        float inner = r * 0.18f;
        var pb = new PathBuilder();
        pb.MoveTo(cx, cy - r);
        pb.QuadTo(new Point(cx + inner, cy - inner), new Point(cx + r, cy));
        pb.QuadTo(new Point(cx + inner, cy + inner), new Point(cx, cy + r));
        pb.QuadTo(new Point(cx - inner, cy + inner), new Point(cx - r, cy));
        pb.QuadTo(new Point(cx - inner, cy - inner), new Point(cx, cy - r));
        return pb.Close().ToPath();
    }

    protected override Node Build()
    {
        EnsureLoop();
        var tokens = ArcThemeManager.Tokens;
        _ = _frame.Value;

        var activeStatus = Status ?? _showcaseStatus.Value;
        if (activeStatus != _lastObserved)
        {
            _lastObserved = activeStatus;
        }

        float size = Math.Clamp(Size, 24f, 180f);
        double t = _timeSec;
        Color body = SheetColor ?? Tone switch
        {
            GhostMascotTone.Accent => tokens.Accent,
            GhostMascotTone.Muted => tokens.SurfaceMuted,
            _ => tokens.Foreground,
        };
        Color eyeColor = EyeColor ?? Tone switch
        {
            GhostMascotTone.Accent => tokens.AccentForeground,
            GhostMascotTone.Muted => tokens.Foreground,
            _ => tokens.Surface,
        };
        Color markColor = activeStatus == GhostMascotStatus.Error ? tokens.Danger : tokens.Accent;
        Color groundColor = ArcSpecialAiParts.WithAlpha(tokens.Foreground, 0.14f);
        bool showGround = ShowGround;

        var canvas = new PaintSurface((dc, rect) =>
        {
            float scale = Math.Min(rect.Width, rect.Height) / 100f;
            float ox = (rect.Width - 100f * scale) * 0.5f;
            float oy = (rect.Height - 100f * scale) * 0.5f;

            dc.Save();
            dc.Translate(ox, oy);
            dc.Transform(Matrix3x2.CreateScale(scale, scale));

            float floatRate = activeStatus == GhostMascotStatus.Thinking ? 1.8f : 2.3f;
            float floatAmp = activeStatus == GhostMascotStatus.Error ? 0.6f : 2.6f;
            float lift = MathF.Sin((float)t * floatRate) * floatAmp + activeStatus switch
            {
                GhostMascotStatus.Thinking => -4f,
                GhostMascotStatus.Listening => -1.5f,
                _ => 0f,
            };
            float wobble = activeStatus == GhostMascotStatus.Error ? MathF.Sin((float)t * 16f) * 2.2f : 0f;
            float tiltDeg = activeStatus switch
            {
                GhostMascotStatus.Listening => -5f,
                GhostMascotStatus.Writing => 4f,
                _ => MathF.Sin((float)t * 1.4f) * 1.8f,
            };
            float sheetAlpha = activeStatus == GhostMascotStatus.Thinking ? 0.74f : 1f;

            if (showGround)
            {
                float shadowR = 19f - lift * 0.45f;
                dc.FillEllipse(new Rect(50f - shadowR, 87f, shadowR * 2f, 5.5f), groundColor);
            }

            dc.Save();
            dc.Translate(wobble, lift);
            dc.Transform(Matrix3x2.CreateRotation(tiltDeg * MathF.PI / 180f, new Vector2(50f, 58f)));

            float hemPhase = (float)t * 3.4f;
            float hemAmp = activeStatus == GhostMascotStatus.Thinking ? 1.25f : 1f;
            var sheet = BuildSheet(77f - lift * 0.2f, 26f, hemAmp, hemPhase);
            dc.FillPath(sheet, ArcSpecialAiParts.WithAlpha(body, sheetAlpha));

            // Subtle interior shade highlight
            dc.FillEllipse(new Rect(34f, 24f, 16f, 10f), ArcSpecialAiParts.WithAlpha(eyeColor, 0.12f));

            // Eyes
            float gazeX = activeStatus switch
            {
                GhostMascotStatus.Writing => MathF.Sin((float)t * 3.5f) * 2.4f + 1.5f,
                GhostMascotStatus.Thinking => 2.2f,
                GhostMascotStatus.Idle => MathF.Sin((float)t * 0.85f) * 2.0f,
                _ => 0f,
            };
            float gazeY = activeStatus switch
            {
                GhostMascotStatus.Thinking => -2.2f,
                GhostMascotStatus.Writing => 2.6f,
                _ => 0f,
            };
            bool blinking = activeStatus == GhostMascotStatus.Idle && ((t % 3.6) > 3.44);
            float eyeRx = activeStatus == GhostMascotStatus.Listening ? 3.8f : 3.2f;
            float eyeRy = blinking ? 0.7f : (activeStatus == GhostMascotStatus.Listening ? 5.0f : 4.3f);
            float leftEyeX = 50f - 8.5f + gazeX;
            float rightEyeX = 50f + 8.5f + gazeX;
            float eyeY = 45f + gazeY;

            var featureStroke = new Stroke(2.0f, StrokeCap.Round, StrokeJoin.Round);
            if (activeStatus == GhostMascotStatus.Done)
            {
                var leftArc = new PathBuilder().MoveTo(leftEyeX - 3.6f, eyeY + 1f).QuadTo(new Point(leftEyeX, eyeY - 3.8f), new Point(leftEyeX + 3.6f, eyeY + 1f)).ToPath();
                var rightArc = new PathBuilder().MoveTo(rightEyeX - 3.6f, eyeY + 1f).QuadTo(new Point(rightEyeX, eyeY - 3.8f), new Point(rightEyeX + 3.6f, eyeY + 1f)).ToPath();
                var smile = new PathBuilder().MoveTo(46.5f, 54f).QuadTo(new Point(50f, 58f), new Point(53.5f, 54f)).ToPath();
                dc.StrokePath(leftArc, eyeColor, featureStroke);
                dc.StrokePath(rightArc, eyeColor, featureStroke);
                dc.StrokePath(smile, eyeColor, featureStroke);
            }
            else
            {
                dc.FillEllipse(new Rect(leftEyeX - eyeRx, eyeY - eyeRy, eyeRx * 2f, eyeRy * 2f), eyeColor);
                dc.FillEllipse(new Rect(rightEyeX - eyeRx, eyeY - eyeRy, eyeRx * 2f, eyeRy * 2f), eyeColor);
                if (activeStatus == GhostMascotStatus.Error)
                {
                    dc.DrawLine(new Point(leftEyeX - 4f, eyeY - 6f), new Point(leftEyeX + 3f, eyeY - 8.5f), eyeColor, featureStroke);
                    dc.DrawLine(new Point(rightEyeX - 3f, eyeY - 8.5f), new Point(rightEyeX + 4f, eyeY - 6f), eyeColor, featureStroke);
                }
            }

            dc.Restore();

            // Status accessories
            if (activeStatus == GhostMascotStatus.Thinking)
            {
                var swirl = new PathBuilder();
                float startAngle = (float)t * 3.6f;
                for (int i = 0; i <= 14; i++)
                {
                    float a = startAngle + i * 0.26f;
                    float sx = 76f + MathF.Cos(a) * 7.5f;
                    float sy = 20f + MathF.Sin(a) * 7.5f;
                    if (i == 0) swirl.MoveTo(sx, sy);
                    else swirl.LineTo(sx, sy);
                }
                dc.StrokePath(swirl.ToPath(), markColor, new Stroke(2.2f, StrokeCap.Round, StrokeJoin.Round));
            }
            else if (activeStatus == GhostMascotStatus.Writing)
            {
                float progress = (float)((t * 0.7) % 1.0);
                float lineX1 = 30f + progress * 40f;
                dc.DrawLine(new Point(30f, 84f), new Point(lineX1, 84f), markColor, new Stroke(2.4f, StrokeCap.Round));
                dc.DrawLine(new Point(lineX1, 83f), new Point(lineX1 + 6f, 73f), markColor, new Stroke(2.8f, StrokeCap.Round));
            }
            else if (activeStatus == GhostMascotStatus.Done)
            {
                float pulse = 6.5f + MathF.Sin((float)t * 5f) * 1.4f;
                dc.FillPath(BuildStar(79f, 20f, pulse), markColor);
            }

            dc.Restore();
        })
        {
            Width = size,
            Height = size,
            Class = "cursor-pointer",
            OnClick = _ =>
            {
                if (Status is null)
                {
                    _showcaseElapsed = 0;
                    _showcaseIndex = (_showcaseIndex + 1) % s_showcaseOrder.Length;
                    var next = s_showcaseOrder[_showcaseIndex];
                    _showcaseStatus.Value = next;
                    OnStatusChanged?.Invoke(next);
                }
            },
        };
        canvas.Attributes["data-slot"] = "arc-ghost-mascot-canvas";
        canvas.Attributes["aria-label"] = FormattableString.Invariant($"{AssistantName} is {activeStatus}");

        var children = new NodeList { canvas };
        if (ShowStatusLabel)
        {
            var badge = new Span
            {
                Class = "rounded-pill border border-border-subtle bg-surface-muted px-2.5 py-0.5 text-[11px] font-medium text-secondary",
                Children = [new UIText(activeStatus.ToString())],
            };
            badge.Attributes["data-slot"] = "arc-ghost-mascot-label";
            children.Add(badge);
        }

        var root = new Div { Children = children };
        return ArcSpecialAiParts.Style(
            root,
            "arc-ghost-mascot",
            "inline-flex flex-col items-center gap-2 select-none",
            Class,
            Rest);
    }
}
