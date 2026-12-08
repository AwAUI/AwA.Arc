using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>What an isometric <see cref="CubeMascot"/> is doing.</summary>
public enum CubeMascotStatus
{
    Idle,
    Thinking,
    Writing,
    Done,
    Error,
}

/// <summary>
/// Isometric 3D cube character rendered from orthographic 3D projection: three shaded faces lit from upper-left,
/// an expressive face projected onto the front plane, quarter-turn eased thinking rotation, writing ground lines,
/// happy done sparkle, and damped error shake.
/// </summary>
public sealed partial class CubeMascot : Component
{
    private static readonly TimeSpan FrameInterval = TimeSpan.FromMilliseconds(33);
    private static readonly CubeMascotStatus[] s_tour =
    [
        CubeMascotStatus.Idle,
        CubeMascotStatus.Thinking,
        CubeMascotStatus.Writing,
        CubeMascotStatus.Done,
        CubeMascotStatus.Error,
    ];

    private static readonly int[][] s_faces =
    [
        [4, 5, 7, 6], // Front (+z)
        [1, 3, 7, 5], // Right (+x)
        [0, 2, 3, 1], // Back (-z)
        [0, 4, 6, 2], // Left (-x)
        [2, 6, 7, 3], // Top (+y)
        [0, 1, 5, 4], // Bottom (-y)
    ];

    private static readonly float[][] s_normals =
    [
        [0f, 0f, 1f],
        [1f, 0f, 0f],
        [0f, 0f, -1f],
        [-1f, 0f, 0f],
        [0f, 1f, 0f],
        [0f, -1f, 0f],
    ];

    private readonly State<int> _tick = new(0);
    private readonly State<int> _tourIndex = new(0);

    private IDisposable? _timer;
    private TimeSpan _lastClock;
    private bool _hasClock;
    private double _elapsed;
    private double _phaseTime;

    public CubeMascotStatus? Status { get; set; }
    public float Size { get; set; } = 96f;
    public Color? BodyColor { get; set; }
    public Color? FaceColor { get; set; }
    public bool ShowsGround { get; set; } = true;
    public bool IsPaused { get; set; }
    public string AssistantName { get; set; } = "Arc Cube";
    public Action<CubeMascotStatus>? OnStatusChanged { get; set; }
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

        UseEffect(() =>
        {
            if (IsPaused) StopLoop();
            else EnsureLoop();
            return null;
        }, IsPaused, Status);

        var activeStatus = Status ?? s_tour[tourIdx % s_tour.Length];
        float px = Math.Clamp(Size, 32f, 200f);
        double t = ArcThemeManager.MotionLevel == ArcMotionLevel.Off ? 0.0 : _elapsed;

        var baseBody = BodyColor ?? tokens.Accent;
        var eyeCol = FaceColor ?? tokens.AccentForeground;
        var sparkleCol = activeStatus == CubeMascotStatus.Error ? tokens.Danger : tokens.Accent;

        var canvas = new PaintSurface((dc, rect) =>
        {
            dc.Save();
            dc.Translate(rect.X, rect.Y);
            float dim = MathF.Min(rect.Width, rect.Height);
            float cx = rect.Width * 0.5f;
            float cy = rect.Height * 0.50f;
            float unit = dim * 0.44f;

            // Pose angles (degrees) & lift
            float yaw = -28f;
            float pitch = 0f;
            float roll = 0f;
            float lift = 0f;
            float shiftX = 0f;

            switch (activeStatus)
            {
                case CubeMascotStatus.Idle:
                    lift = (float)(Math.Sin(t * 2.2) * 0.07);
                    roll = (float)(Math.Sin(t * 1.4) * 3.5);
                    break;
                case CubeMascotStatus.Thinking:
                {
                    double step = Math.Floor(t * 0.9);
                    double frac = (t * 0.9) - step;
                    double eased = frac < 0.6 ? EaseInOutCubic(frac / 0.6) : 1.0;
                    yaw = -28f + (float)((step + eased) * 90.0);
                    lift = (float)(Math.Sin(eased * Math.PI) * 0.14);
                    break;
                }
                case CubeMascotStatus.Writing:
                    pitch = 16f;
                    yaw = -22f + (float)(Math.Sin(t * 4.0) * 6.0);
                    lift = -0.04f;
                    break;
                case CubeMascotStatus.Done:
                    lift = (float)(Math.Abs(Math.Sin(t * 3.2)) * 0.10);
                    break;
                case CubeMascotStatus.Error:
                    shiftX = (float)(Math.Sin(t * 24.0) * 0.11 * Math.Exp(-((t % 2.4) * 2.4)));
                    roll = shiftX * 42f;
                    break;
            }

            // Ground shadow and writing lines
            if (ShowsGround)
            {
                float sw = unit * (1.25f - lift * 0.8f);
                float sh = unit * 0.24f;
                dc.FillEllipse(
                    new Rect(cx - sw * 0.5f, cy + unit * 0.72f - sh * 0.5f, sw, sh),
                    ArcSpecialAiParts.WithAlpha(tokens.Foreground, tokens.IsDark ? 0.24f : 0.11f));

                if (activeStatus == CubeMascotStatus.Writing)
                {
                    float prog = (float)((t * 0.65) % 1.0);
                    var lineStroke = new Stroke(MathF.Max(1.4f, unit * 0.055f), StrokeCap.Round);
                    float ly = cy + unit * 0.86f;
                    dc.DrawLine(
                        new Point(cx - unit * 0.52f, ly),
                        new Point(cx - unit * 0.52f + unit * 1.04f * prog, ly),
                        ArcSpecialAiParts.WithAlpha(baseBody, 0.75f),
                        lineStroke);
                }
            }

            // Project 8 vertices of unit cube
            var pts = new Point[8];
            for (int i = 0; i < 8; i++)
            {
                float vx = (i & 1) != 0 ? 0.5f : -0.5f;
                float vy = (i & 2) != 0 ? 0.5f : -0.5f;
                float vz = (i & 4) != 0 ? 0.5f : -0.5f;
                var p = Project(vx, vy, vz, yaw, roll, pitch);
                pts[i] = new Point(cx + (p.X + shiftX) * unit, cy - (p.Y + lift) * unit);
            }

            // Light direction (upper-left toward viewer)
            var light = Vector3.Normalize(new Vector3(-0.42f, 0.78f, 0.46f));
            var strokeEdge = new Stroke(MathF.Max(1f, unit * 0.03f), StrokeCap.Round, StrokeJoin.Round);
            int frontMostSide = -1;
            float bestSideZ = -1f;

            for (int f = 0; f < 6; f++)
            {
                var n = Project(s_normals[f][0], s_normals[f][1], s_normals[f][2], yaw, roll, pitch);
                if (n.Z <= 0.01f) continue;

                float ndl = Vector3.Dot(Vector3.Normalize(n), light);
                float shade = Math.Clamp(0.70f + ndl * 0.36f, 0.52f, 1.18f);
                var faceFill = ScaleBrightness(baseBody, shade);

                var pb = new PathBuilder();
                int[] idx = s_faces[f];
                pb.MoveTo(pts[idx[0]]);
                pb.LineTo(pts[idx[1]]);
                pb.LineTo(pts[idx[2]]);
                pb.LineTo(pts[idx[3]]);
                pb.Close();
                var poly = pb.ToPath();
                dc.FillPath(poly, faceFill);
                dc.StrokePath(poly, ArcSpecialAiParts.WithAlpha(tokens.Background, 0.20f), strokeEdge);

                if (f < 4 && n.Z > bestSideZ)
                {
                    bestSideZ = n.Z;
                    frontMostSide = f;
                }
            }

            // Paint expressive eyes on the front-most side face using bilinear interpolation
            if (frontMostSide >= 0 && bestSideZ > 0.25f)
            {
                int[] idx = s_faces[frontMostSide];
                // Corners: [bottom-left, bottom-right, top-right, top-left] order varies by face; compute center + u/v axes
                Point pCenter = new(
                    (pts[idx[0]].X + pts[idx[1]].X + pts[idx[2]].X + pts[idx[3]].X) * 0.25f,
                    (pts[idx[0]].Y + pts[idx[1]].Y + pts[idx[2]].Y + pts[idx[3]].Y) * 0.25f);
                // Horizontal vector roughly along edge 0->1 or 1->2 (whichever has larger |dx|)
                Point eA = new(pts[idx[1]].X - pts[idx[0]].X, pts[idx[1]].Y - pts[idx[0]].Y);
                Point eB = new(pts[idx[3]].X - pts[idx[0]].X, pts[idx[3]].Y - pts[idx[0]].Y);
                Point uVec = MathF.Abs(eA.X) >= MathF.Abs(eB.X) ? eA : eB;
                Point vVec = MathF.Abs(eA.X) >= MathF.Abs(eB.X) ? eB : eA;
                if (uVec.X < 0) uVec = new Point(-uVec.X, -uVec.Y);
                if (vVec.Y < 0) vVec = new Point(-vVec.X, -vVec.Y);

                float alpha = Math.Clamp((bestSideZ - 0.25f) / 0.45f, 0f, 1f);
                var fCol = ArcSpecialAiParts.WithAlpha(eyeCol, alpha);
                float eyeRadius = unit * 0.085f;
                bool blinking = (t % 3.6) > 3.45;

                Point lEye = new(pCenter.X - uVec.X * 0.20f - vVec.X * 0.04f, pCenter.Y - uVec.Y * 0.20f - vVec.Y * 0.04f);
                Point rEye = new(pCenter.X + uVec.X * 0.20f - vVec.X * 0.04f, pCenter.Y + uVec.Y * 0.20f - vVec.Y * 0.04f);

                if (activeStatus == CubeMascotStatus.Done)
                {
                    var sqStroke = new Stroke(MathF.Max(1.6f, unit * 0.065f), StrokeCap.Round);
                    DrawFaceSquint(dc, lEye, eyeRadius * 1.25f, fCol, sqStroke);
                    DrawFaceSquint(dc, rEye, eyeRadius * 1.25f, fCol, sqStroke);
                }
                else
                {
                    float eh = blinking ? eyeRadius * 0.35f : eyeRadius * 1.45f;
                    dc.FillRoundRect(new RoundRect(new Rect(lEye.X - eyeRadius * 0.65f, lEye.Y - eh * 0.5f, eyeRadius * 1.3f, eh), eyeRadius * 0.65f), fCol);
                    dc.FillRoundRect(new RoundRect(new Rect(rEye.X - eyeRadius * 0.65f, rEye.Y - eh * 0.5f, eyeRadius * 1.3f, eh), eyeRadius * 0.65f), fCol);

                    if (activeStatus == CubeMascotStatus.Error)
                    {
                        var brow = new Stroke(MathF.Max(1.4f, unit * 0.055f), StrokeCap.Round);
                        dc.DrawLine(new Point(lEye.X - eyeRadius, lEye.Y - eyeRadius * 1.2f), new Point(lEye.X + eyeRadius, lEye.Y - eyeRadius * 1.8f), fCol, brow);
                        dc.DrawLine(new Point(rEye.X + eyeRadius, rEye.Y - eyeRadius * 1.2f), new Point(rEye.X - eyeRadius, rEye.Y - eyeRadius * 1.8f), fCol, brow);
                    }
                }
            }

            // Done sparkle accent above upper-right corner
            if (activeStatus == CubeMascotStatus.Done)
            {
                float sx = cx + unit * 0.66f;
                float sy = cy - unit * 0.66f;
                float sr = unit * 0.19f;
                var sp = new PathBuilder();
                sp.MoveTo(sx, sy - sr);
                sp.QuadTo(new Point(sx + sr * 0.16f, sy - sr * 0.16f), new Point(sx + sr, sy));
                sp.QuadTo(new Point(sx + sr * 0.16f, sy + sr * 0.16f), new Point(sx, sy + sr));
                sp.QuadTo(new Point(sx - sr * 0.16f, sy + sr * 0.16f), new Point(sx - sr, sy));
                sp.QuadTo(new Point(sx - sr * 0.16f, sy - sr * 0.16f), new Point(sx, sy - sr));
                sp.Close();
                dc.FillPath(sp.ToPath(), sparkleCol);
            }

            dc.Restore();
        })
        {
            Width = px,
            Height = px,
            Class = "block shrink-0",
        };
        canvas.Attributes["data-slot"] = "arc-cube-mascot-stage";

        string statusText = StatusText(activeStatus);
        var root = new Div
        {
            OnClick = _ =>
            {
                int next = (_tourIndex.Peek() + 1) % s_tour.Length;
                _tourIndex.Value = next;
                _phaseTime = 0;
                OnStatusChanged?.Invoke(s_tour[next]);
            },
            Children =
            [
                canvas,
                new Span(statusText)
                {
                    Class = ArcSpecialAiParts.Cn(
                        "rounded-pill border px-2.5 py-0.5 text-[11px] font-medium",
                        activeStatus == CubeMascotStatus.Error
                            ? "border-danger/30 bg-danger-subtle text-danger"
                            : "border-border-subtle bg-surface-muted/70 text-secondary"),
                },
            ],
        };
        root.Attributes["data-status"] = StatusKey(activeStatus);
        root.AriaLabel = FormattableString.Invariant($"{AssistantName}: {statusText}");

        return ArcSpecialAiParts.Style(
            root,
            "arc-cube-mascot",
            "inline-flex flex-col items-center gap-2 cursor-pointer select-none text-foreground",
            Class,
            Rest);
    }

    private static Vector3 Project(float x, float y, float z, float yawDeg, float rollDeg, float pitchDeg)
    {
        float yr = yawDeg * MathF.PI / 180f;
        float cy = MathF.Cos(yr), sy = MathF.Sin(yr);
        float x1 = x * cy + z * sy;
        float z1 = -x * sy + z * cy;

        float rr = rollDeg * MathF.PI / 180f;
        float cr = MathF.Cos(rr), sr = MathF.Sin(rr);
        float x2 = x1 * cr - y * sr;
        float y2 = x1 * sr + y * cr;

        float pr = (pitchDeg + 30f) * MathF.PI / 180f;
        float cp = MathF.Cos(pr), sp = MathF.Sin(pr);
        float y3 = y2 * cp - z1 * sp;
        float z3 = y2 * sp + z1 * cp;
        return new Vector3(x2, y3, z3);
    }

    private static Color ScaleBrightness(Color c, float factor)
        => new(Math.Clamp(c.R * factor, 0f, 1f), Math.Clamp(c.G * factor, 0f, 1f), Math.Clamp(c.B * factor, 0f, 1f), c.A);

    private static double EaseInOutCubic(double u)
        => u < 0.5 ? 4.0 * u * u * u : 1.0 - Math.Pow(-2.0 * u + 2.0, 3.0) / 2.0;

    private static void DrawFaceSquint(DrawingContext dc, Point center, float r, Color color, Stroke stroke)
    {
        var pb = new PathBuilder();
        pb.MoveTo(center.X - r, center.Y + r * 0.25f);
        pb.QuadTo(new Point(center.X, center.Y - r * 0.9f), new Point(center.X + r, center.Y + r * 0.25f));
        dc.StrokePath(pb.ToPath(), color, stroke);
    }

    private static string StatusKey(CubeMascotStatus s) => s switch
    {
        CubeMascotStatus.Idle => "idle",
        CubeMascotStatus.Thinking => "thinking",
        CubeMascotStatus.Writing => "writing",
        CubeMascotStatus.Done => "done",
        CubeMascotStatus.Error => "error",
        _ => "idle",
    };

    private static string StatusText(CubeMascotStatus s) => s switch
    {
        CubeMascotStatus.Idle => "Idle",
        CubeMascotStatus.Thinking => "Thinking",
        CubeMascotStatus.Writing => "Writing",
        CubeMascotStatus.Done => "Done",
        CubeMascotStatus.Error => "Error",
        _ => "Idle",
    };
}
