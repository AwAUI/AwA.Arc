using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special;

/// <summary>Simulation density preset for <see cref="InkFluid"/>.</summary>
public enum InkFluidQuality
{
    Low,
    Medium,
    High,
}

/// <summary>
/// Interactive real-time fluid ink canvas: pointer movement injects swirling velocity plumes
/// tinted with the theme accent that drift, curl, shift toward neutral ink, and dissipate gently.
/// </summary>
public sealed partial class InkFluid : Component
{
    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(33);

    private struct InkPlume
    {
        public bool Live;
        public float X;
        public float Y;
        public float Vx;
        public float Vy;
        public float Radius;
        public float Age;
        public float Life;
        public float AccentShare;
    }

    private readonly Ref<Element> _surfaceRef = new();

    private InkPlume[] _plumes = new InkPlume[72];
    private int _nextPlume;
    private float _lastX = float.NaN;
    private float _lastY = float.NaN;
    private double _ambientTime;
    private double _ambientSpawnAccum;
    private bool _seeded;
    private IDisposable? _timer;

    /// <summary>Surface width in logical pixels (default 440).</summary>
    public float Width { get; set; } = 440f;

    /// <summary>Ink opacity intensity (0..1, default 0.85).</summary>
    public double Intensity { get; set; } = 0.85;

    /// <summary>Initial accent tint share of freshly stirred ink (0..1, default 0.72).</summary>
    public double Tint { get; set; } = 0.72;

    /// <summary>Pointer stir force multiplier (default 1.0).</summary>
    public double Force { get; set; } = 1.0;

    /// <summary>Surface height in logical pixels (default 240).</summary>
    public float Height { get; set; } = 240f;

    /// <summary>Whether a slow ambient swirl keeps the ink alive at rest (default true).</summary>
    public bool IsAmbient { get; set; } = true;

    /// <summary>Whether pointer motion stirs the fluid (default true).</summary>
    public bool IsInteractive { get; set; } = true;

    /// <summary>Simulation plume count preset (default Medium).</summary>
    public InkFluidQuality Quality { get; set; } = InkFluidQuality.Medium;

    /// <summary>Neutral ink color; defaults to <see cref="ArcDesignTokens.Foreground"/>.</summary>
    public Color? InkColor { get; set; }

    /// <summary>Accent ink color; defaults to <see cref="ArcDesignTokens.Accent"/>.</summary>
    public Color? AccentInkColor { get; set; }

    /// <summary>Accessible label for the ink fluid region.</summary>
    public string Label { get; set; } = "Ink fluid";

    /// <summary>Optional foreground overlay content rendered above the ink fluid.</summary>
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
        float w = MathF.Max(140f, Width);
        float h = MathF.Max(100f, Height);
        int targetCount = Quality switch
        {
            InkFluidQuality.Low => 44,
            InkFluidQuality.High => 104,
            _ => 72,
        };
        if (_plumes.Length != targetCount)
        {
            _plumes = new InkPlume[targetCount];
            _nextPlume = 0;
            _seeded = false;
        }

        if (!_seeded)
        {
            _seeded = true;
            SeedAmbientPlumes(w, h);
        }

        if ((IsAmbient || HasLivePlumes()) && ArcThemeManager.MotionLevel == ArcMotionLevel.Full)
        {
            EnsureTimer(w, h);
        }

        var surface = new DrawingSurface(ctx => PaintFluid(ctx.DrawingContext, ctx.ContentBox, InkColor ?? ArcThemeManager.Tokens.Foreground, AccentInkColor ?? ArcThemeManager.Tokens.Accent))
        {
            Ref = _surfaceRef,
            Width = w,
            Height = h,
            Class = "block select-none pointer-events-none",
            Style = FormattableString.Invariant($"width:{w:0}px;height:{h:0}px;"),
        };
        surface.Attributes["data-slot"] = "arc-ink-fluid-canvas";

        Node overlay = Children is { Count: > 0 } custom
            ? new Div { Class = "relative z-10 flex h-full w-full items-center justify-center p-4", Children = custom }
            : new Div
            {
                Class = "pointer-events-none absolute inset-0 flex flex-col items-center justify-center gap-1 text-center",
                Children =
                [
                    new UIText("Ink Fluid") { Class = "text-sm font-semibold tracking-tight text-foreground" },
                    new UIText("Stir with cursor to swirl ink") { Class = "text-xs text-secondary" },
                ],
            };
        if (overlay is ElementNode el) el.Attributes["data-slot"] = "arc-ink-fluid-content";

        var root = new Div
        {
            Role = Role.Region,
            AriaLabel = Label,
            Style = FormattableString.Invariant($"width:{w:0}px;height:{h:0}px;"),
            OnPointerMove = e =>
            {
                if (!IsInteractive) return;
                HandleStir(ToLocalPoint(e), w, h);
            },
            OnPointerDown = e =>
            {
                if (!IsInteractive) return;
                var p = ToLocalPoint(e);
                for (int i = 0; i < 6; i++)
                {
                    float a = i * (MathF.PI / 3f);
                    SpawnPlume(p.X, p.Y, MathF.Cos(a) * 65f, MathF.Sin(a) * 65f, 34f, (float)Math.Clamp(Tint, 0.0, 1.0));
                }
                EnsureTimer(w, h);
            },
            OnPointerLeave = _ =>
            {
                _lastX = float.NaN;
                _lastY = float.NaN;
            },
            Children = [surface, overlay],
        };

        return ArcSpecialParts.Style(
            root,
            "arc-ink-fluid",
            "relative inline-block overflow-hidden rounded-surface border border-border bg-surface text-foreground shadow-raised select-none",
            Class,
            Rest);
    }

    private void SeedAmbientPlumes(float w, float h)
    {
        for (int i = 0; i < 10; i++)
        {
            float t = i / 10f * MathF.PI * 2f;
            float x = w * (0.5f + 0.24f * MathF.Cos(t));
            float y = h * (0.5f + 0.20f * MathF.Sin(t * 2f));
            SpawnPlume(x, y, -MathF.Sin(t) * 20f, MathF.Cos(t * 2f) * 20f, 44f + (i % 3) * 10f, (float)Math.Clamp(Tint, 0.0, 1.0));
            _plumes[(_nextPlume + _plumes.Length - 1) % _plumes.Length].Age = i * 0.16f;
        }
    }

    private void HandleStir(Point p, float w, float h)
    {
        if (float.IsNaN(_lastX))
        {
            _lastX = p.X;
            _lastY = p.Y;
            SpawnPlume(p.X, p.Y, 0f, -18f, 30f, (float)Math.Clamp(Tint, 0.0, 1.0));
            EnsureTimer(w, h);
            return;
        }

        float dx = p.X - _lastX;
        float dy = p.Y - _lastY;
        float dist = MathF.Sqrt(dx * dx + dy * dy);
        if (dist < 3f) return;

        float f = (float)Math.Clamp(Force, 0.2, 3.0);
        float vx = Math.Clamp(dx * 5.2f * f, -180f, 180f);
        float vy = Math.Clamp(dy * 5.2f * f, -180f, 180f);
        SpawnPlume(p.X, p.Y, vx, vy, 24f + MathF.Min(26f, dist * 0.6f), (float)Math.Clamp(Tint, 0.0, 1.0));

        _lastX = p.X;
        _lastY = p.Y;
        EnsureTimer(w, h);
    }

    private void SpawnPlume(float x, float y, float vx, float vy, float radius, float accentShare)
    {
        _plumes[_nextPlume] = new InkPlume
        {
            Live = true,
            X = x,
            Y = y,
            Vx = vx,
            Vy = vy,
            Radius = radius,
            Age = 0f,
            Life = 2.6f,
            AccentShare = accentShare,
        };
        _nextPlume = (_nextPlume + 1) % _plumes.Length;
    }

    private bool HasLivePlumes()
    {
        for (int i = 0; i < _plumes.Length; i++)
        {
            if (_plumes[i].Live) return true;
        }
        return false;
    }

    private void EnsureTimer(float w, float h)
    {
        if (_timer is not null || Root?.Clock is null) return;
        _timer = Root.Clock.Schedule(s_frameInterval, () => Step(w, h));
    }

    private void Step(float w, float h)
    {
        _timer = null;
        if (ArcThemeManager.Peek().MotionLevel != ArcMotionLevel.Full) return;

        float dt = (float)s_frameInterval.TotalSeconds;
        _ambientTime += dt;

        if (IsAmbient)
        {
            _ambientSpawnAccum += dt;
            if (_ambientSpawnAccum >= 0.14)
            {
                _ambientSpawnAccum = 0.0;
                double t = _ambientTime * 0.65;
                float ax = w * (0.5f + 0.28f * (float)Math.Cos(t));
                float ay = h * (0.5f + 0.22f * (float)Math.Sin(t * 1.7));
                float avx = -(float)Math.Sin(t) * 28f;
                float avy = (float)Math.Cos(t * 1.7) * 24f;
                SpawnPlume(ax, ay, avx, avy, 38f, (float)Math.Clamp(Tint, 0.0, 1.0));
            }
        }

        bool anyLive = IsAmbient;
        for (int i = 0; i < _plumes.Length; i++)
        {
            ref var pl = ref _plumes[i];
            if (!pl.Live) continue;
            pl.Age += dt;
            if (pl.Age >= pl.Life)
            {
                pl.Live = false;
                continue;
            }
            anyLive = true;

            // Curl vortex drift + viscous drag
            float curlX = MathF.Sin(pl.Y * 0.025f + (float)_ambientTime * 1.1f) * 18f;
            float curlY = MathF.Cos(pl.X * 0.022f - (float)_ambientTime * 0.9f) * 18f;
            pl.Vx = (pl.Vx + curlX * dt) / (1f + 0.85f * dt);
            pl.Vy = (pl.Vy + curlY * dt) / (1f + 0.85f * dt);
            pl.X += pl.Vx * dt;
            pl.Y += pl.Vy * dt;
            pl.Radius += 16f * dt;
            pl.AccentShare = MathF.Max(0f, pl.AccentShare - 0.24f * dt);
        }

        (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        if (anyLive) EnsureTimer(w, h);
    }

    private void PaintFluid(DrawingContext dc, Rect rect, Color neutral, Color accent)
    {
        float intensity = (float)Math.Clamp(Intensity, 0.1, 1.5);
        var tokens = ArcThemeManager.Tokens;
        Color secondary = tokens.Series2;
        dc.Save();
        dc.ClipRect(rect);

        for (int i = 0; i < _plumes.Length; i++)
        {
            ref var pl = ref _plumes[i];
            if (!pl.Live) continue;
            float u = pl.Age / pl.Life;
            float fadeIn = Math.Clamp(u / 0.14f, 0f, 1f);
            float fadeOut = MathF.Pow(Math.Clamp(1f - u, 0f, 1f), 1.35f);
            float alpha = Math.Clamp(fadeIn * fadeOut * 0.28f * intensity, 0f, 0.48f);
            if (alpha <= 0.005f) continue;

            float share = Math.Clamp(pl.AccentShare, 0f, 1f);
            Color tintMid = ArcSpecialParts.LerpColor(secondary, accent, (i % 3 == 0) ? share : share * 0.7f);
            Color c = ArcSpecialParts.LerpColor(neutral, tintMid, Math.Clamp(share * 1.15f, 0f, 1f));
            float cx = rect.Left + pl.X;
            float cy = rect.Top + pl.Y;

            // Outer velvety diffusion halo
            float outerR = pl.Radius * 1.32f;
            var outerBrush = new RadialGradientBrush(
                new Point(cx, cy),
                outerR,
                [
                    new GradientStop(0.00f, ArcSpecialParts.WithAlpha(c, alpha * 0.85f)),
                    new GradientStop(0.45f, ArcSpecialParts.WithAlpha(c, alpha * 0.42f)),
                    new GradientStop(0.78f, ArcSpecialParts.WithAlpha(secondary, alpha * 0.14f)),
                    new GradientStop(1.00f, ArcSpecialParts.WithAlpha(c, 0f)),
                ]);
            ArcSpecialParts.DrawCircle(dc, cx, cy, outerR, new Paint(outerBrush, tokens.IsDark ? BlendMode.Screen : BlendMode.SrcOver));

            // Inner concentrated pigment filament displaced along velocity
            float speed = MathF.Sqrt(pl.Vx * pl.Vx + pl.Vy * pl.Vy);
            float coreShift = MathF.Min(pl.Radius * 0.28f, speed * 0.12f);
            float dx = speed > 1f ? pl.Vx / speed * coreShift : 0f;
            float dy = speed > 1f ? pl.Vy / speed * coreShift : 0f;
            float innerR = pl.Radius * 0.56f;
            var innerBrush = new RadialGradientBrush(
                new Point(cx + dx, cy + dy),
                innerR,
                [
                    new GradientStop(0.0f, ArcSpecialParts.WithAlpha(c, alpha * 0.95f)),
                    new GradientStop(1.0f, ArcSpecialParts.WithAlpha(c, 0f)),
                ]);
            ArcSpecialParts.DrawCircle(dc, cx + dx, cy + dy, innerR, new Paint(innerBrush));
        }

        dc.Restore();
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
