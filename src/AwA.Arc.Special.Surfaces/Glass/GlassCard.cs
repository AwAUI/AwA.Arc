using System;
using System.Globalization;
using System.Text;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special;

/// <summary>
/// Shared optical glass renderer used by <see cref="GlassMenu"/>, <see cref="GlassSegmented"/>,
/// <see cref="GlassTabBar"/>, and <see cref="MagnifyDock"/>: translucent neutral tint, top-down optical glaze,
/// pointer-tracked radial specular sheen, directional 1px specular rim bevel, and localized bright rim glow.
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
/// A card of frosted glass: arbitrary child content sits on a real blurred, neutrally tinted copy of what lies
/// behind the card (<see cref="DrawingContext.DrawBackdrop"/>), framed by a 1px directional edge light that is
/// bright along the top left and fades to a faint shade at the bottom right. A spring-smoothed radial sheen
/// follows the pointer and brightens the edge near it; with <see cref="MaxTilt"/> the card also leans toward the
/// pointer in 3D perspective while preserving real backdrop blur. <see cref="Tilt"/> drives the same light and lean
/// from an external signal (such as device orientation or sliders) while the pointer is elsewhere.
/// Zero DOM rebuilds occur during pointer tracking, sheen springing, or 3D perspective tilt animation.
/// </summary>
public sealed partial class GlassCard : Component
{
    /// <summary>Smooth critically-damped lean spring matching <c>TKCode.Arc.GlassCard.TiltSpring</c>.</summary>
    internal static readonly SpringSpec TiltSpring = SpringSpec.FromVisual(0.45, 0.0);

    private const double SheenFadeInDuration = 0.22;
    private const double SheenFadeOutDuration = 0.30;

    private readonly Ref<Element> _cardRef = new();
    private readonly Ref<Element> _paneRef = new();
    private readonly Ref<Element> _contentRef = new();

    private bool _initialized;
    private bool _isOver;
    private long? _touchPointerId;

    // Normalized sheen position (0..1 on card box) and spring velocity
    private double _sheenX = 0.5;
    private double _sheenY = 0.5;
    private double _sheenVx;
    private double _sheenVy;
    private double _sheenTargetX = 0.5;
    private double _sheenTargetY = 0.5;
    private double _sheenAlpha;
    private double _sheenAlphaTarget;

    // 3D lean in degrees (X = rotateY about vertical axis, Y = rotateX about horizontal axis)
    private double _leanX;
    private double _leanY;
    private double _leanVx;
    private double _leanVy;
    private double _leanTargetX;
    private double _leanTargetY;

    private string? _appliedTransform;
    private IDisposable? _animTimer;

    /// <summary>Arbitrary child nodes rendered inside the frosted glass card.</summary>
    public NodeList? Children { get; set; }

    /// <summary>Single child node rendered inside the card when <see cref="Children"/> is empty.</summary>
    public Node? Child { get; set; }

    /// <summary>Alias for <see cref="Child"/> matching Avalonia <c>ContentControl.Content</c>.</summary>
    public Node? Content { get; set; }

    /// <summary>Fallback eyebrow text rendered when no <see cref="Children"/>, <see cref="Child"/>, or <see cref="Content"/> is provided.</summary>
    public string Eyebrow { get; set; } = "Optical Glass";

    /// <summary>Fallback title text rendered when no custom content is provided.</summary>
    public string Title { get; set; } = "Frosted Glass Card";

    /// <summary>Fallback subtitle text rendered when no custom content is provided.</summary>
    public string Subtitle { get; set; } = "Specular edge light and pointer-driven surface sheen.";

    /// <summary>
    /// Largest lean toward the pointer in degrees (0..20); 0 (the default) keeps the card flat and only moves the light.
    /// </summary>
    public double MaxTilt { get; set; } = 0.0;

    /// <summary>Strength of the pointer sheen and localized edge glow (0..1); 0 leaves the glass still.</summary>
    public double SheenIntensity { get; set; } = 1.0;

    /// <summary>
    /// External light &amp; lean direction while the pointer is not over the card (-1..1 on each axis; (0, 0) is at rest).
    /// </summary>
    public Point Tilt { get; set; }

    /// <summary>Distance of the viewer from the card for perspective tilt, in px (default 1200; larger is flatter).</summary>
    public double TiltDepth { get; set; } = GlassCardMaterial.DefaultTiltDepth;

    /// <summary>Backdrop blur radius in px (default 22, matching <c>GlassPaneToken.BlurRadius</c>).</summary>
    public double BlurRadius { get; set; } = GlassCardMaterial.DefaultBlurRadius;

    /// <summary>
    /// When true, disables compositor backdrop blur and paints the higher-opacity translucent fallback tint so
    /// whatever lies behind the card shows through sharp (matching <c>NoBackdrop</c> mode).
    /// </summary>
    public bool NoBackdrop { get; set; }

    /// <summary>
    /// When true, renders an opaque raised surface with a plain 1px border, no blur, and no sheen
    /// (matching the ArcDesign <c>ReduceTransparency</c> accessibility token).
    /// </summary>
    public bool ReduceTransparency { get; set; }

    /// <summary>Optional corner radius override in px; defaults to <see cref="ArcDesignTokens.RadiusPanel"/>.</summary>
    public double? CornerRadius { get; set; }

    /// <summary>Optional fixed width in px. When omitted with default content, defaults to 340px.</summary>
    public float? Width { get; set; }

    /// <summary>Optional fixed height in px. When omitted, sizes automatically to fit its content.</summary>
    public float? Height { get; set; }

    /// <summary>Additional CSS classes merged onto the root element.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    /// <summary>True while the blurred backdrop shows through the card.</summary>
    public bool IsFrosted => !NoBackdrop && !ReduceTransparency;

    /// <summary>True under <see cref="ReduceTransparency"/>: opaque surface with plain border.</summary>
    public bool IsSolid => ReduceTransparency;

    /// <summary>Current perspective lean in degrees (X: rotateY about vertical axis, Y: rotateX about horizontal axis).</summary>
    public Point CurrentLean => new((float)_leanX, (float)_leanY);

    /// <summary>Current pointer/tilt sheen opacity (0..1).</summary>
    internal double SheenAlpha => _sheenAlpha;

    /// <summary>Current normalized sheen center (0..1 on card box).</summary>
    internal Point SheenNormalizedPosition => new((float)_sheenX, (float)_sheenY);

    protected override void OnUnmount()
    {
        _animTimer?.Dispose();
        _animTimer = null;
        _touchPointerId = null;
        _isOver = false;
    }

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        bool isFullMotion = tokens.MotionLevel == ArcMotionLevel.Full;
        double maxTilt = SanitizeMaxTilt(MaxTilt);
        double sheenIntensity = SanitizeSheenIntensity(SheenIntensity);
        Point clampedTilt = ClampTilt(Tilt);
        double tiltDepth = SanitizeTiltDepth(TiltDepth);
        double blurRadius = SanitizeBlurRadius(BlurRadius);
        double cornerRadius = CornerRadius is { } cr && double.IsFinite(cr) ? Math.Max(0.0, cr) : tokens.RadiusPanel;

        // First-mount synchronous state initialization so initial Tilt (e.g. TiltSignal demo) paints tilted on Frame 1.
        if (!_initialized)
        {
            _initialized = true;
            SyncFromTilt(clampedTilt, maxTilt, sheenIntensity, isFullMotion, animate: false);
        }

        UseEffect(() =>
        {
            if (!_isOver)
            {
                SyncFromTilt(clampedTilt, maxTilt, sheenIntensity, isFullMotion, animate: true);
            }
            else if (!isFullMotion || ReduceTransparency)
            {
                _sheenAlphaTarget = 0.0;
                _sheenAlpha = 0.0;
                _leanTargetX = 0.0;
                _leanTargetY = 0.0;
                _leanX = 0.0;
                _leanY = 0.0;
                _leanVx = 0.0;
                _leanVy = 0.0;
            }
            ApplyLeanTransform();
            EnsureAnim();
            return null;
        }, clampedTilt, maxTilt, sheenIntensity, tiltDepth, blurRadius, NoBackdrop, ReduceTransparency, cornerRadius, tokens.IsDark, isFullMotion);

        bool hasCustomContent = (Children is { Count: > 0 }) || Child is not null || Content is not null;

        var glassSurface = new DrawingSurface(ctx =>
        {
            var t = ArcThemeManager.PeekTokens();
            float bleed = GlassCardMaterial.SurfaceBleed;
            Rect cardRect = ctx.ContentBox.Inflate(-bleed);
            if (cardRect.Width <= 1f || cardRect.Height <= 1f)
            {
                cardRect = ctx.ContentBox;
            }

            float rad = CornerRadius is { } customR && double.IsFinite(customR)
                ? (float)Math.Max(0.0, customR)
                : (float)t.RadiusPanel;

            GlassCardOptics.PaintCard(
                ctx.DrawingContext,
                cardRect,
                rad,
                (float)SanitizeBlurRadius(BlurRadius),
                frosted: IsFrosted,
                isSolid: IsSolid,
                leanXDeg: (float)_leanX,
                leanYDeg: (float)_leanY,
                tiltDepth: (float)SanitizeTiltDepth(TiltDepth),
                sheenNorm: new Point((float)_sheenX, (float)_sheenY),
                sheenAlpha: (float)_sheenAlpha,
                sheenIntensity: (float)SanitizeSheenIntensity(SheenIntensity),
                tokens: t);
        })
        {
            Ref = _paneRef,
            ClipToBounds = false,
            AlwaysRepaint = true,
            Class = "pointer-events-none absolute block",
            Style = FormattableString.Invariant(
                $"left: -{GlassCardMaterial.SurfaceBleed:0}px; top: -{GlassCardMaterial.SurfaceBleed:0}px; right: -{GlassCardMaterial.SurfaceBleed:0}px; bottom: -{GlassCardMaterial.SurfaceBleed:0}px;"),
        };
        glassSurface.Attributes["data-slot"] = "arc-glass-card-pane";

        NodeList contentChildren = BuildContentChildren(hasCustomContent);
        string? initialTransform = FormatLeanTransform(_leanX, _leanY, tiltDepth);
        string contentStyle = initialTransform is not null
            ? FormattableString.Invariant($"padding: {GlassCardMaterial.DefaultCardPadding:0}px; transform-origin: 50% 50%; transform: {initialTransform};")
            : FormattableString.Invariant($"padding: {GlassCardMaterial.DefaultCardPadding:0}px; transform-origin: 50% 50%;");

        var contentHost = new Div
        {
            Ref = _contentRef,
            Class = "relative z-10 flex w-full flex-col text-sm text-foreground",
            Style = Height.HasValue || !hasCustomContent ? contentStyle + " height: 100%;" : contentStyle,
            Children = contentChildren,
        };
        contentHost.Attributes["data-slot"] = "arc-glass-card-content";

        var rootStyle = new StringBuilder();
        float? effectiveWidth = Width ?? (hasCustomContent ? null : 340f);
        if (effectiveWidth is { } w && float.IsFinite(w) && w > 0f)
        {
            rootStyle.Append(FormattableString.Invariant($"width: {w:0.##}px;"));
        }
        if (Height is { } h && float.IsFinite(h) && h > 0f)
        {
            rootStyle.Append(FormattableString.Invariant($" height: {h:0.##}px;"));
        }
        else if (!hasCustomContent)
        {
            rootStyle.Append(" min-height: 196px;");
        }
        rootStyle.Append(FormattableString.Invariant($" border-radius: {cornerRadius:0.##}px;"));

        var root = new Div
        {
            Ref = _cardRef,
            Role = Role.Group,
            Style = rootStyle.ToString(),
            OnPointerEnter = HandlePointerEnter,
            OnPointerMove = HandlePointerMove,
            OnPointerLeave = HandlePointerLeave,
            OnPointerDown = HandlePointerDown,
            OnPointerUp = HandlePointerUp,
            OnPointerCancel = HandlePointerCancel,
            Children = [glassSurface, contentHost],
        };

        var styled = ArcSpecialParts.Style(
            root,
            "arc-glass-card",
            "relative inline-flex flex-col select-none text-foreground",
            Class,
            Rest);
        styled.Attributes["data-hover"] = _isOver ? "true" : "false";
        styled.Attributes["data-frosted"] = IsFrosted ? "true" : "false";
        styled.Attributes["data-solid"] = IsSolid ? "true" : "false";
        return styled;
    }

    private NodeList BuildContentChildren(bool hasCustomContent)
    {
        if (Children is { Count: > 0 })
        {
            return Children;
        }
        if (Content is not null)
        {
            return [Content];
        }
        if (Child is not null)
        {
            return [Child];
        }
        return [BuildDefaultContent()];
    }

    private Node BuildDefaultContent()
    {
        return new Div
        {
            Class = "flex h-full flex-col justify-between gap-4",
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
                        new Div { Class = "rounded-pill border border-border/60 bg-surface/50 px-2.5 py-0.5", Children = [new UIText(IsFrosted ? "Backdrop Blur" : "Translucent")] },
                    ],
                },
            ],
        };
    }

    private void HandlePointerEnter(PointerEvent e)
    {
        if (e.PointerType == PointerType.Touch) return;
        _isOver = true;
        _cardRef.Current?.SetAttributeOverride("data-hover", "true");
        FollowPointer(e.Position);
    }

    private void HandlePointerMove(PointerEvent e)
    {
        if ((e.PointerType != PointerType.Touch && _isOver) || (_touchPointerId is { } tid && tid == e.PointerId))
        {
            FollowPointer(e.Position);
        }
    }

    private void HandlePointerLeave(PointerEvent e)
    {
        if (e.PointerType == PointerType.Touch) return;
        _isOver = false;
        _cardRef.Current?.SetAttributeOverride("data-hover", "false");
        FollowTilt(animate: true);
    }

    private void HandlePointerDown(PointerEvent e)
    {
        // A finger lights the card while down without stealing the press from interactive child content.
        if (e.PointerType == PointerType.Touch)
        {
            _touchPointerId = e.PointerId;
            _isOver = true;
            _cardRef.Current?.SetAttributeOverride("data-hover", "true");
            FollowPointer(e.Position);
        }
    }

    private void HandlePointerUp(PointerEvent e) => EndTouch(e.PointerId);

    private void HandlePointerCancel(PointerEvent e) => EndTouch(e.PointerId);

    private void EndTouch(long pointerId)
    {
        if (_touchPointerId == pointerId)
        {
            _touchPointerId = null;
            _isOver = false;
            _cardRef.Current?.SetAttributeOverride("data-hover", "false");
            FollowTilt(animate: true);
        }
    }

    private void FollowPointer(Point position)
    {
        if (_cardRef.Current is not { } el) return;
        var rect = el.BoundingRect;
        if (!rect.IsFinite || rect.Width <= 0f) rect = el.GetBoundingClientRect();
        if (rect.Width <= 0f || rect.Height <= 0f) return;

        double nx = Math.Clamp((position.X - rect.Left) / rect.Width, 0.0, 1.0);
        double ny = Math.Clamp((position.Y - rect.Top) / rect.Height, 0.0, 1.0);
        double tiltX = Math.Clamp(nx * 2.0 - 1.0, -1.0, 1.0);
        double tiltY = Math.Clamp(ny * 2.0 - 1.0, -1.0, 1.0);

        bool full = ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full;
        double sheenIntensity = SanitizeSheenIntensity(SheenIntensity);

        if (full && sheenIntensity > 0.0 && !ReduceTransparency)
        {
            bool appearing = _sheenAlpha <= 0.001;
            _sheenTargetX = nx;
            _sheenTargetY = ny;
            _sheenAlphaTarget = 1.0;
            if (appearing)
            {
                _sheenX = nx;
                _sheenY = ny;
                _sheenVx = 0.0;
                _sheenVy = 0.0;
            }
        }
        else
        {
            _sheenAlphaTarget = 0.0;
            _sheenAlpha = 0.0;
        }

        SetLeanTarget(tiltX, tiltY, SanitizeMaxTilt(MaxTilt), full, animate: true);
        EnsureAnim();
    }

    private void FollowTilt(bool animate)
    {
        bool full = ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full;
        SyncFromTilt(ClampTilt(Tilt), SanitizeMaxTilt(MaxTilt), SanitizeSheenIntensity(SheenIntensity), full, animate);
        EnsureAnim();
    }

    private void SyncFromTilt(Point tilt, double maxTilt, double sheenIntensity, bool isFullMotion, bool animate)
    {
        bool hasTilt = MathF.Abs(tilt.X) > 1e-4f || MathF.Abs(tilt.Y) > 1e-4f;
        if (!hasTilt || !isFullMotion)
        {
            _sheenAlphaTarget = 0.0;
            if (!animate || !isFullMotion || ReduceTransparency)
            {
                _sheenAlpha = 0.0;
            }
            SetLeanTarget(0.0, 0.0, maxTilt, isFullMotion, animate);
            return;
        }

        double nx = Math.Clamp((tilt.X + 1.0) * 0.5, 0.0, 1.0);
        double ny = Math.Clamp((tilt.Y + 1.0) * 0.5, 0.0, 1.0);

        if (sheenIntensity > 0.0 && !ReduceTransparency)
        {
            bool appearing = _sheenAlpha <= 0.001;
            _sheenTargetX = nx;
            _sheenTargetY = ny;
            _sheenAlphaTarget = 1.0;
            if (!animate || appearing)
            {
                _sheenX = nx;
                _sheenY = ny;
                _sheenVx = 0.0;
                _sheenVy = 0.0;
            }
            if (!animate)
            {
                _sheenAlpha = 1.0;
            }
        }
        else
        {
            _sheenAlphaTarget = 0.0;
            _sheenAlpha = 0.0;
        }

        SetLeanTarget(tilt.X, tilt.Y, maxTilt, isFullMotion, animate);
    }

    private void SetLeanTarget(double normX, double normY, double maxTilt, bool isFullMotion, bool animate)
    {
        // Toward the pointer: the edge under it tips away from the viewer (rotateY with x, rotateX against y).
        double tx = maxTilt > 0.0 && isFullMotion ? normX * maxTilt : 0.0;
        double ty = maxTilt > 0.0 && isFullMotion ? -normY * maxTilt : 0.0;
        _leanTargetX = tx;
        _leanTargetY = ty;
        if (!animate || !isFullMotion)
        {
            _leanX = tx;
            _leanY = ty;
            _leanVx = 0.0;
            _leanVy = 0.0;
            ApplyLeanTransform();
        }
    }

    private void EnsureAnim()
    {
        bool full = ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full;
        if (!full || Root?.Clock is null)
        {
            _sheenX = _sheenTargetX;
            _sheenY = _sheenTargetY;
            _sheenVx = 0.0;
            _sheenVy = 0.0;
            _sheenAlpha = full ? _sheenAlphaTarget : 0.0;
            _leanX = full ? _leanTargetX : 0.0;
            _leanY = full ? _leanTargetY : 0.0;
            _leanVx = 0.0;
            _leanVy = 0.0;
            ApplyLeanTransform();
            InvalidatePane();
            return;
        }

        if (_animTimer is not null)
        {
            return;
        }

        if (!NeedsStep())
        {
            ApplyLeanTransform();
            InvalidatePane();
            return;
        }

        ScheduleTick();
    }

    private bool NeedsStep()
    {
        return Math.Abs(_sheenX - _sheenTargetX) >= 0.001
            || Math.Abs(_sheenY - _sheenTargetY) >= 0.001
            || Math.Abs(_sheenVx) >= 0.005
            || Math.Abs(_sheenVy) >= 0.005
            || Math.Abs(_sheenAlpha - _sheenAlphaTarget) >= 0.002
            || Math.Abs(_leanX - _leanTargetX) >= 0.002
            || Math.Abs(_leanY - _leanTargetY) >= 0.002
            || Math.Abs(_leanVx) >= 0.005
            || Math.Abs(_leanVy) >= 0.005;
    }

    private void ScheduleTick()
    {
        _animTimer = Root?.Clock?.Schedule(TimeSpan.FromMilliseconds(16), () =>
        {
            _animTimer = null;
            if (!IsMounted) return;

            const double dt = 1.0 / 60.0;
            bool sx = ArcSpecialParts.StepSpring(ref _sheenX, ref _sheenVx, _sheenTargetX, dt, in GlassOpticalPainter.SheenFollow);
            bool sy = ArcSpecialParts.StepSpring(ref _sheenY, ref _sheenVy, _sheenTargetY, dt, in GlassOpticalPainter.SheenFollow);
            bool lx = ArcSpecialParts.StepSpring(ref _leanX, ref _leanVx, _leanTargetX, dt, in TiltSpring);
            bool ly = ArcSpecialParts.StepSpring(ref _leanY, ref _leanVy, _leanTargetY, dt, in TiltSpring);
            if (!sx) { _sheenX = _sheenTargetX; _sheenVx = 0.0; }
            if (!sy) { _sheenY = _sheenTargetY; _sheenVy = 0.0; }
            if (!lx) { _leanX = _leanTargetX; _leanVx = 0.0; }
            if (!ly) { _leanY = _leanTargetY; _leanVy = 0.0; }

            double da = _sheenAlphaTarget - _sheenAlpha;
            bool sa = Math.Abs(da) >= 0.002;
            if (sa)
            {
                double duration = da > 0 ? SheenFadeInDuration : SheenFadeOutDuration;
                double step = dt / duration;
                _sheenAlpha = da > 0
                    ? Math.Min(_sheenAlphaTarget, _sheenAlpha + step)
                    : Math.Max(_sheenAlphaTarget, _sheenAlpha - step);
                sa = Math.Abs(_sheenAlphaTarget - _sheenAlpha) >= 0.002;
            }
            if (!sa)
            {
                _sheenAlpha = _sheenAlphaTarget;
            }

            ApplyLeanTransform();
            InvalidatePane();

            if (sx || sy || lx || ly || sa)
            {
                ScheduleTick();
            }
        });
    }

    private void ApplyLeanTransform()
    {
        if (_contentRef.Current is not { } contentEl)
        {
            return;
        }
        string? transform = FormatLeanTransform(_leanX, _leanY, SanitizeTiltDepth(TiltDepth));
        if (string.Equals(_appliedTransform, transform, StringComparison.Ordinal))
        {
            return;
        }
        _appliedTransform = transform;
        contentEl.SetStyleOverride("transform", transform);
    }

    private void InvalidatePane() => (_paneRef.Current as DrawingSurfaceElement)?.InvalidatePaint();

    private static string? FormatLeanTransform(double leanX, double leanY, double depth)
    {
        if (Math.Abs(leanX) < 0.001 && Math.Abs(leanY) < 0.001)
        {
            return null;
        }
        return FormattableString.Invariant($"perspective({depth:0.##}px) rotateY({leanX:0.###}deg) rotateX({leanY:0.###}deg)");
    }

    private static double SanitizeMaxTilt(double v) => double.IsFinite(v) ? Math.Clamp(v, 0.0, 20.0) : 0.0;
    private static double SanitizeSheenIntensity(double v) => double.IsFinite(v) ? Math.Clamp(v, 0.0, 1.0) : 1.0;
    private static double SanitizeTiltDepth(double v) => double.IsFinite(v) && v >= 1.0 ? v : GlassCardMaterial.DefaultTiltDepth;
    private static double SanitizeBlurRadius(double v) => double.IsFinite(v) ? Math.Max(0.0, v) : GlassCardMaterial.DefaultBlurRadius;
    private static Point ClampTilt(Point p) => new(
        float.IsFinite(p.X) ? Math.Clamp(p.X, -1f, 1f) : 0f,
        float.IsFinite(p.Y) ? Math.Clamp(p.Y, -1f, 1f) : 0f);
}
