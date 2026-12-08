using System;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special;

/// <summary>
/// Grid of tactile rounded tiles that bend, shrink, and dim toward a spring-smoothed gravitational
/// pointer well with orbital field particles and expanding shockwave rings on click or keypress.
/// Zero DOM rebuilds during physics frames via <see cref="DrawingSurface"/> + <see cref="DrawingSurfaceElement.InvalidatePaint"/>.
/// </summary>
public sealed partial class GravityWell : Component
{
    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(24);
    private static readonly SpringSpec s_wellSpring = SpringSpec.FromPhysical(324, 36);
    private static readonly SpringSpec s_tileSpring = SpringSpec.FromPhysical(210, 13);

    private struct ShockWave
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
    private double[] _scale = [];
    private double[] _scaleVel = [];
    private float[] _depth = [];
    private float[] _ring = [];
    private int[] _drawOrder = [];

    private readonly ShockWave[] _waves = new ShockWave[4];
    private int _waveCount;
    private int _builtCols;
    private int _builtRows;
    private float _builtW;
    private float _builtH;
    private float _tileSize = 48f;

    private double _wellX;
    private double _wellY;
    private double _wellVelX;
    private double _wellVelY;
    private double _targetX;
    private double _targetY;
    private double _presence;
    private double _orbitTime;
    private bool _inside;
    private IDisposable? _timer;

    /// <summary>Surface width in logical pixels (default 440).</summary>
    public float Width { get; set; } = 440f;

    /// <summary>Surface height in logical pixels (default 268).</summary>
    public float Height { get; set; } = 268f;

    /// <summary>Number of tile columns (default 6).</summary>
    public int Columns { get; set; } = 6;

    /// <summary>Number of tile rows (default 4).</summary>
    public int Rows { get; set; } = 4;

    /// <summary>Gap between adjacent tiles in logical pixels (default 8).</summary>
    public double Gap { get; set; } = 8.0;

    /// <summary>Influence radius of the gravitational well in logical pixels (default 155).</summary>
    public double Radius { get; set; } = 155.0;

    /// <summary>Pull strength multiplier (default 1.0).</summary>
    public double Strength { get; set; } = 1.0;

    /// <summary>Corner radius of each tile in logical pixels (default 11).</summary>
    public float TileCornerRadius { get; set; } = 11f;

    /// <summary>Accessible name of the gravity well grid.</summary>
    public string Label { get; set; } = "Gravity well";

    /// <summary>Invoked whenever a shockwave pulse originates at a point in the grid.</summary>
    public Action<Point>? OnPulsed { get; set; }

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
        float w = MathF.Max(160f, Width);
        float h = MathF.Max(120f, Height);
        int cols = Math.Clamp(Columns, 2, 12);
        int rows = Math.Clamp(Rows, 2, 10);
        EnsureGrid(w, h, cols, rows);

        var surface = new DrawingSurface(ctx => PaintTiles(ctx.DrawingContext, ctx.ContentBox, ArcThemeManager.Tokens))
        {
            Ref = _surfaceRef,
            Width = w,
            Height = h,
            TabIndex = 0,
            AriaLabel = Label,
            Class = "block cursor-pointer select-none outline-none focus-visible:ring-2 focus-visible:ring-focus-ring rounded-panel",
            Style = FormattableString.Invariant($"width:{w:0}px;height:{h:0}px;"),
            OnPointerEnter = HandlePointerMove,
            OnPointerMove = HandlePointerMove,
            OnPointerLeave = _ =>
            {
                _inside = false;
                EnsureTimer();
            },
            OnPointerDown = e => PulseAt(ToLocalPoint(e)),
            OnKeyDown = e =>
            {
                if (string.Equals(e.Key, " ", StringComparison.Ordinal) || string.Equals(e.Key, "Enter", StringComparison.Ordinal))
                {
                    e.PreventDefault();
                    PulseAt(new Point(w * 0.5f, h * 0.5f));
                }
            },
        };
        surface.Attributes["data-slot"] = "arc-gravity-well-canvas";

        var pulseBtn = new UIButton
        {
            Class = "inline-flex h-7 items-center gap-1 rounded-pill border border-border bg-surface px-2.5 text-xs font-medium text-foreground hover:bg-surface-muted transition-colors cursor-pointer",
            OnClick = _ => PulseAt(new Point(w * 0.5f, h * 0.5f)),
            Children =
            [
                ArcSpecialParts.Glyph(ArcIcons.Zap, "size-3 text-accent pointer-events-none"),
                new UIText("Pulse"),
            ],
        };
        pulseBtn.Attributes["type"] = "button";
        pulseBtn.Attributes["data-slot"] = "arc-gravity-well-pulse";

        var footer = new Div
        {
            Class = "flex items-center justify-between gap-2 text-xs text-muted",
            Style = FormattableString.Invariant($"width:{w:0}px;"),
            Children =
            [
                new UIText("Hover to bend field · click to send a shockwave"),
                pulseBtn,
            ],
        };

        var root = new Div
        {
            Role = Role.Region,
            AriaLabel = Label,
            Children =
            [
                new Div
                {
                    Class = "overflow-hidden rounded-panel border border-border bg-surface p-1.5 shadow-resting",
                    Children = [surface],
                },
                footer,
            ],
        };

        return ArcSpecialParts.Style(
            root,
            "arc-gravity-well",
            "inline-flex flex-col gap-2.5 rounded-surface border border-border bg-surface-raised p-3.5 text-foreground shadow-raised",
            Class,
            Rest);
    }

    private void EnsureGrid(float w, float h, int cols, int rows)
    {
        if (_builtCols == cols && _builtRows == rows && MathF.Abs(_builtW - w) < 0.5f && MathF.Abs(_builtH - h) < 0.5f)
        {
            return;
        }
        _builtCols = cols;
        _builtRows = rows;
        _builtW = w;
        _builtH = h;

        float gap = (float)Math.Clamp(Gap, 2.0, 24.0);
        float pad = 12f;
        float availW = MathF.Max(40f, w - pad * 2f - gap * (cols - 1));
        float availH = MathF.Max(40f, h - pad * 2f - gap * (rows - 1));
        _tileSize = MathF.Max(14f, MathF.Min(availW / cols, availH / rows));

        float totalW = cols * _tileSize + (cols - 1) * gap;
        float totalH = rows * _tileSize + (rows - 1) * gap;
        float startX = (w - totalW) * 0.5f + _tileSize * 0.5f;
        float startY = (h - totalH) * 0.5f + _tileSize * 0.5f;

        int count = cols * rows;
        _homeX = new float[count];
        _homeY = new float[count];
        _offX = new double[count];
        _offY = new double[count];
        _velX = new double[count];
        _velY = new double[count];
        _scale = new double[count];
        _scaleVel = new double[count];
        _depth = new float[count];
        _ring = new float[count];
        _drawOrder = new int[count];

        int idx = 0;
        for (int r = 0; r < rows; r++)
        {
            for (int c = 0; c < cols; c++)
            {
                _homeX[idx] = startX + c * (_tileSize + gap);
                _homeY[idx] = startY + r * (_tileSize + gap);
                _scale[idx] = 1.0;
                _drawOrder[idx] = idx;
                idx++;
            }
        }
        _wellX = w * 0.5;
        _wellY = h * 0.5;
        _targetX = _wellX;
        _targetY = _wellY;
    }

    private void HandlePointerMove(PointerEvent e)
    {
        var p = ToLocalPoint(e);
        if (!_inside)
        {
            _wellX = p.X;
            _wellY = p.Y;
            _wellVelX = 0.0;
            _wellVelY = 0.0;
        }
        _targetX = p.X;
        _targetY = p.Y;
        _inside = true;
        EnsureTimer();
    }

    private void PulseAt(Point origin)
    {
        if (_waveCount < _waves.Length)
        {
            _waves[_waveCount++] = new ShockWave { X = origin.X, Y = origin.Y, Age = 0.0 };
        }
        else
        {
            Array.Copy(_waves, 1, _waves, 0, _waves.Length - 1);
            _waves[^1] = new ShockWave { X = origin.X, Y = origin.Y, Age = 0.0 };
        }
        EnsureTimer();
        OnPulsed?.Invoke(origin);
    }

    private void EnsureTimer()
    {
        if (_timer is not null || Root?.Clock is null) return;
        _timer = Root.Clock.Schedule(s_frameInterval, Step);
    }

    private void Step()
    {
        _timer = null;
        if (!IsMounted) return;
        double dt = s_frameInterval.TotalSeconds;
        bool canMove = ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full;
        _orbitTime += dt;

        _presence += ((_inside ? 1.0 : 0.0) - _presence) * Math.Min(1.0, dt * 8.0);
        if (!_inside && _presence < 0.004) _presence = 0.0;
        ArcSpecialParts.StepSpring(ref _wellX, ref _wellVelX, _targetX, dt, in s_wellSpring);
        ArcSpecialParts.StepSpring(ref _wellY, ref _wellVelY, _targetY, dt, in s_wellSpring);

        for (int i = _waveCount - 1; i >= 0; i--)
        {
            double prevDist = _waves[i].Age * 680.0;
            _waves[i].Age += dt;
            double nextDist = _waves[i].Age * 680.0;

            for (int t = 0; t < _homeX.Length; t++)
            {
                double dx = _homeX[t] - _waves[i].X;
                double dy = _homeY[t] - _waves[i].Y;
                double d = Math.Sqrt(dx * dx + dy * dy);
                if (d >= prevDist && d <= nextDist)
                {
                    double atten = Math.Max(0.25, 1.0 - d / 440.0);
                    if (canMove && d > 0.5)
                    {
                        _velX[t] += (dx / d) * 340.0 * atten;
                        _velY[t] += (dy / d) * 340.0 * atten;
                        _scaleVel[t] -= 3.0 * atten;
                    }
                    _ring[t] = MathF.Min(1f, _ring[t] + (float)(1.05 * atten));
                }
            }

            if (_waves[i].Age >= 1.1)
            {
                for (int j = i; j < _waveCount - 1; j++) _waves[j] = _waves[j + 1];
                _waveCount--;
            }
        }

        double rad = Math.Max(30.0, Radius);
        double str = Math.Clamp(Strength, 0.0, 2.0);
        bool active = _inside || _waveCount > 0 || _presence > 0.005;

        for (int i = 0; i < _homeX.Length; i++)
        {
            double dx = _wellX - _homeX[i];
            double dy = _wellY - _homeY[i];
            double dist = Math.Sqrt(dx * dx + dy * dy);
            double u = Math.Clamp(dist / rad, 0.0, 1.0);
            double field = (1.0 - u) * (1.0 - u) * _presence * str;

            double targetOx = canMove ? dx * 0.34 * field : 0.0;
            double targetOy = canMove ? dy * 0.34 * field : 0.0;
            double targetScale = canMove ? Math.Clamp(1.0 - 0.38 * field, 0.54, 1.15) : 1.0;

            bool mx = ArcSpecialParts.StepSpring(ref _offX[i], ref _velX[i], targetOx, dt, in s_tileSpring);
            bool my = ArcSpecialParts.StepSpring(ref _offY[i], ref _velY[i], targetOy, dt, in s_tileSpring);
            bool ms = ArcSpecialParts.StepSpring(ref _scale[i], ref _scaleVel[i], targetScale, dt, in s_tileSpring);
            if (mx || my || ms) active = true;

            _depth[i] = (float)Math.Clamp(field, 0.0, 1.0);
            if (_ring[i] > 0.004f)
            {
                _ring[i] = MathF.Max(0f, _ring[i] - (float)(dt * 3.2));
                active = true;
            }
        }

        (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        if (active) EnsureTimer();
    }

    private void PaintTiles(DrawingContext dc, Rect rect, ArcDesignTokens tokens)
    {
        float ox = rect.Left;
        float oy = rect.Top;

        // 1. Subtle gravitational field aura under the cursor well
        if (_presence > 0.01)
        {
            float wx = ox + (float)_wellX;
            float wy = oy + (float)_wellY;
            float wellR = (float)Math.Max(48.0, Radius * 0.95);
            float p = (float)_presence;
            var wellGlow = new RadialGradientBrush(
                new Point(wx, wy),
                wellR,
                [
                    new GradientStop(0.0f, ArcSpecialParts.WithAlpha(tokens.Accent, 0.22f * p)),
                    new GradientStop(0.5f, ArcSpecialParts.WithAlpha(tokens.Series2, 0.09f * p)),
                    new GradientStop(1.0f, ArcSpecialParts.WithAlpha(tokens.Accent, 0f)),
                ]);
            ArcSpecialParts.DrawCircle(dc, wx, wy, wellR, new Paint(wellGlow));
            ArcSpecialParts.StrokeCircle(dc, wx, wy, 14f + 6f * MathF.Sin((float)_orbitTime * 3.2f), ArcSpecialParts.WithAlpha(tokens.Accent, 0.28f * p), new Stroke(1.2f));
        }

        // 2. Sort tiles deepest-first so shallower neighbors overlap tiles pulled into the well
        Array.Sort(_drawOrder, (a, b) => _depth[b].CompareTo(_depth[a]));

        for (int k = 0; k < _drawOrder.Length; k++)
        {
            int i = _drawOrder[k];
            float d = _depth[i];
            float rFlash = _ring[i];
            float sc = Math.Clamp((float)_scale[i], 0.45f, 1.25f);
            float sz = _tileSize * sc;
            float cx = ox + _homeX[i] + (float)_offX[i];
            float cy = oy + _homeY[i] + (float)_offY[i];
            var tileRect = new Rect(cx - sz * 0.5f, cy - sz * 0.5f, sz, sz);
            float cr = MathF.Min(TileCornerRadius * sc, sz * 0.4f);
            var rr = new RoundRect(tileRect, cr);

            Color baseFill = ArcSpecialParts.LerpColor(tokens.SurfaceRaised, tokens.SurfaceMuted, d * 0.72f);
            Color fill = rFlash > 0.02f
                ? ArcSpecialParts.LerpColor(baseFill, tokens.AccentSubtle, rFlash * 0.85f)
                : baseFill;
            Color border = rFlash > 0.02f
                ? ArcSpecialParts.LerpColor(tokens.Border, tokens.Accent, rFlash)
                : ArcSpecialParts.LerpColor(tokens.Border, tokens.Accent, d * 0.45f);

            // Subtle depth elevation shadow
            if (d < 0.75f)
            {
                dc.FillRoundRect(new RoundRect(tileRect.Offset(0f, 2f * (1f - d)), cr), ArcSpecialParts.WithAlpha(new Color(0f, 0f, 0f, 1f), (tokens.IsDark ? 0.26f : 0.07f) * (1f - d)));
            }

            dc.FillRoundRect(rr, ArcSpecialParts.WithAlpha(fill, 1f - 0.28f * d));

            // Top specular highlight bevel
            dc.DrawLine(
                new Point(tileRect.Left + cr, tileRect.Top + 1f),
                new Point(tileRect.Right - cr, tileRect.Top + 1f),
                ArcSpecialParts.WithAlpha(new Color(1f, 1f, 1f, 1f), (tokens.IsDark ? 0.14f : 0.65f) * (1f - 0.5f * d)),
                new Stroke(1f));

            dc.StrokeRoundRect(rr, border, new Stroke(rFlash > 0.05f ? 1.6f : 1f));

            // Center luminous orb dot colored by series palette
            Color dotCol = ArcSpecialParts.SeriesColor(tokens, i);
            float dotR = MathF.Max(2.2f, sz * 0.11f);
            if (d > 0.12f || rFlash > 0.1f)
            {
                ArcSpecialParts.DrawCircle(dc, cx, cy, dotR * 2.2f, ArcSpecialParts.WithAlpha(dotCol, Math.Clamp(0.24f * (d + rFlash), 0f, 0.42f)));
            }
            ArcSpecialParts.DrawCircle(dc, cx, cy, dotR, ArcSpecialParts.WithAlpha(dotCol, Math.Clamp(0.48f + 0.52f * (d + rFlash), 0.25f, 1f)));
        }

        // 3. Orbiting field particles circling the cursor well
        if (_presence > 0.04)
        {
            float wx = ox + (float)_wellX;
            float wy = oy + (float)_wellY;
            float p = (float)_presence;
            for (int orb = 0; orb < 6; orb++)
            {
                float a = (float)_orbitTime * (2.2f + (orb % 3) * 0.7f) + orb * (MathF.PI / 3f);
                float r = 18f + (orb % 3) * 14f;
                float px = wx + MathF.Cos(a) * r;
                float py = wy + MathF.Sin(a) * r;
                Color pc = orb % 2 == 0 ? tokens.Accent : tokens.Series2;
                ArcSpecialParts.DrawCircle(dc, px, py, 2.2f, new Paint(ArcSpecialParts.WithAlpha(pc, 0.72f * p), BlendMode.Plus));
            }
        }

        // 4. Expanding visible shockwave rings
        for (int w = 0; w < _waveCount; w++)
        {
            float age = (float)_waves[w].Age;
            float radius = age * 680f;
            float fade = MathF.Max(0f, 1f - age / 0.85f);
            if (fade <= 0.01f) continue;
            ArcSpecialParts.StrokeCircle(
                dc,
                ox + (float)_waves[w].X,
                oy + (float)_waves[w].Y,
                radius,
                ArcSpecialParts.WithAlpha(tokens.Accent, fade * 0.55f),
                new Stroke(2.2f * fade + 0.6f));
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
