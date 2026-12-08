using System;
using System.Collections.Concurrent;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Special;

/// <summary>
/// Resolved optical tokens for <see cref="GlassSegmented"/> matching <c>GlassPaneToken</c>,
/// <c>GlassSegmentedToken</c>, and <c>GlassSegmentToken</c> in official Arc.
/// Every glass tint/highlight is neutral white or neutral surface at exact alpha so the material
/// stays neutral across accent presets.
/// </summary>
internal readonly record struct GlassSegmentedMaterial(
    float BlurRadius,
    float SheenRadius,
    Color Tint,
    Color FallbackTint,
    Color SolidFill,
    Color SolidStroke,
    Color EdgeLight,
    Color EdgeShade,
    Color Glaze,
    Color Sheen,
    Color LensFill,
    Color LensRim,
    Color LensSolidFill,
    Color LensSolidStroke)
{
    public const float DefaultBlurRadius = 22f;
    public const float DefaultSheenRadius = 180f;
    public const float TrackInset = 4f;
    public const float SegmentGap = 2f;
    public const float SegmentHeight = 34f;
    public const float SegmentHorizontalPadding = 14f;
    public const float IconSize = 16f;
    public const float IconGap = 6f;
    public const float DefaultLensSwell = 2f;
    public const float DisabledOpacity = 0.5f;
    public const float SurfaceBleed = 12f;

    public static GlassSegmentedMaterial Resolve(ArcDesignTokens tokens, float blurRadius)
    {
        bool dark = tokens.IsDark;
        Color white = new(1f, 1f, 1f, 1f);
        float safeBlur = float.IsFinite(blurRadius) ? MathF.Max(0f, blurRadius) : DefaultBlurRadius;
        return new GlassSegmentedMaterial(
            BlurRadius: safeBlur,
            SheenRadius: DefaultSheenRadius,
            Tint: ArcSpecialParts.WithAlpha(tokens.Surface, dark ? 0.52f : 0.46f),
            FallbackTint: ArcSpecialParts.WithAlpha(tokens.Surface, dark ? 0.86f : 0.84f),
            SolidFill: tokens.SurfaceRaised,
            SolidStroke: tokens.Border,
            EdgeLight: ArcSpecialParts.WithAlpha(white, dark ? 66f / 255f : 230f / 255f),
            EdgeShade: ArcSpecialParts.WithAlpha(dark ? tokens.Background : tokens.Foreground, dark ? 0.50f : 0.10f),
            Glaze: ArcSpecialParts.WithAlpha(white, dark ? 18f / 255f : 82f / 255f),
            Sheen: ArcSpecialParts.WithAlpha(white, dark ? 34f / 255f : 120f / 255f),
            LensFill: ArcSpecialParts.WithAlpha(white, dark ? 30f / 255f : 150f / 255f),
            LensRim: ArcSpecialParts.WithAlpha(white, dark ? 72f / 255f : 255f / 255f),
            LensSolidFill: tokens.Surface,
            LensSolidStroke: tokens.BorderStrong);
    }
}

/// <summary>
/// Dual-spring selection lens and pointer-sheen motion engine mirroring <c>GlassLens</c> and <c>GlassPaneGloss</c>.
/// Left and right lens edges spring independently (leading edge faster than trailing edge) so the lens
/// stretches naturally in the direction of travel and settles cleanly on arrival.
/// </summary>
internal sealed class GlassLensMotion
{
    /// <summary>Leading edge spring: quick, with a little give (<c>SpringSpec.FromVisual(0.28, 0.16)</c>).</summary>
    internal static readonly SpringSpec LeadSpring = SpringSpec.FromVisual(0.28, 0.16);

    /// <summary>Trailing edge spring: slower and calmer so the lens stretches in flight (<c>SpringSpec.FromVisual(0.46, 0.08)</c>).</summary>
    internal static readonly SpringSpec TrailSpring = SpringSpec.FromVisual(0.46, 0.08);

    /// <summary>Drag-follow spring: both edges tight (<c>SpringSpec.FromVisual(0.18, 0)</c>).</summary>
    internal static readonly SpringSpec DragSpring = SpringSpec.FromVisual(0.18, 0.0);

    /// <summary>Pointer sheen follow spring (<c>SpringSpec.FromVisual(0.35, 0)</c>).</summary>
    internal static readonly SpringSpec SheenFollowSpring = SpringSpec.FromVisual(0.35, 0.0);

    private const double SheenFadeInSeconds = 0.24;   // ArcMotionPresets.Standard
    private const double SheenFadeOutSeconds = 0.48;  // ArcMotionPresets.Considered
    private const double ReducedFadeOutSeconds = 0.06; // ArcMotionPresets.Instant / 2
    private const double ReducedFadeInSeconds = 0.12;  // ArcMotionPresets.Instant
    private const double OpacityRestoreSeconds = 0.16; // ArcMotionPresets.Fast

    private enum FadePhase
    {
        None,
        FadingOut,
        FadingIn,
        Restoring,
    }

    // Lens geometry (track-local pixels)
    private double _left;
    private double _leftVel;
    private double _leftTarget;
    private SpringSpec _leftSpec = LeadSpring;

    private double _right;
    private double _rightVel;
    private double _rightTarget;
    private SpringSpec _rightSpec = TrailSpring;

    private double _top;
    private double _height;
    private bool _hasTarget;

    // Press / drag swell (0..1)
    private double _lift;
    private double _liftVel;
    private double _liftTarget;

    // Lens opacity (0..1) for reduced-motion crossfade
    private double _opacity = 1.0;
    private double _fadeStartOpacity = 1.0;
    private double _fadeElapsed;
    private FadePhase _fadePhase = FadePhase.None;
    private Rect _fadeTarget;

    // Pointer sheen (track-local pixels + opacity 0..1)
    private double _sheenX;
    private double _sheenY;
    private double _sheenVx;
    private double _sheenVy;
    private double _sheenTargetX;
    private double _sheenTargetY;
    private double _sheenAlpha;
    private double _sheenAlphaTarget;
    private bool _sheenInitialized;

    public bool HasTarget => _hasTarget;

    public Rect CurrentRect => new(
        (float)_left,
        (float)_top,
        MathF.Max(0f, (float)(_right - _left)),
        (float)_height);

    public Rect TargetRect => new(
        (float)_leftTarget,
        (float)_top,
        MathF.Max(0f, (float)(_rightTarget - _leftTarget)),
        (float)_height);

    public double CurrentCenterX => (_left + _right) * 0.5;
    public double CurrentOpacity => _opacity;
    public double CurrentLift => _lift;
    public Point SheenPosition => new((float)_sheenX, (float)_sheenY);
    public double SheenAlpha => _sheenAlpha;

    public bool IsLensMoving =>
        _fadePhase != FadePhase.None
        || Math.Abs(_left - _leftTarget) >= 0.08
        || Math.Abs(_right - _rightTarget) >= 0.08
        || Math.Abs(_leftVel) >= 0.25
        || Math.Abs(_rightVel) >= 0.25;

    public bool NeedsTick =>
        IsLensMoving
        || Math.Abs(_lift - _liftTarget) >= 0.002
        || Math.Abs(_liftVel) >= 0.01
        || Math.Abs(_sheenAlpha - _sheenAlphaTarget) >= 0.002
        || (_sheenAlpha > 0.002 && (
            Math.Abs(_sheenX - _sheenTargetX) >= 0.1
            || Math.Abs(_sheenY - _sheenTargetY) >= 0.1
            || Math.Abs(_sheenVx) >= 0.25
            || Math.Abs(_sheenVy) >= 0.25));

    public void MoveTo(Rect target, bool animate, ArcMotionLevel motionLevel)
    {
        if (target.Width <= 0f || target.Height <= 0f)
        {
            return;
        }

        _top = target.Top;
        _height = target.Height;

        if (!_hasTarget || !animate || motionLevel == ArcMotionLevel.Off)
        {
            _hasTarget = true;
            _fadePhase = FadePhase.None;
            _left = _leftTarget = target.Left;
            _right = _rightTarget = target.Right;
            _leftVel = 0.0;
            _rightVel = 0.0;
            _opacity = 1.0;
            return;
        }

        if (motionLevel == ArcMotionLevel.Reduced)
        {
            _hasTarget = true;
            _leftTarget = target.Left;
            _rightTarget = target.Right;
            _leftVel = 0.0;
            _rightVel = 0.0;
            _fadeTarget = target;
            _fadeStartOpacity = _opacity;
            _fadeElapsed = 0.0;
            _fadePhase = FadePhase.FadingOut;
            return;
        }

        // Full motion: leading edge springs faster than trailing edge so the lens stretches in flight.
        _hasTarget = true;
        bool forward = target.Center.X >= (_left + _right) * 0.5;
        _leftTarget = target.Left;
        _rightTarget = target.Right;
        _leftSpec = forward ? TrailSpring : LeadSpring;
        _rightSpec = forward ? LeadSpring : TrailSpring;

        if (_opacity < 0.999)
        {
            _fadeStartOpacity = _opacity;
            _fadeElapsed = 0.0;
            _fadePhase = FadePhase.Restoring;
        }
        else
        {
            _fadePhase = FadePhase.None;
        }
    }

    public void DragTo(Rect target, ArcMotionLevel motionLevel)
    {
        if (target.Width <= 0f || target.Height <= 0f)
        {
            return;
        }

        _hasTarget = true;
        _top = target.Top;
        _height = target.Height;
        _fadePhase = FadePhase.None;
        _opacity = 1.0;

        if (motionLevel != ArcMotionLevel.Full)
        {
            _left = _leftTarget = target.Left;
            _right = _rightTarget = target.Right;
            _leftVel = 0.0;
            _rightVel = 0.0;
            return;
        }

        _leftTarget = target.Left;
        _rightTarget = target.Right;
        _leftSpec = DragSpring;
        _rightSpec = DragSpring;
    }

    public void SetLifted(bool lifted, ArcMotionLevel motionLevel)
    {
        double target = lifted && motionLevel == ArcMotionLevel.Full ? 1.0 : 0.0;
        if (Math.Abs(_liftTarget - target) < 0.001 && (motionLevel == ArcMotionLevel.Full || Math.Abs(_lift - target) < 0.001))
        {
            return;
        }
        _liftTarget = target;
        if (motionLevel != ArcMotionLevel.Full)
        {
            _lift = target;
            _liftVel = 0.0;
        }
    }

    public void PointSheenAt(Point? trackLocalPos, bool allowSheen, ArcMotionLevel motionLevel)
    {
        if (trackLocalPos is { } target && allowSheen && motionLevel == ArcMotionLevel.Full)
        {
            bool appearing = !_sheenInitialized || _sheenAlpha <= 0.001;
            _sheenInitialized = true;
            _sheenTargetX = target.X;
            _sheenTargetY = target.Y;
            _sheenAlphaTarget = 1.0;
            if (appearing)
            {
                _sheenX = target.X;
                _sheenY = target.Y;
                _sheenVx = 0.0;
                _sheenVy = 0.0;
            }
            return;
        }

        if (!_sheenInitialized)
        {
            return;
        }

        _sheenAlphaTarget = 0.0;
        if (trackLocalPos is not null || motionLevel != ArcMotionLevel.Full || !allowSheen)
        {
            _sheenAlpha = 0.0;
            _sheenVx = 0.0;
            _sheenVy = 0.0;
        }
    }

    public void SnapAll()
    {
        _left = _leftTarget;
        _right = _rightTarget;
        _leftVel = 0.0;
        _rightVel = 0.0;
        _lift = _liftTarget;
        _liftVel = 0.0;
        _opacity = 1.0;
        _fadePhase = FadePhase.None;
        _sheenX = _sheenTargetX;
        _sheenY = _sheenTargetY;
        _sheenVx = 0.0;
        _sheenVy = 0.0;
        _sheenAlpha = _sheenAlphaTarget;
    }

    public bool Step(double dt)
    {
        bool active = false;

        // 1. Reduced-motion crossfade or opacity restore
        switch (_fadePhase)
        {
            case FadePhase.FadingOut:
                _fadeElapsed += dt;
                if (_fadeElapsed >= ReducedFadeOutSeconds)
                {
                    _opacity = 0.0;
                    _left = _leftTarget = _fadeTarget.Left;
                    _right = _rightTarget = _fadeTarget.Right;
                    _top = _fadeTarget.Top;
                    _height = _fadeTarget.Height;
                    _leftVel = 0.0;
                    _rightVel = 0.0;
                    _fadeElapsed = 0.0;
                    _fadePhase = FadePhase.FadingIn;
                }
                else
                {
                    double t = Math.Clamp(_fadeElapsed / ReducedFadeOutSeconds, 0.0, 1.0);
                    double eased = 1.0 - (1.0 - t) * (1.0 - t);
                    _opacity = _fadeStartOpacity * (1.0 - eased);
                }
                active = true;
                break;

            case FadePhase.FadingIn:
                _fadeElapsed += dt;
                if (_fadeElapsed >= ReducedFadeInSeconds)
                {
                    _opacity = 1.0;
                    _fadePhase = FadePhase.None;
                }
                else
                {
                    double t = Math.Clamp(_fadeElapsed / ReducedFadeInSeconds, 0.0, 1.0);
                    double eased = 1.0 - (1.0 - t) * (1.0 - t);
                    _opacity = eased;
                    active = true;
                }
                break;

            case FadePhase.Restoring:
                _fadeElapsed += dt;
                if (_fadeElapsed >= OpacityRestoreSeconds)
                {
                    _opacity = 1.0;
                    _fadePhase = FadePhase.None;
                }
                else
                {
                    double t = Math.Clamp(_fadeElapsed / OpacityRestoreSeconds, 0.0, 1.0);
                    _opacity = _fadeStartOpacity + (1.0 - _fadeStartOpacity) * t;
                    active = true;
                }
                break;
        }

        // 2. Dual-edge lens springs (in pixel space, rest threshold 0.08px)
        if (_fadePhase is FadePhase.None or FadePhase.Restoring)
        {
            bool leftMoved = StepPixelSpring(ref _left, ref _leftVel, _leftTarget, dt, in _leftSpec);
            bool rightMoved = StepPixelSpring(ref _right, ref _rightVel, _rightTarget, dt, in _rightSpec);
            if (leftMoved || rightMoved)
            {
                active = true;
            }
        }

        // 3. Press / drag swell spring (0..1 on Snappy)
        if (ArcSpecialParts.StepSpring(ref _lift, ref _liftVel, _liftTarget, dt, in ArcMotionPresets.Snappy))
        {
            active = true;
        }
        else
        {
            _lift = _liftTarget;
            _liftVel = 0.0;
        }

        // 4. Pointer sheen position spring (pixel space) and alpha tween
        if (_sheenInitialized)
        {
            double da = _sheenAlphaTarget - _sheenAlpha;
            if (Math.Abs(da) >= 0.002)
            {
                double duration = da > 0 ? SheenFadeInSeconds : SheenFadeOutSeconds;
                double step = dt / duration;
                _sheenAlpha = da > 0
                    ? Math.Min(_sheenAlphaTarget, _sheenAlpha + step)
                    : Math.Max(_sheenAlphaTarget, _sheenAlpha - step);
                if (Math.Abs(_sheenAlphaTarget - _sheenAlpha) >= 0.002)
                {
                    active = true;
                }
                else
                {
                    _sheenAlpha = _sheenAlphaTarget;
                }
            }
            else
            {
                _sheenAlpha = _sheenAlphaTarget;
            }

            if (_sheenAlpha > 0.002)
            {
                bool sx = StepPixelSpring(ref _sheenX, ref _sheenVx, _sheenTargetX, dt, in SheenFollowSpring);
                bool sy = StepPixelSpring(ref _sheenY, ref _sheenVy, _sheenTargetY, dt, in SheenFollowSpring);
                if (sx || sy)
                {
                    active = true;
                }
            }
            else
            {
                _sheenX = _sheenTargetX;
                _sheenY = _sheenTargetY;
                _sheenVx = 0.0;
                _sheenVy = 0.0;
            }
        }

        return active;
    }

    private static bool StepPixelSpring(ref double value, ref double velocity, double target, double dt, in SpringSpec spec)
    {
        double dx = value - target;
        if (Math.Abs(dx) < 0.08 && Math.Abs(velocity) < 0.25)
        {
            value = target;
            velocity = 0.0;
            return false;
        }

        var (nextDx, nextV) = SpringSolver.Evaluate(in spec, dx, velocity, dt);
        value = target + nextDx;
        velocity = nextV;
        if (Math.Abs(nextDx) < 0.08 && Math.Abs(nextV) < 0.25)
        {
            value = target;
            velocity = 0.0;
            return false;
        }
        return true;
    }
}

/// <summary>
/// Optical frosted-glass track and refractive selection lens painter for <see cref="GlassSegmented"/>.
/// Faithfully implements the layer stack from <c>GlassPane</c> (<c>GlassPaneFrost</c> + <c>GlassPaneGloss</c>)
/// and <c>GlassLens</c>: compositor backdrop blur, resting outer shadow, neutral tint / fallback tint / opaque solid,
/// top-down optical glaze, pointer specular sheen, directional 1px edge bevel + localized pointer edge glow,
/// and the bright translucent selection lens pill with press swell and vertical specular rim.
/// </summary>
internal static class GlassSegmentedOptics
{
    private static readonly ConcurrentDictionary<int, Filter> s_backdropFilterCache = new();

    internal static void PaintTrackAndLens(
        DrawingContext dc,
        Rect trackRect,
        float blurRadius,
        bool isFrosted,
        bool isSolid,
        Point sheenTrackLocal,
        float sheenAlpha,
        float sheenIntensity,
        bool hasLens,
        Rect lensTrackLocal,
        float lensOpacity,
        float lensLift,
        float lensSwell,
        ArcDesignTokens tokens)
    {
        if (trackRect.Width <= 1f || trackRect.Height <= 1f)
        {
            return;
        }

        var material = GlassSegmentedMaterial.Resolve(tokens, blurRadius);
        float maxTrackR = MathF.Min(trackRect.Width, trackRect.Height) * 0.5f;
        float trackR = MathF.Min((float)tokens.RadiusPill, maxTrackR);
        var trackShape = new RoundRect(trackRect, trackR);
        var trackInner = new RoundRect(trackRect.Inflate(-0.5f), MathF.Max(0f, trackR - 0.5f));

        // 1. Frost: real compositor backdrop blur BEFORE outer shadow so shadow is never blurred into the glass.
        if (isFrosted && !isSolid && material.BlurRadius > 0.01f)
        {
            dc.DrawBackdrop(trackShape, GetBackdropFilter(material.BlurRadius), 1f);
        }

        // 2. Resting outer shadow around the glass track (hollowed inside shape so it never darkens translucent glass).
        DrawRestingShadow(dc, in trackShape, tokens.IsDark);

        // 3. Track glass gloss or ReduceTransparency opaque fallback.
        PaintTrackSurface(
            dc,
            trackRect,
            in trackShape,
            in trackInner,
            isFrosted,
            isSolid,
            new Point(trackRect.Left + sheenTrackLocal.X, trackRect.Top + sheenTrackLocal.Y),
            sheenAlpha,
            sheenIntensity,
            in material);

        // 4. Selection lens floating inside the track.
        if (!hasLens || lensOpacity <= 0.001f || lensTrackLocal.Width <= 0.5f || lensTrackLocal.Height <= 0.5f)
        {
            return;
        }

        float grow = Math.Clamp(lensLift, 0f, 1.5f) * MathF.Max(0f, lensSwell);
        var lensRect = new Rect(
            trackRect.Left + lensTrackLocal.Left - grow,
            trackRect.Top + lensTrackLocal.Top - grow,
            lensTrackLocal.Width + grow * 2f,
            lensTrackLocal.Height + grow * 2f);

        PaintLens(dc, lensRect, lensOpacity, lensLift, isSolid, tokens, in material);
    }

    private static void PaintTrackSurface(
        DrawingContext dc,
        Rect rect,
        in RoundRect shape,
        in RoundRect inner,
        bool isFrosted,
        bool isSolid,
        Point sheenCenter,
        float sheenAlpha,
        float sheenIntensity,
        in GlassSegmentedMaterial material)
    {
        const float edgeWidth = 1f;

        if (isSolid)
        {
            dc.FillRoundRect(shape, material.SolidFill);
            dc.StrokeRoundRect(inner, material.SolidStroke, new Stroke(edgeWidth));
            return;
        }

        // Neutral glass tint (frosted) or higher-opacity fallback tint (NoBackdrop)
        dc.FillRoundRect(shape, isFrosted ? material.Tint : material.FallbackTint);

        float effectiveAlpha = Math.Clamp(sheenAlpha * sheenIntensity, 0f, 1f);
        float sheenRadius = MathF.Max(1f, material.SheenRadius);

        dc.Save();
        dc.ClipRoundRect(shape);

        // Top-down optical glaze: min(h, max(24, h * 0.6))
        float glazeH = MathF.Min(rect.Height, MathF.Max(24f, rect.Height * 0.6f));
        var glazeBrush = new LinearGradientBrush(
            new Point(rect.Center.X, rect.Top),
            new Point(rect.Center.X, rect.Top + glazeH),
            [
                new GradientStop(0f, material.Glaze),
                new GradientStop(1f, ArcSpecialParts.WithAlpha(material.Glaze, 0f)),
            ]);
        dc.FillRect(new Rect(rect.Left, rect.Top, rect.Width, glazeH), new Paint(glazeBrush));

        // Pointer-driven radial specular sheen
        if (effectiveAlpha > 0.002f)
        {
            Color centerCol = ArcSpecialParts.WithAlpha(material.Sheen, material.Sheen.A * effectiveAlpha);
            Color midCol = ArcSpecialParts.WithAlpha(material.Sheen, material.Sheen.A * 0.4f * effectiveAlpha);
            Color outerCol = ArcSpecialParts.WithAlpha(material.Sheen, 0f);
            var sheenBrush = new RadialGradientBrush(
                sheenCenter,
                sheenRadius,
                [
                    new GradientStop(0.00f, centerCol),
                    new GradientStop(0.45f, midCol),
                    new GradientStop(1.00f, outerCol),
                ]);
            dc.FillCircle(sheenCenter, sheenRadius, new Paint(sheenBrush));
        }

        dc.Restore();

        // Directional 1px specular rim bevel (bright top-left -> 35% at 0.45 -> faint shade bottom-right)
        Color edgeLight = material.EdgeLight;
        Color edgeMid = ArcSpecialParts.WithAlpha(edgeLight, edgeLight.A * 0.35f);
        var edgeBrush = new LinearGradientBrush(
            rect.TopLeft,
            rect.BottomRight,
            [
                new GradientStop(0.00f, edgeLight),
                new GradientStop(0.45f, edgeMid),
                new GradientStop(1.00f, material.EdgeShade),
            ]);
        dc.StrokeRoundRect(inner, new Paint(edgeBrush), new Stroke(edgeWidth));

        // Localized brighter edge highlight near the pointer (reach = sheenRadius * 0.8, opacity = alpha * 0.8)
        if (effectiveAlpha > 0.002f)
        {
            float reach = sheenRadius * 0.8f;
            Color pureLight = new(edgeLight.R, edgeLight.G, edgeLight.B, 1f);
            var glowBrush = new RadialGradientBrush(
                sheenCenter,
                reach,
                [
                    new GradientStop(0.00f, ArcSpecialParts.WithAlpha(pureLight, effectiveAlpha * 0.80f)),
                    new GradientStop(0.50f, ArcSpecialParts.WithAlpha(pureLight, effectiveAlpha * 0.36f)),
                    new GradientStop(1.00f, ArcSpecialParts.WithAlpha(pureLight, 0f)),
                ]);
            dc.StrokeRoundRect(inner, new Paint(glowBrush), new Stroke(edgeWidth * 1.5f));
        }
    }

    private static void PaintLens(
        DrawingContext dc,
        Rect lensRect,
        float opacity,
        float lift,
        bool isSolid,
        ArcDesignTokens tokens,
        in GlassSegmentedMaterial material)
    {
        float maxR = MathF.Min(lensRect.Width, lensRect.Height) * 0.5f;
        float lensR = MathF.Min((float)tokens.RadiusPill, maxR);
        var shape = new RoundRect(lensRect, lensR);
        var rim = new RoundRect(lensRect.Inflate(-0.5f), MathF.Max(0f, lensR - 0.5f));

        bool pushLayer = opacity < 0.999f;
        if (pushLayer)
        {
            dc.PushLayer(new LayerOptions(Math.Clamp(opacity, 0f, 1f), BlendMode.SrcOver, lensRect.Inflate(8f)));
        }

        try
        {
            // Resting shadow beneath the lens pill (matches GlassLens BoxShadow = ShadowResting)
            DrawRestingShadow(dc, in shape, tokens.IsDark);

            if (isSolid)
            {
                dc.FillRoundRect(shape, material.LensSolidFill);
                dc.StrokeRoundRect(rim, material.LensSolidStroke, new Stroke(1f));
                return;
            }

            // Translucent bright glass lens fill
            dc.FillRoundRect(shape, material.LensFill);

            // Vertical specular rim (1.0 top -> 0.25 at 0.6 -> 0.50 bottom), brightened from 0.75 to 1.0 when lifted
            float rimBoost = 0.75f + 0.25f * Math.Clamp(lift, 0f, 1f);
            Color rimColor = material.LensRim;
            var rimBrush = new LinearGradientBrush(
                new Point(lensRect.Center.X, lensRect.Top),
                new Point(lensRect.Center.X, lensRect.Bottom),
                [
                    new GradientStop(0.00f, ArcSpecialParts.WithAlpha(rimColor, rimColor.A * rimBoost)),
                    new GradientStop(0.60f, ArcSpecialParts.WithAlpha(rimColor, rimColor.A * 0.25f * rimBoost)),
                    new GradientStop(1.00f, ArcSpecialParts.WithAlpha(rimColor, rimColor.A * 0.50f * rimBoost)),
                ]);
            dc.StrokeRoundRect(rim, new Paint(rimBrush), new Stroke(1f));
        }
        finally
        {
            if (pushLayer)
            {
                dc.PopLayer();
            }
        }
    }

    private static void DrawRestingShadow(DrawingContext dc, in RoundRect shape, bool isDark)
    {
        // Mirrors ArcDesignTokens.ShadowResting: dark 0 1px 2px rgba(0,0,0,0.18), light 0 1px 2px rgba(0,0,0,0.04)
        dc.DrawBoxShadow(shape, new BoxShadow(0f, 1f, 2f, 0f, new Color(0f, 0f, 0f, isDark ? 0.18f : 0.04f)));
    }

    private static Filter GetBackdropFilter(float blurRadius)
    {
        // Same Gaussian sigma + subtle saturation boost mapping as GlassCardOptics so all glass components match identically.
        int key = Math.Clamp((int)MathF.Round(blurRadius * 10f), 1, 1000);
        return s_backdropFilterCache.GetOrAdd(key, static k =>
        {
            float r = k / 10f;
            float sigma = r * 0.57735f + 0.5f;
            return new Filter(
                FilterOperation.Blur(sigma),
                FilterOperation.Saturate(1.22f));
        });
    }
}
