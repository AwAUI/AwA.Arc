using System;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special;

/// <summary>
/// Shared optical glass renderer matching AtomUI.Arc <c>GlassPane</c> / <c>GlassPaneToken</c>:
/// translucent neutral tint, top-down optical glaze, pointer-tracked radial specular sheen,
/// directional 1px specular rim bevel, and localized bright rim glow near the pointer.
/// </summary>
internal static class GlassOpticalPainter
{
    internal static readonly SpringSpec SheenFollow = SpringSpec.FromVisual(0.35, 0.0);

    internal static void PaintPane(
        DrawingContext dc,
        Rect rect,
        float radius,
        Point sheenNorm,
        float sheenAlpha,
        float sheenIntensity,
        ArcDesignTokens tokens)
    {
        if (rect.Width <= 1f || rect.Height <= 1f) return;
        bool dark = tokens.IsDark;
        var rr = new RoundRect(rect, radius);
        float alpha = Math.Clamp(sheenAlpha * sheenIntensity, 0f, 1f);

        // 1. Translucent glass tint over the backdrop-filter blur
        var tintGrad = new LinearGradientBrush(
            rect.TopLeft,
            rect.BottomRight,
            [
                new GradientStop(0f, ArcSpecialParts.WithAlpha(tokens.SurfaceRaised, dark ? 0.50f : 0.48f)),
                new GradientStop(0.55f, ArcSpecialParts.WithAlpha(tokens.Surface, dark ? 0.42f : 0.38f)),
                new GradientStop(1f, ArcSpecialParts.WithAlpha(tokens.SurfaceMuted, dark ? 0.48f : 0.44f)),
            ]);
        dc.FillRoundRect(rr, new Paint(tintGrad));

        dc.Save();
        dc.ClipRoundRect(rr);

        // 2. Top-down optical glaze (bright specular reflection fading from upper edge)
        float glazeH = MathF.Min(rect.Height, MathF.Max(26f, rect.Height * 0.58f));
        Color white = new(1f, 1f, 1f, 1f);
        var glazeGrad = new LinearGradientBrush(
            new Point(rect.Center.X, rect.Top),
            new Point(rect.Center.X, rect.Top + glazeH),
            [
                new GradientStop(0f, ArcSpecialParts.WithAlpha(white, dark ? 0.14f : 0.42f)),
                new GradientStop(0.42f, ArcSpecialParts.WithAlpha(white, dark ? 0.04f : 0.14f)),
                new GradientStop(1f, ArcSpecialParts.WithAlpha(white, 0f)),
            ]);
        dc.FillRect(new Rect(rect.Left, rect.Top, rect.Width, glazeH), new Paint(glazeGrad));

        // 3. Subtle chromatic caustics bounce along bottom-right edge
        var bounceGrad = new LinearGradientBrush(
            new Point(rect.Left, rect.Bottom - MathF.Min(28f, rect.Height * 0.32f)),
            new Point(rect.Left, rect.Bottom),
            [
                new GradientStop(0f, ArcSpecialParts.WithAlpha(white, 0f)),
                new GradientStop(1f, ArcSpecialParts.WithAlpha(dark ? tokens.Accent : white, dark ? 0.07f : 0.16f)),
            ]);
        dc.FillRect(new Rect(rect.Left, rect.Bottom - MathF.Min(28f, rect.Height * 0.32f), rect.Width, MathF.Min(28f, rect.Height * 0.32f)), new Paint(bounceGrad));

        // 4. Smooth pointer-tracking radial specular sheen
        float sx = rect.Left + Math.Clamp(sheenNorm.X, 0f, 1f) * rect.Width;
        float sy = rect.Top + Math.Clamp(sheenNorm.Y, 0f, 1f) * rect.Height;
        float sheenR = MathF.Max(130f, MathF.Max(rect.Width, rect.Height) * 0.56f);
        float restAlpha = (0.28f + 0.72f * alpha) * Math.Clamp(sheenIntensity, 0f, 1f);
        if (restAlpha > 0.01f)
        {
            float peak = (dark ? 0.18f : 0.44f) * restAlpha;
            var sheenBrush = new RadialGradientBrush(
                new Point(sx, sy),
                sheenR,
                [
                    new GradientStop(0.00f, ArcSpecialParts.WithAlpha(white, peak)),
                    new GradientStop(0.42f, ArcSpecialParts.WithAlpha(white, peak * 0.38f)),
                    new GradientStop(0.75f, ArcSpecialParts.WithAlpha(tokens.Accent, peak * 0.10f)),
                    new GradientStop(1.00f, ArcSpecialParts.WithAlpha(white, 0f)),
                ]);
            dc.FillCircle(new Point(sx, sy), sheenR, new Paint(sheenBrush, BlendMode.Screen));
        }

        dc.Restore();

        // 5. Directional 1px specular rim bevel (bright top-left -> crisp mid -> faint shade bottom-right)
        var innerRR = new RoundRect(rect.Inflate(-0.5f), MathF.Max(0f, radius - 0.5f));
        Color edgeLight = ArcSpecialParts.WithAlpha(white, dark ? 0.34f : 0.90f);
        Color edgeMid = ArcSpecialParts.WithAlpha(white, dark ? 0.12f : 0.32f);
        Color edgeShade = dark
            ? ArcSpecialParts.WithAlpha(new Color(0f, 0f, 0f, 1f), 0.46f)
            : ArcSpecialParts.WithAlpha(tokens.Foreground, 0.12f);
        var rimBrush = new LinearGradientBrush(
            rect.TopLeft,
            rect.BottomRight,
            [
                new GradientStop(0.00f, edgeLight),
                new GradientStop(0.44f, edgeMid),
                new GradientStop(1.00f, edgeShade),
            ]);
        dc.StrokeRoundRect(innerRR, new Paint(rimBrush), new Stroke(1f));

        // 6. Localized pointer-tracked edge specular highlight along the 1px rim
        if (alpha > 0.02f)
        {
            float rimGlowR = sheenR * 0.72f;
            var edgeGlow = new RadialGradientBrush(
                new Point(sx, sy),
                rimGlowR,
                [
                    new GradientStop(0.0f, ArcSpecialParts.WithAlpha(white, (dark ? 0.65f : 0.95f) * alpha)),
                    new GradientStop(0.55f, ArcSpecialParts.WithAlpha(white, (dark ? 0.24f : 0.45f) * alpha)),
                    new GradientStop(1.0f, ArcSpecialParts.WithAlpha(white, 0f)),
                ]);
            dc.StrokeRoundRect(innerRR, new Paint(edgeGlow), new Stroke(1.5f));
        }
    }

    internal static void PaintLensPill(
        DrawingContext dc,
        Rect lensRect,
        float radius,
        ArcDesignTokens tokens,
        bool isDanger = false,
        float? pointerNormX = null)
    {
        if (lensRect.Width <= 1f || lensRect.Height <= 1f) return;
        bool dark = tokens.IsDark;
        Color white = new(1f, 1f, 1f, 1f);
        var rr = new RoundRect(lensRect, radius);

        // Subtle drop glow under lifted glass lens
        dc.DrawBoxShadow(rr, new BoxShadow(0f, 2f, 8f, 0f, ArcSpecialParts.WithAlpha(new Color(0f, 0f, 0f, 1f), dark ? 0.26f : 0.10f)));

        Color topCol = isDanger
            ? ArcSpecialParts.WithAlpha(tokens.Danger, dark ? 0.26f : 0.16f)
            : ArcSpecialParts.WithAlpha(white, dark ? 0.20f : 0.76f);
        Color botCol = isDanger
            ? ArcSpecialParts.WithAlpha(tokens.Danger, dark ? 0.14f : 0.08f)
            : ArcSpecialParts.WithAlpha(tokens.SurfaceRaised, dark ? 0.34f : 0.56f);

        var lensGrad = new LinearGradientBrush(
            lensRect.TopLeft,
            lensRect.BottomLeft,
            [
                new GradientStop(0f, topCol),
                new GradientStop(1f, botCol),
            ]);
        dc.FillRoundRect(rr, new Paint(lensGrad));

        if (pointerNormX is { } px)
        {
            dc.Save();
            dc.ClipRoundRect(rr);
            float gx = lensRect.Left + Math.Clamp(px, 0f, 1f) * lensRect.Width;
            var glow = new RadialGradientBrush(
                new Point(gx, lensRect.Center.Y),
                lensRect.Width * 0.5f,
                [
                    new GradientStop(0f, ArcSpecialParts.WithAlpha(isDanger ? tokens.Danger : white, dark ? 0.22f : 0.52f)),
                    new GradientStop(1f, ArcSpecialParts.WithAlpha(white, 0f)),
                ]);
            dc.FillRect(lensRect, new Paint(glow));
            dc.Restore();
        }

        // Crisp top-bright specular rim around the lens
        var rimGrad = new LinearGradientBrush(
            lensRect.TopLeft,
            lensRect.BottomLeft,
            [
                new GradientStop(0f, ArcSpecialParts.WithAlpha(white, dark ? 0.44f : 0.96f)),
                new GradientStop(0.55f, ArcSpecialParts.WithAlpha(white, dark ? 0.14f : 0.45f)),
                new GradientStop(1f, ArcSpecialParts.WithAlpha(tokens.Foreground, dark ? 0.16f : 0.08f)),
            ]);
        dc.StrokeRoundRect(new RoundRect(lensRect.Inflate(-0.5f), MathF.Max(0f, radius - 0.5f)), new Paint(rimGrad), new Stroke(1f));
    }
}

/// <summary>
/// Frosted glass surface card framed by a directional 1px specular rim light, a spring-smoothed
/// pointer-tracking radial sheen that brightens the nearest edge, and backdrop blur refraction.
/// Zero DOM rebuilds during pointer tracking and spring settling.
/// </summary>
public sealed partial class GlassCard : Component
{
    private readonly Ref<Element> _cardRef = new();
    private readonly Ref<Element> _paneRef = new();
    private readonly State<bool> _pointerOver = new(false);

    private double _sheenX = 0.28;
    private double _sheenY = 0.22;
    private double _sheenVx;
    private double _sheenVy;
    private double _sheenTargetX = 0.28;
    private double _sheenTargetY = 0.22;
    private double _sheenAlpha;
    private double _sheenAlphaTarget;
    private bool _isOver;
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
        float w = MathF.Max(180f, Width);
        float h = MathF.Max(110f, Height);

        var glassSurface = new DrawingSurface(ctx =>
        {
            var tokens = ArcThemeManager.Tokens;
            float radius = (float)Math.Clamp(tokens.RadiusPanel, 12.0, 28.0);
            Point sheen = _isOver || _sheenAlpha > 0.01
                ? new Point((float)_sheenX, (float)_sheenY)
                : new Point(0.5f + Math.Clamp(Tilt.X, -1f, 1f) * 0.45f, 0.5f + Math.Clamp(Tilt.Y, -1f, 1f) * 0.45f);
            GlassOpticalPainter.PaintPane(
                ctx.DrawingContext,
                ctx.ContentBox,
                radius,
                sheen,
                (float)_sheenAlpha,
                (float)Math.Clamp(SheenIntensity, 0.0, 1.0),
                tokens);
        })
        {
            Ref = _paneRef,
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

        var root = new Div
        {
            Ref = _cardRef,
            Style = FormattableString.Invariant($"width: {w:0.##}px; height: {h:0.##}px;"),
            OnPointerEnter = e =>
            {
                _isOver = true;
                _sheenAlphaTarget = 1.0;
                if (!_pointerOver.Peek()) _pointerOver.Value = true;
                UpdatePointer(e, jumpPosition: _sheenAlpha <= 0.01);
            },
            OnPointerMove = e => UpdatePointer(e, jumpPosition: false),
            OnPointerLeave = _ =>
            {
                _isOver = false;
                _sheenAlphaTarget = 0.0;
                if (_pointerOver.Peek()) _pointerOver.Value = false;
                EnsureAnim();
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
                        new Div { Class = "rounded-pill border border-border/60 bg-surface/50 px-2.5 py-0.5", Children = [new UIText("Backdrop Blur")] },
                    ],
                },
            ],
        };
    }

    private void UpdatePointer(PointerEvent e, bool jumpPosition)
    {
        if (_cardRef.Current is not { } el) return;
        var rect = el.BoundingRect;
        if (!rect.IsFinite || rect.Width <= 0f) rect = el.GetBoundingClientRect();
        if (rect.Width <= 0f || rect.Height <= 0f) return;

        double nx = Math.Clamp((e.Position.X - rect.Left) / rect.Width, 0.0, 1.0);
        double ny = Math.Clamp((e.Position.Y - rect.Top) / rect.Height, 0.0, 1.0);
        _sheenTargetX = nx;
        _sheenTargetY = ny;
        if (jumpPosition || ArcThemeManager.Peek().MotionLevel != ArcMotionLevel.Full)
        {
            _sheenX = nx;
            _sheenY = ny;
            _sheenVx = 0;
            _sheenVy = 0;
        }
        EnsureAnim();
    }

    private void EnsureAnim()
    {
        if (ArcThemeManager.Peek().MotionLevel != ArcMotionLevel.Full || Root?.Clock is null)
        {
            _sheenX = _sheenTargetX;
            _sheenY = _sheenTargetY;
            _sheenVx = 0;
            _sheenVy = 0;
            _sheenAlpha = _sheenAlphaTarget;
            (_paneRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
            return;
        }
        if (_animTimer is not null) return;
        ScheduleTick();
    }

    private void ScheduleTick()
    {
        _animTimer = Root?.Clock?.Schedule(TimeSpan.FromMilliseconds(16), () =>
        {
            _animTimer = null;
            if (!IsMounted) return;
            const double dt = 1.0 / 60.0;
            bool mx = ArcSpecialParts.StepSpring(ref _sheenX, ref _sheenVx, _sheenTargetX, dt, in GlassOpticalPainter.SheenFollow);
            bool my = ArcSpecialParts.StepSpring(ref _sheenY, ref _sheenVy, _sheenTargetY, dt, in GlassOpticalPainter.SheenFollow);
            double da = _sheenAlphaTarget - _sheenAlpha;
            bool ma = Math.Abs(da) > 0.005;
            if (ma) _sheenAlpha += da * Math.Min(1.0, dt * (_sheenAlphaTarget > _sheenAlpha ? 14.0 : 9.0));
            else _sheenAlpha = _sheenAlphaTarget;

            (_paneRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
            if (mx || my || ma) ScheduleTick();
        });
    }
}
