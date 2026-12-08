using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;
using UIInput = AwAUI.UI.Input;

namespace AwA.Arc.Special;

/// <summary>Wind drift direction when <see cref="SandText"/> dissolves.</summary>
public enum SandTextDrift
{
    Right,
    Up,
    Radial,
}

/// <summary>
/// Kinetic sand typography: renders headline text as hundreds of live sand grains that part smoothly
/// around the pointer and scatter into wind-blown dust or gather back together on springs.
/// </summary>
public sealed partial class SandText : Component
{
    private const double FrameDtSec = 1.0 / 60.0;
    private static readonly TimeSpan FrameInterval = TimeSpan.FromMilliseconds(16);

    private struct Grain
    {
        public float HomeX, HomeY;
        public float X, Y;
        public float Vx, Vy;
        public float Size;
        public int ColorIdx;
        public float Seed;
    }

    private readonly State<bool> _dissolved = new(false);
    private readonly Ref<Element> _stageRef = new();
    private readonly Ref<Element> _canvasRef = new();

    private Grain[] _grains = [];
    private string _builtFor = "";
    private IDisposable? _timer;
    private TimeSpan _lastClock;
    private bool _hasLastClock;
    private float _pointerX = -999f;
    private float _pointerY = -999f;
    private bool _pointerInside;

    public string Text { get; set; } = "ARC UI";
    public bool? IsDissolved { get; set; }
    public double GrainSize { get; set; } = 2.6;
    public double DigRadius { get; set; } = 46.0;
    public bool IsDigEnabled { get; set; } = true;
    public SandTextDrift Drift { get; set; } = SandTextDrift.Right;
    public Action<bool>? OnDissolvedChanged { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnMount()
    {
        EnsureGrains(Text, 480f, 136f);
        if ((IsDissolved ?? _dissolved.Peek()) && ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full)
        {
            EnsureTimer();
        }
    }

    protected override void OnUnmount()
    {
        StopTimer();
    }

    private void StopTimer()
    {
        _timer?.Dispose();
        _timer = null;
        _hasLastClock = false;
    }

    private void InvalidateCanvas() => (_canvasRef.Current as DrawingSurfaceElement)?.InvalidatePaint();

    private void EnsureTimer()
    {
        if (_timer is not null || !IsMounted || Root?.Clock is not { } clock) return;
        _lastClock = clock.Now;
        _hasLastClock = true;

        void ScheduleNext() => _timer = clock.Schedule(FrameInterval, OnFrame);

        void OnFrame()
        {
            _timer = null;
            if (!IsMounted || Root?.Clock is not { } clk) return;
            double dt = _hasLastClock ? (clk.Now - _lastClock).TotalSeconds : FrameDtSec;
            _lastClock = clk.Now;
            _hasLastClock = true;
            if (dt <= 0.0001 || dt > 0.08) dt = FrameDtSec;

            bool moving = StepPhysics((float)dt);
            InvalidateCanvas();
            if (moving || _pointerInside) ScheduleNext();
        }

        ScheduleNext();
    }

    private bool StepPhysics(float dt)
    {
        bool dissolved = IsDissolved ?? _dissolved.Peek();
        float digR = (float)Math.Max(16.0, DigRadius);
        float digR2 = digR * digR;
        bool anyMoving = false;

        for (int i = 0; i < _grains.Length; i++)
        {
            ref var g = ref _grains[i];
            float targetX = g.HomeX;
            float targetY = g.HomeY;

            if (dissolved)
            {
                if (Drift == SandTextDrift.Up)
                {
                    targetX = g.HomeX + MathF.Sin(g.Seed * 6.28f) * 38f;
                    targetY = g.HomeY - 54f - g.Seed * 36f;
                }
                else if (Drift == SandTextDrift.Radial)
                {
                    float ang = g.Seed * MathF.PI * 2f;
                    targetX = g.HomeX + MathF.Cos(ang) * (42f + g.Seed * 46f);
                    targetY = g.HomeY + MathF.Sin(ang) * (26f + g.Seed * 34f);
                }
                else
                {
                    targetX = g.HomeX + 75f + g.Seed * 95f;
                    targetY = g.HomeY + MathF.Sin(g.Seed * 9.0f) * 28f;
                }
            }

            // Spring toward target
            float k = dissolved ? 14f : 52f;
            float damp = dissolved ? 4.2f : 9.2f;
            float ax = (targetX - g.X) * k - g.Vx * damp;
            float ay = (targetY - g.Y) * k - g.Vy * damp;

            if (!dissolved && IsDigEnabled && _pointerInside)
            {
                float dx = g.X - _pointerX;
                float dy = g.Y - _pointerY;
                float d2 = dx * dx + dy * dy;
                if (d2 < digR2 && d2 > 0.01f)
                {
                    float d = MathF.Sqrt(d2);
                    float push = (1f - d / digR) * 950f;
                    ax += (dx / d) * push;
                    ay += (dy / d) * push;
                }
            }

            g.Vx += ax * dt;
            g.Vy += ay * dt;
            g.X += g.Vx * dt;
            g.Y += g.Vy * dt;

            if (MathF.Abs(g.Vx) > 0.35f || MathF.Abs(g.Vy) > 0.35f ||
                MathF.Abs(g.X - targetX) > 0.35f || MathF.Abs(g.Y - targetY) > 0.35f)
            {
                anyMoving = true;
            }
        }
        return anyMoving;
    }

    private void ToggleDissolve()
    {
        bool next = !(IsDissolved ?? _dissolved.Peek());
        _dissolved.Value = next;
        EnsureTimer();
        OnDissolvedChanged?.Invoke(next);
    }

    protected override Node Build()
    {
        string display = string.IsNullOrWhiteSpace(Text) ? "ARC UI" : Text.Trim();
        bool dissolved = IsDissolved ?? _dissolved.Value;

        const float stageW = 480f;
        const float stageH = 136f;
        EnsureGrains(display, stageW, stageH);

        var canvas = new DrawingSurface(PaintGrains)
        {
            Ref = _canvasRef,
            Width = stageW,
            Height = stageH,
            Class = "w-full",
            Style = FormattableString.Invariant($"height: {stageH:0}px;"),
        };

        var stage = new Div
        {
            Ref = _stageRef,
            Class = "relative w-full overflow-hidden rounded-panel border border-border-subtle bg-surface-muted/35 cursor-pointer select-none",
            OnPointerMove = e =>
            {
                if (_stageRef.Current is not { } el) return;
                var rect = el.BoundingRect;
                if (!rect.IsFinite || rect.Width <= 0f) rect = el.GetBoundingClientRect();
                if (rect.Width <= 1f || rect.Height <= 1f) return;
                _pointerX = (float)((e.Position.X - rect.Left) * (stageW / rect.Width));
                _pointerY = (float)((e.Position.Y - rect.Top) * (stageH / rect.Height));
                _pointerInside = true;
                EnsureTimer();
            },
            OnPointerLeave = _ =>
            {
                _pointerInside = false;
                _pointerX = -999f;
                _pointerY = -999f;
            },
            OnClick = _ => ToggleDissolve(),
            Children = [canvas],
        };
        stage.Attributes["data-slot"] = "arc-sand-text-canvas";

        var toggleBtn = new UIButton
        {
            Class = "inline-flex items-center gap-1.5 rounded-control border border-border bg-surface-raised px-3 py-1 text-xs font-medium text-foreground hover:bg-surface-muted cursor-pointer",
            OnClick = _ => ToggleDissolve(),
            Children =
            [
                ArcSpecialParts.Glyph(ArcIcons.Sparkles, "size-3.5 text-accent"),
                new UIText(dissolved ? "Gather sand" : "Dissolve"),
            ],
        };
        toggleBtn.Attributes["type"] = "button";
        toggleBtn.Attributes["data-slot"] = "arc-sand-text-toggle";

        return ArcSpecialParts.Style(
            new Div
            {
                Children =
                [
                    stage,
                    new Div
                    {
                        Class = "flex items-center justify-between gap-2 text-xs text-muted",
                        Children =
                        [
                            new UIText("Sweep pointer across letters to brush grains, or click to dissolve."),
                            toggleBtn,
                        ],
                    },
                ],
            },
            "arc-sand-text",
            "flex w-full max-w-xl flex-col gap-2.5 rounded-surface border border-border bg-surface p-4 text-foreground shadow-resting",
            Class,
            Rest);
    }

    private void PaintGrains(DrawingSurfacePaintContext ctx)
    {
        var dc = ctx.DrawingContext;
        var rect = ctx.ContentBox;
        var tokens = ArcThemeManager.Tokens;
        bool dissolved = IsDissolved ?? _dissolved.Peek();
        float sx = rect.Width > 1f ? rect.Width / 480f : 1f;
        float sy = rect.Height > 1f ? rect.Height / 136f : 1f;
        float baseAlpha = dissolved ? 0.55f : 0.96f;

        for (int i = 0; i < _grains.Length; i++)
        {
            var g = _grains[i];
            var col = g.ColorIdx == 0
                ? tokens.Foreground
                : ArcSpecialParts.SeriesColor(tokens, g.ColorIdx - 1);
            ArcSpecialParts.DrawCircle(dc, g.X * sx, g.Y * sy, g.Size, ArcSpecialParts.WithAlpha(col, baseAlpha));
        }
    }

    private void EnsureGrains(string text, float width, float height)
    {
        string upper = text.ToUpperInvariant();
        if (string.Equals(_builtFor, upper, StringComparison.Ordinal) && _grains.Length > 0) return;
        _builtFor = upper;

        var list = new List<Grain>(360);
        int len = Math.Min(upper.Length, 10);
        float cell = MathF.Min(10.5f, (width - 40f) / Math.Max(1, len * 6));
        float totalW = len * 6 * cell - cell;
        float startX = (width - totalW) * 0.5f;
        float startY = (height - 7 * cell) * 0.5f;
        float rSize = (float)Math.Clamp(GrainSize, 1.4, 4.5);

        uint rng = 0x9E3779B9u;
        for (int ci = 0; ci < len; ci++)
        {
            var rows = GetGlyph5x7(upper[ci]);
            for (int r = 0; r < 7; r++)
            {
                int mask = rows[r];
                for (int c = 0; c < 5; c++)
                {
                    if ((mask & (1 << (4 - c))) == 0) continue;
                    for (int sub = 0; sub < 2; sub++)
                    {
                        rng ^= rng << 13; rng ^= rng >> 17; rng ^= rng << 5;
                        float jx = ((rng & 0xFFu) / 255f - 0.5f) * cell * 0.65f;
                        float jy = (((rng >> 8) & 0xFFu) / 255f - 0.5f) * cell * 0.65f;
                        float seed = ((rng >> 16) & 0xFFu) / 255f;
                        float hx = startX + (ci * 6 + c) * cell + cell * 0.5f + jx;
                        float hy = startY + r * cell + cell * 0.5f + jy;
                        list.Add(new Grain
                        {
                            HomeX = hx,
                            HomeY = hy,
                            X = hx,
                            Y = hy,
                            Size = rSize * (0.75f + seed * 0.45f),
                            ColorIdx = (ci + sub) % 3 == 0 ? 1 + (ci % 4) : 0,
                            Seed = seed,
                        });
                    }
                }
            }
        }
        _grains = list.ToArray();
    }

    private static ReadOnlySpan<byte> GetGlyph5x7(char ch) => ch switch
    {
        'A' => [0x0E, 0x11, 0x11, 0x1F, 0x11, 0x11, 0x11],
        'B' => [0x1E, 0x11, 0x11, 0x1E, 0x11, 0x11, 0x1E],
        'C' => [0x0E, 0x11, 0x10, 0x10, 0x10, 0x11, 0x0E],
        'D' => [0x1C, 0x12, 0x11, 0x11, 0x11, 0x12, 0x1C],
        'E' => [0x1F, 0x10, 0x10, 0x1E, 0x10, 0x10, 0x1F],
        'F' => [0x1F, 0x10, 0x10, 0x1E, 0x10, 0x10, 0x10],
        'G' => [0x0E, 0x11, 0x10, 0x17, 0x11, 0x11, 0x0F],
        'H' => [0x11, 0x11, 0x11, 0x1F, 0x11, 0x11, 0x11],
        'I' => [0x0E, 0x04, 0x04, 0x04, 0x04, 0x04, 0x0E],
        'J' => [0x07, 0x02, 0x02, 0x02, 0x12, 0x12, 0x0C],
        'K' => [0x11, 0x12, 0x14, 0x18, 0x14, 0x12, 0x11],
        'L' => [0x10, 0x10, 0x10, 0x10, 0x10, 0x10, 0x1F],
        'M' => [0x11, 0x1B, 0x15, 0x15, 0x11, 0x11, 0x11],
        'N' => [0x11, 0x19, 0x15, 0x13, 0x11, 0x11, 0x11],
        'O' => [0x0E, 0x11, 0x11, 0x11, 0x11, 0x11, 0x0E],
        'P' => [0x1E, 0x11, 0x11, 0x1E, 0x10, 0x10, 0x10],
        'R' => [0x1E, 0x11, 0x11, 0x1E, 0x14, 0x12, 0x11],
        'S' => [0x0F, 0x10, 0x10, 0x0E, 0x01, 0x01, 0x1E],
        'T' => [0x1F, 0x04, 0x04, 0x04, 0x04, 0x04, 0x04],
        'U' => [0x11, 0x11, 0x11, 0x11, 0x11, 0x11, 0x0E],
        'V' => [0x11, 0x11, 0x11, 0x11, 0x11, 0x0A, 0x04],
        'W' => [0x11, 0x11, 0x11, 0x15, 0x15, 0x1B, 0x11],
        'X' => [0x11, 0x11, 0x0A, 0x04, 0x0A, 0x11, 0x11],
        'Y' => [0x11, 0x11, 0x0A, 0x04, 0x04, 0x04, 0x04],
        'Z' => [0x1F, 0x01, 0x02, 0x04, 0x08, 0x10, 0x1F],
        ' ' => [0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00],
        _ => [0x0E, 0x11, 0x01, 0x06, 0x04, 0x00, 0x04],
    };
}
