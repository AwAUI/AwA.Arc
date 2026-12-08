using System;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special;

/// <summary>
/// Frosted glass surface card framed by a directional 1px specular rim light, a pointer-tracking radial sheen
/// that brightens the nearest edge, and optional smooth spring-damped perspective tilt.
/// </summary>
public sealed partial class GlassCard : Component
{
    private readonly Ref<Element> _cardRef = new();
    private readonly State<Point> _sheenPos = new(new Point(0.25f, 0.2f));
    private readonly State<bool> _pointerOver = new(false);
    private readonly State<double> _tiltX = new(0.0);
    private readonly State<double> _tiltY = new(0.0);

    private double _txVal;
    private double _txVel;
    private double _txTarget;
    private double _tyVal;
    private double _tyVel;
    private double _tyTarget;
    private IDisposable? _animTimer;

    public Node? Child { get; set; }
    public string Eyebrow { get; set; } = "Optical Glass";
    public string Title { get; set; } = "Frosted Glass Card";
    public string Subtitle { get; set; } = "Specular edge light and pointer-driven surface sheen.";
    public double MaxTilt { get; set; } = 8.0;
    public double SheenIntensity { get; set; } = 1.0;
    public Point Tilt { get; set; }
    public float Width { get; set; } = 340f;
    public float Height { get; set; } = 196f;
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        _animTimer?.Dispose();
        _animTimer = null;
    }

    protected override Node Build()
    {
        bool over = _pointerOver.Value;
        Point sheen = over ? _sheenPos.Value : new Point(0.5f + Math.Clamp(Tilt.X, -1f, 1f) * 0.45f, 0.5f + Math.Clamp(Tilt.Y, -1f, 1f) * 0.45f);
        double tx = _tiltX.Value;
        double ty = _tiltY.Value;
        double sheenStrength = Math.Clamp(SheenIntensity, 0.0, 1.0);
        float w = MathF.Max(180f, Width);
        float h = MathF.Max(110f, Height);
        var tokens = ArcThemeManager.Tokens;

        var glassSurface = new PaintSurface((dc, rect) => PaintGlassPane(dc, rect, sheen, over, (float)sheenStrength, tokens))
        {
            Width = w,
            Height = h,
            Class = "absolute inset-0 block pointer-events-none",
        };
        glassSurface.Attributes["data-slot"] = "arc-glass-card-pane";

        Node content = Child ?? BuildDefaultContent();
        var contentHost = new Div
        {
            Class = "relative z-10 flex h-full w-full flex-col justify-between p-5",
            Children = [content],
        };
        contentHost.Attributes["data-slot"] = "arc-glass-card-content";

        double maxTilt = Math.Clamp(MaxTilt, 0.0, 20.0);
        string transformCss = maxTilt > 0.01 && (Math.Abs(tx) > 0.02 || Math.Abs(ty) > 0.02)
            ? FormattableString.Invariant($"transform: perspective(900px) rotateX({ty:0.##}deg) rotateY({tx:0.##}deg);")
            : "";

        var root = new Div
        {
            Ref = _cardRef,
            Style = FormattableString.Invariant($"width: {w:0.##}px; height: {h:0.##}px; {transformCss}"),
            OnPointerEnter = e =>
            {
                _pointerOver.Value = true;
                UpdatePointer(e);
            },
            OnPointerMove = UpdatePointer,
            OnPointerLeave = _ =>
            {
                _pointerOver.Value = false;
                StartTiltSpring(0.0, 0.0);
            },
            Children = [glassSurface, contentHost],
        };

        var styled = ArcSpecialParts.Style(
            root,
            "arc-glass-card",
            "arc-special-glass relative inline-flex overflow-hidden rounded-panel shadow-floating select-none",
            Class,
            Rest);
        styled.Attributes["data-hover"] = over ? "true" : "false";
        return styled;
    }

    private Node BuildDefaultContent()
    {
        return new Div
        {
            Class = "flex h-full flex-col justify-between",
            Children =
            [
                new Div
                {
                    Class = "flex items-center justify-between gap-2",
                    Children =
                    [
                        new UIText(Eyebrow) { Class = "text-[11px] font-semibold tracking-wider text-accent uppercase" },
                        new Div
                        {
                            Class = "flex size-8 items-center justify-center rounded-pill border border-border/60 bg-surface-raised/60 text-foreground",
                            Children = [ArcSpecialParts.Glyph(ArcIcons.Sparkles, "size-4 pointer-events-none")],
                        },
                    ],
                },
                new Div
                {
                    Class = "flex flex-col gap-1",
                    Children =
                    [
                        new UIText(Title) { Class = "text-base font-semibold text-foreground" },
                        new UIText(Subtitle) { Class = "text-xs text-secondary leading-relaxed" },
                    ],
                },
                new Div
                {
                    Class = "flex items-center gap-2 text-[11px] text-muted",
                    Children =
                    [
                        new Div { Class = "rounded-pill border border-border/60 bg-surface/50 px-2.5 py-0.5", Children = [new UIText("1px Specular Rim")] },
                        new Div { Class = "rounded-pill border border-border/60 bg-surface/50 px-2.5 py-0.5", Children = [new UIText("Spring Tilt")] },
                    ],
                },
            ],
        };
    }

    private void UpdatePointer(PointerEvent e)
    {
        if (_cardRef.Current is not { } el) return;
        var rect = el.BoundingRect;
        if (!rect.IsFinite || rect.Width <= 0f) rect = el.GetBoundingClientRect();
        if (rect.Width <= 0f || rect.Height <= 0f) return;

        float nx = Math.Clamp((e.Position.X - rect.Left) / rect.Width, 0f, 1f);
        float ny = Math.Clamp((e.Position.Y - rect.Top) / rect.Height, 0f, 1f);
        _sheenPos.Value = new Point(nx, ny);

        double maxTilt = Math.Clamp(MaxTilt, 0.0, 20.0);
        if (maxTilt > 0.01)
        {
            double targetX = (nx - 0.5) * 2.0 * maxTilt;
            double targetY = (0.5 - ny) * 2.0 * maxTilt;
            StartTiltSpring(targetX, targetY);
        }
    }

    private void StartTiltSpring(double tx, double ty)
    {
        _txTarget = tx;
        _tyTarget = ty;
        _animTimer?.Dispose();
        _animTimer = null;
        if (Root?.Clock is null)
        {
            _txVal = tx;
            _tyVal = ty;
            _txVel = 0;
            _tyVel = 0;
            _tiltX.Value = tx;
            _tiltY.Value = ty;
            return;
        }
        ScheduleTick();
    }

    private void ScheduleTick()
    {
        _animTimer = Root?.Clock?.Schedule(TimeSpan.FromMilliseconds(16), () =>
        {
            bool mx = ArcSpecialParts.StepSpring(ref _txVal, ref _txVel, _txTarget, 1.0 / 60.0, ArcMotionPresets.Smooth);
            bool my = ArcSpecialParts.StepSpring(ref _tyVal, ref _tyVel, _tyTarget, 1.0 / 60.0, ArcMotionPresets.Smooth);
            _tiltX.Value = _txVal;
            _tiltY.Value = _tyVal;
            if (mx || my) ScheduleTick();
            else _animTimer = null;
        });
    }

    private static void PaintGlassPane(DrawingContext dc, Rect rect, Point sheenNorm, bool pointerOver, float intensity, ArcDesignTokens tokens)
    {
        if (rect.Width <= 0 || rect.Height <= 0) return;
        float radius = (float)Math.Clamp(tokens.RadiusPanel, 12.0, 28.0);
        var rr = new RoundRect(rect, radius);

        // Ambient chromatic refraction backdrop hint
        var tint = new LinearGradientBrush(
            rect.TopLeft,
            rect.BottomRight,
            [
                new GradientStop(0f, ArcSpecialParts.WithAlpha(tokens.SurfaceRaised, tokens.IsDark ? 0.55f : 0.72f)),
                new GradientStop(0.55f, ArcSpecialParts.WithAlpha(tokens.Accent, tokens.IsDark ? 0.08f : 0.05f)),
                new GradientStop(1f, ArcSpecialParts.WithAlpha(tokens.SurfaceMuted, tokens.IsDark ? 0.42f : 0.62f)),
            ]);
        dc.FillRoundRect(rr, new Paint(tint));

        // Pointer-tracking specular sheen
        if (intensity > 0.01f)
        {
            float sx = sheenNorm.X * rect.Width;
            float sy = sheenNorm.Y * rect.Height;
            float bloomR = MathF.Max(rect.Width, rect.Height) * 0.62f;
            float boost = (pointerOver ? 0.28f : 0.14f) * intensity;
            Color light = tokens.IsDark ? new Color(1f, 1f, 1f, 1f) : new Color(1f, 1f, 1f, 1f);
            var sheenBrush = new RadialGradientBrush(
                new Point(sx, sy),
                bloomR,
                [
                    new GradientStop(0f, ArcSpecialParts.WithAlpha(light, boost)),
                    new GradientStop(0.5f, ArcSpecialParts.WithAlpha(tokens.Accent, boost * 0.25f)),
                    new GradientStop(1f, ArcSpecialParts.WithAlpha(light, 0f)),
                ]);
            dc.FillRoundRect(rr, new Paint(sheenBrush));
        }

        // Directional 1px rim bevel light (bright top-left -> soft bottom-right)
        var rimBrush = new LinearGradientBrush(
            rect.TopLeft,
            rect.BottomRight,
            [
                new GradientStop(0f, ArcSpecialParts.WithAlpha(new Color(1f, 1f, 1f, 1f), tokens.IsDark ? 0.42f : 0.85f)),
                new GradientStop(0.45f, ArcSpecialParts.WithAlpha(tokens.BorderStrong, 0.32f)),
                new GradientStop(1f, ArcSpecialParts.WithAlpha(tokens.Foreground, tokens.IsDark ? 0.12f : 0.14f)),
            ]);
        dc.StrokeRoundRect(new RoundRect(rect.Inflate(-0.5f), radius), new Paint(rimBrush), new Stroke(1.2f));
    }
}
