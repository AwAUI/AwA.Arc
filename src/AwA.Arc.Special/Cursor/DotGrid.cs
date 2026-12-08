using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special;

/// <summary>
/// Interactive field of dots that bulge away from the pointer like a lens on underdamped springs
/// and radiate circular ripple shockwaves on every click or tap.
/// </summary>
public sealed partial class DotGrid : Component
{
    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(24);
    private static readonly SpringSpec s_dotSpring = SpringSpec.FromPhysical(440, 18);

    private struct Ripple
    {
        public double X;
        public double Y;
        public double Age;
    }

    private readonly Ref<Element> _surfaceRef = new();

    private float[] _homeX = [];
    private float[] _homeY = [];
    private double[] _offX = [];
    private double[] _offY = [];
    private double[] _velX = [];
    private double[] _velY = [];
    private float[] _glow = [];
    private readonly Ripple[] _ripples = new Ripple[6];
    private int _rippleCount;
    private float _builtW;
    private float _builtH;
    private double _builtGap;

    private double _pointerX;
    private double _pointerY;
    private double _lensX;
    private double _lensY;
    private double _lensPower;
    private bool _pointerInside;
    private IDisposable? _timer;

    /// <summary>Surface width in logical pixels (default 420).</summary>
    public float Width { get; set; } = 420f;

    /// <summary>Surface height in logical pixels (default 230).</summary>
    public float Height { get; set; } = 230f;

    /// <summary>Spacing between dot centers in logical pixels (default 20).</summary>
    public double Gap { get; set; } = 20.0;

    /// <summary>Resting dot diameter in logical pixels (default 3.0).</summary>
    public double DotSize { get; set; } = 3.0;

    /// <summary>Lens influence radius in logical pixels (default 135).</summary>
    public double Radius { get; set; } = 135.0;

    /// <summary>Maximum radial push distance of the pointer lens in logical pixels (default 16).</summary>
    public double Strength { get; set; } = 16.0;

    /// <summary>Whether clicking spawns an outward ripple wave (default true).</summary>
    public bool IsRippleEnabled { get; set; } = true;

    /// <summary>Whether dots softly fade near the outer edges (default true).</summary>
    public bool IsFadeEnabled { get; set; } = true;

    /// <summary>Resting dot color; defaults to <see cref="ArcDesignTokens.BorderStrong"/>.</summary>
    public Color? DotColor { get; set; }

    /// <summary>Lit dot color under the lens or ripple crest; defaults to <see cref="ArcDesignTokens.Accent"/>.</summary>
    public Color? ActiveDotColor { get; set; }

    /// <summary>Accessible name of the dot field.</summary>
    public string Label { get; set; } = "Interactive dot grid";

    /// <summary>Optional foreground overlay content seated above the dot field.</summary>
    public NodeList? Children { get; set; }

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
        float w = MathF.Max(120f, Width);
        float h = MathF.Max(100f, Height);
        double gap = Math.Clamp(Gap, 10.0, 48.0);
        EnsureLattice(w, h, gap);

        var surface = new DrawingSurface(ctx => PaintDots(ctx.DrawingContext, ctx.ContentBox, DotColor ?? ArcThemeManager.Tokens.BorderStrong, ActiveDotColor ?? ArcThemeManager.Tokens.Accent, (float)Math.Clamp(DotSize * 0.5, 0.8, 8.0)))
        {
            Ref = _surfaceRef,
            Width = w,
            Height = h,
            Class = "block select-none pointer-events-none",
            Style = FormattableString.Invariant($"width:{w:0}px;height:{h:0}px;"),
        };
        surface.Attributes["data-slot"] = "arc-dot-grid-canvas";

        Node overlay = Children is { Count: > 0 } custom
            ? new Div { Class = "relative z-10 flex h-full w-full items-center justify-center p-4", Children = custom }
            : new Div
            {
                Class = "pointer-events-none absolute inset-0 flex flex-col items-center justify-center gap-1 text-center",
                Children =
                [
                    new Div
                    {
                        Class = "inline-flex items-center gap-1.5 rounded-pill border border-border bg-surface-raised/85 px-3 py-1 text-xs font-medium text-foreground shadow-resting",
                        Children =
                        [
                            ArcSpecialParts.Glyph(ArcIcons.Sparkles, "size-3.5 text-accent pointer-events-none"),
                            new UIText("Move & click to ripple"),
                        ],
                    },
                ],
            };
        if (overlay is ElementNode el) el.Attributes["data-slot"] = "arc-dot-grid-content";

        var root = new Div
        {
            Role = Role.Region,
            AriaLabel = Label,
            Style = FormattableString.Invariant($"width:{w:0}px;height:{h:0}px;"),
            OnPointerEnter = HandlePointerMove,
            OnPointerMove = HandlePointerMove,
            OnPointerLeave = _ =>
            {
                _pointerInside = false;
                EnsureTimer();
            },
            OnPointerDown = HandlePointerDown,
            Children = [surface, overlay],
        };

        return ArcSpecialParts.Style(
            root,
            "arc-dot-grid",
            "relative inline-block overflow-hidden rounded-surface border border-border bg-surface text-foreground shadow-resting select-none",
            Class,
            Rest);
    }

    private void EnsureLattice(float w, float h, double gap)
    {
        if (MathF.Abs(_builtW - w) < 0.5f && MathF.Abs(_builtH - h) < 0.5f && Math.Abs(_builtGap - gap) < 0.1)
        {
            return;
        }
        _builtW = w;
        _builtH = h;
        _builtGap = gap;

        int cols = Math.Max(2, (int)Math.Floor((w - gap) / gap) + 1);
        int rows = Math.Max(2, (int)Math.Floor((h - gap) / gap) + 1);
        int count = cols * rows;
        float ox = (float)((w - (cols - 1) * gap) * 0.5);
        float oy = (float)((h - (rows - 1) * gap) * 0.5);

        _homeX = new float[count];
        _homeY = new float[count];
        _offX = new double[count];
        _offY = new double[count];
        _velX = new double[count];
        _velY = new double[count];
        _glow = new float[count];

        int idx = 0;
        for (int r = 0; r < rows; r++)
        {
            for (int c = 0; c < cols; c++)
            {
                _homeX[idx] = ox + (float)(c * gap);
                _homeY[idx] = oy + (float)(r * gap);
                idx++;
            }
        }
    }

    private void HandlePointerMove(PointerEvent e)
    {
        var p = ToLocalPoint(e);
        if (!_pointerInside)
        {
            _lensX = p.X;
            _lensY = p.Y;
        }
        _pointerX = p.X;
        _pointerY = p.Y;
        _pointerInside = true;
        EnsureTimer();
    }

    private void HandlePointerDown(PointerEvent e)
    {
        var p = ToLocalPoint(e);
        _pointerX = p.X;
        _pointerY = p.Y;
        _pointerInside = true;
        if (IsRippleEnabled)
        {
            int slot = _rippleCount < _ripples.Length ? _rippleCount++ : 0;
            if (slot == 0 && _rippleCount == _ripples.Length)
            {
                Array.Copy(_ripples, 1, _ripples, 0, _ripples.Length - 1);
                slot = _ripples.Length - 1;
            }
            _ripples[slot] = new Ripple { X = p.X, Y = p.Y, Age = 0.0 };
        }
        EnsureTimer();
    }

    private void EnsureTimer()
    {
        if (_timer is not null || Root?.Clock is null) return;
        _timer = Root.Clock.Schedule(s_frameInterval, Step);
    }

    private void Step()
    {
        _timer = null;
        double dt = s_frameInterval.TotalSeconds;
        bool canMove = ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full;

        double targetPower = _pointerInside ? 1.0 : 0.0;
        _lensPower += (targetPower - _lensPower) * Math.Min(1.0, dt * 8.5);
        _lensX += (_pointerX - _lensX) * Math.Min(1.0, dt * 16.0);
        _lensY += (_pointerY - _lensY) * Math.Min(1.0, dt * 16.0);

        for (int i = _rippleCount - 1; i >= 0; i--)
        {
            _ripples[i].Age += dt;
            if (_ripples[i].Age >= 1.5)
            {
                for (int j = i; j < _rippleCount - 1; j++) _ripples[j] = _ripples[j + 1];
                _rippleCount--;
            }
        }

        double rad = Math.Max(20.0, Radius);
        double str = Math.Max(0.0, Strength);
        bool active = _pointerInside || _rippleCount > 0 || _lensPower > 0.01;

        for (int i = 0; i < _homeX.Length; i++)
        {
            double tx = 0.0, ty = 0.0, tg = 0.0;

            if (_lensPower > 0.005)
            {
                double dx = _homeX[i] - _lensX;
                double dy = _homeY[i] - _lensY;
                double dist = Math.Sqrt(dx * dx + dy * dy);
                if (dist < rad)
                {
                    double u = dist / rad;
                    double falloff = (1.0 - u) * (1.0 - u);
                    if (canMove && dist > 0.5)
                    {
                        double push = (27.0 / 4.0) * u * falloff * str * _lensPower;
                        tx += (dx / dist) * push;
                        ty += (dy / dist) * push;
                    }
                    tg = Math.Max(tg, falloff * _lensPower);
                }
            }

            for (int r = 0; r < _rippleCount; r++)
            {
                var rip = _ripples[r];
                double front = rip.Age * 520.0;
                double fade = Math.Max(0.0, 1.0 - rip.Age / 1.5);
                double dx = _homeX[i] - rip.X;
                double dy = _homeY[i] - rip.Y;
                double dist = Math.Sqrt(dx * dx + dy * dy);
                double band = Math.Abs(dist - front);
                if (band < 44.0)
                {
                    double crest = Math.Cos((band / 44.0) * (Math.PI * 0.5));
                    crest *= crest * fade;
                    if (canMove && dist > 0.5)
                    {
                        tx += (dx / dist) * crest * 11.0;
                        ty += (dy / dist) * crest * 11.0;
                    }
                    tg = Math.Max(tg, crest);
                }
            }

            if (canMove)
            {
                bool movedX = ArcSpecialParts.StepSpring(ref _offX[i], ref _velX[i], tx, dt, in s_dotSpring);
                bool movedY = ArcSpecialParts.StepSpring(ref _offY[i], ref _velY[i], ty, dt, in s_dotSpring);
                if (movedX || movedY) active = true;
            }
            else
            {
                _offX[i] = 0.0;
                _offY[i] = 0.0;
            }

            float nextG = _glow[i] + ((float)tg - _glow[i]) * MathF.Min(1f, (float)(dt * 14.0));
            if (MathF.Abs(nextG - _glow[i]) > 0.004f || nextG > 0.01f) active = true;
            _glow[i] = nextG < 0.003f ? 0f : nextG;
        }

        (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        if (active) EnsureTimer();
    }

    private void PaintDots(DrawingContext dc, Rect rect, Color baseColor, Color activeColor, float dotRadius)
    {
        float ox = rect.Left;
        float oy = rect.Top;
        float w = MathF.Max(1f, rect.Width);
        float h = MathF.Max(1f, rect.Height);

        // Soft pointer lens ambient aura
        if (_lensPower > 0.01)
        {
            float lx = ox + (float)_lensX;
            float ly = oy + (float)_lensY;
            float lr = (float)Math.Max(30.0, Radius * 0.92);
            var aura = new RadialGradientBrush(
                new Point(lx, ly),
                lr,
                [
                    new GradientStop(0f, ArcSpecialParts.WithAlpha(activeColor, (float)(0.16 * _lensPower))),
                    new GradientStop(0.6f, ArcSpecialParts.WithAlpha(activeColor, (float)(0.05 * _lensPower))),
                    new GradientStop(1f, ArcSpecialParts.WithAlpha(activeColor, 0f)),
                ]);
            ArcSpecialParts.DrawCircle(dc, lx, ly, lr, new Paint(aura));
        }

        // Visible shockwave ripple crest rings
        for (int r = 0; r < _rippleCount; r++)
        {
            var rip = _ripples[r];
            float front = (float)(rip.Age * 520.0);
            float fade = MathF.Max(0f, 1f - (float)(rip.Age / 1.35));
            if (fade <= 0.01f) continue;
            ArcSpecialParts.StrokeCircle(
                dc,
                ox + (float)rip.X,
                oy + (float)rip.Y,
                front,
                ArcSpecialParts.WithAlpha(activeColor, fade * 0.32f),
                new Stroke(1.8f * fade + 0.5f));
        }

        for (int i = 0; i < _homeX.Length; i++)
        {
            float px = ox + _homeX[i] + (float)_offX[i];
            float py = oy + _homeY[i] + (float)_offY[i];
            float g = Math.Clamp(_glow[i], 0f, 1f);

            float edgeFade = 1f;
            if (IsFadeEnabled)
            {
                float ex = MathF.Min(_homeX[i], w - _homeX[i]) / MathF.Min(48f, w * 0.25f);
                float ey = MathF.Min(_homeY[i], h - _homeY[i]) / MathF.Min(48f, h * 0.25f);
                edgeFade = Math.Clamp(MathF.Min(ex, ey), 0.15f, 1f);
            }

            Color col = ArcSpecialParts.LerpColor(baseColor, activeColor, g);
            float alpha = Math.Clamp((0.52f + 0.48f * g) * edgeFade, 0.08f, 1f);
            float r = dotRadius * (1f + 0.85f * g);
            if (g > 0.22f)
            {
                ArcSpecialParts.DrawCircle(dc, px, py, r * 2.1f, ArcSpecialParts.WithAlpha(activeColor, g * 0.22f * edgeFade));
            }
            ArcSpecialParts.DrawCircle(dc, px, py, r, ArcSpecialParts.WithAlpha(col, alpha));
        }
    }

    private Point ToLocalPoint(PointerEvent e)
    {
        var el = _surfaceRef.Current ?? e.CurrentTarget;
        if (el is null) return e.Position;
        var b = el.BoundingRect;
        if (!b.IsFinite || b.Width <= 0f) b = el.GetBoundingClientRect();
        return new Point(Math.Clamp(e.Position.X - b.Left, 0f, MathF.Max(0f, b.Width)),
                         Math.Clamp(e.Position.Y - b.Top, 0f, MathF.Max(0f, b.Height)));
    }
}
