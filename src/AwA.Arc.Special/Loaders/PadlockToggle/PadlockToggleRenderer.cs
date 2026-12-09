using System;
using System.Collections.Generic;
using System.Numerics;
using System.Threading;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;

namespace AwA.Arc.Special;

/// <summary>
/// Pure <see cref="DrawingContext"/> vector &amp; micro-grain renderer for <see cref="PadlockToggle"/>,
/// ported 1:1 from <c>TKCode.Arc.PadlockToggle.Render.cs</c>.
/// </summary>
internal sealed class PadlockToggleRenderer : IDisposable
{
    private const int ShackleArchSteps = 22;
    private const int GrainSide = 256;

    private static readonly string[] s_fontFamilies = ["system-ui", "sans-serif"];
    private static readonly Lazy<byte[]> s_brushedGrainPixels = new(BuildBrushedGrainPixels, LazyThreadSafetyMode.ExecutionAndPublication);
    private static readonly (double Cos, double Sin)[] s_shackleArchUnit = BuildShackleArchUnit();

    // Per-instance brushed micro-grain bitmap (disposed cleanly on unmount).
    private Bitmap? _grainBitmap;

    // Cached look resources (rebuilt on size, width, theme, or accent change).
    private bool _lookDirty = true;
    private double _sizedForW = -1;
    private double _sizedForBoundsW = -1;
    private bool _sizedIsDark;
    private Color _sizedAccent;
    private Color _sizedTokensAccent;
    private Color _sizedTokensFg;
    private PadlockTogglePalette _palette;

    // Cached body & hardware paints / strokes.
    private Paint? _bodyFill;
    private Paint? _bodyCurveSheen;
    private Paint? _bodySideChamfer;
    private Paint? _bodyDiagChamfer;
    private Paint? _streakBrush;
    private Paint? _streakFocusBrush;
    private Paint? _glintBrush;
    private Stroke? _bodyEdgeStroke;
    private Stroke? _bevelHiStroke;
    private Stroke? _bevelLoStroke;
    private BoxShadow _bodyShadowPrimaryPx;
    private BoxShadow _bodyShadowSecondaryPx;

    private Stroke? _shackleShadowStroke;
    private Stroke? _shackleEdgeStroke;
    private Stroke? _shackleBodyStroke;
    private Stroke? _shackleShadeStroke;
    private Stroke? _shackleSpecStroke;
    private Stroke? _shackleGlintStroke;
    private Stroke? _shackleTipRimStroke;

    private Paint? _collarFill;
    private Stroke? _collarHiStroke;
    private Stroke? _collarEdgeStroke;
    private Paint? _socketWellBrush;
    private Stroke? _socketRimStroke;

    private VectorPath? _keyholePath;
    private Paint? _keyholeRecessBrush;
    private Paint? _keyholeLitBrush;
    private Paint? _keyholeHotCoreBrush;
    private Stroke? _keyholeInnerShadowStroke;
    private Stroke? _shockwaveStroke;
    private Color _shockwaveColor;

    // Cached shackle geometry (rebuilt only while shackle moves or width/theme changes).
    private VectorPath? _shacklePath;
    private Paint? _shackleBodyPaint;
    private double _cachedShackleW = -1;
    private double _cachedShackleTravel = double.NaN;
    private double _cachedShackleSwivel = double.NaN;
    private Point _cachedTipPoint;
    private double _cachedTipPersp = 1.0;

    // Cached caption TextLayouts.
    private double _textLockW = -1;
    private double _textWrapW = -1;
    private string _cachedLockedLabel = string.Empty;
    private string _cachedUnlockedLabel = string.Empty;
    private string _cachedLockedDesc = string.Empty;
    private string _cachedUnlockedDesc = string.Empty;
    private Color _cachedFg;
    private Color _cachedSecondaryFg;
    private TextEngine? _cachedTextEngine;
    private TextLayout? _lockedLabelLayout;
    private TextLayout? _unlockedLabelLayout;
    private TextLayout? _lockedDescLayout;
    private TextLayout? _unlockedDescLayout;

    public double LabelSlotHeight { get; private set; }
    public double DescSlotHeight { get; private set; }
    public double CaptionWidth { get; private set; }
    public double TextWrapWidth => _textWrapW;
    public Color ResolvedKeyholeAccent => _palette.ResolvedAccent;

    public void InvalidateLook()
    {
        _lookDirty = true;
    }

    public void Dispose()
    {
        _grainBitmap?.Dispose();
        _grainBitmap = null;
        _lookDirty = true;
    }

    public Size Measure(
        double requestedSize,
        double availableWidth,
        bool showLabel,
        string lockedLabel,
        string unlockedLabel,
        string lockedDescription,
        string unlockedDescription,
        TextEngine textEngine,
        ArcDesignTokens tokens)
    {
        double lockW = PadlockTogglePalette.ComputeLockWidth(requestedSize, availableWidth);
        double stageW = Math.Ceiling(lockW / PadlockTogglePalette.ContainerWidthFraction);
        double stageH = lockW * PadlockTogglePalette.StageHeightRatio;

        double captionW = 0;
        double captionH = 0;
        if (showLabel)
        {
            double wrapW = double.IsInfinity(availableWidth) || double.IsNaN(availableWidth) || availableWidth <= 0
                ? Math.Max(stageW, PadlockTogglePalette.DescriptionMaxWidth)
                : Math.Max(lockW, Math.Min(availableWidth, Math.Max(stageW, PadlockTogglePalette.DescriptionMaxWidth)));

            var caption = MeasureCaption(
                lockW,
                wrapW,
                lockedLabel,
                unlockedLabel,
                lockedDescription,
                unlockedDescription,
                textEngine,
                tokens,
                out _,
                out _);
            captionW = caption.Width;
            captionH = caption.Height;
        }

        double desiredW = Math.Ceiling(Math.Max(stageW, captionW));
        if (!double.IsInfinity(availableWidth) && !double.IsNaN(availableWidth) && availableWidth > 0)
        {
            desiredW = Math.Min(availableWidth, desiredW);
        }
        double desiredH = Math.Ceiling(stageH + (showLabel && captionH > 0 ? PadlockTogglePalette.CaptionGap + captionH : 0));
        return new Size((float)desiredW, (float)desiredH);
    }

    public void Paint(
        DrawingContext dc,
        Rect contentBox,
        TextEngine textEngine,
        ArcDesignTokens tokens,
        bool isDarkMode,
        PadlockTogglePhysics physics,
        double requestedSize,
        bool locked,
        bool isEnabled,
        bool isFullMotion,
        bool isFocusVisible,
        bool showLabel,
        string lockedLabel,
        string unlockedLabel,
        string lockedDescription,
        string unlockedDescription,
        Color? explicitAccent)
    {
        if (contentBox.Width <= 0f || contentBox.Height <= 0f)
        {
            return;
        }

        double lockW = PadlockTogglePalette.ComputeLockWidth(requestedSize, contentBox.Width);
        if (lockW <= 0)
        {
            return;
        }

        EnsureLook(lockW, contentBox.Width, isDarkMode, tokens, explicitAccent);

        if (showLabel)
        {
            double stageW = Math.Ceiling(lockW / PadlockTogglePalette.ContainerWidthFraction);
            double wrapW = Math.Max(lockW, Math.Min(contentBox.Width, Math.Max(stageW, PadlockTogglePalette.DescriptionMaxWidth)));
            var cap = MeasureCaption(
                lockW,
                wrapW,
                lockedLabel,
                unlockedLabel,
                lockedDescription,
                unlockedDescription,
                textEngine,
                tokens,
                out double labelH,
                out double descH);
            LabelSlotHeight = labelH;
            DescSlotHeight = descH;
            CaptionWidth = cap.Width;
        }
        else
        {
            LabelSlotHeight = 0;
            DescSlotHeight = 0;
            CaptionWidth = 0;
        }

        dc.Save();
        dc.Translate(contentBox.X, contentBox.Y);

        if (!isEnabled)
        {
            dc.PushLayer(new LayerOptions(PadlockTogglePalette.DisabledOpacity));
        }

        RenderPadlockAndCaption(dc, contentBox.Width, contentBox.Height, lockW, tokens, physics, locked, isFullMotion, showLabel);

        if (!isEnabled)
        {
            dc.PopLayer();
        }

        if (isFocusVisible && isEnabled)
        {
            DrawFocusRing(dc, contentBox.Width, contentBox.Height, lockW, tokens.FocusRing);
        }

        dc.Restore();
    }

    private void RenderPadlockAndCaption(
        DrawingContext dc,
        double boundsW,
        double boundsH,
        double w,
        ArcDesignTokens tokens,
        PadlockTogglePhysics physics,
        bool locked,
        bool isFullMotion,
        bool showLabel)
    {
        double cx = boundsW / 2.0;
        double bodyTop = w * PadlockTogglePalette.TopRoomRatio;
        double bodyH = w * PadlockTogglePalette.BodyHeightRatio;
        double bodyRadius = w * PadlockTogglePalette.BodyRadiusRatio;
        var bodyRect = new Rect((float)(cx - (w / 2.0)), (float)bodyTop, (float)w, (float)bodyH);
        var bodyRound = new RoundRect(bodyRect, (float)bodyRadius);

        double dipY = physics.BodyBounceOffset * w;
        double pressScale = 1.0 - (0.024 * physics.Press);
        double scaleX = pressScale * (1.0 + (physics.BodySquash * 0.055));
        double scaleY = pressScale * (1.0 - (physics.BodySquash * 0.075));
        double rollRad = physics.EffectiveRoll(isFullMotion) * Math.PI / 180.0;
        double tiltShiftX = physics.TiltY * 0.008 * w;
        double tiltShiftY = -physics.TiltX * 0.008 * w;

        // 1. Grounded ambient & contact shadows beneath the padlock (tighten subtly when body dips on impact).
        DrawGroundShadow(dc, cx, bodyTop + bodyH, w, physics.BodyBounceOffset);

        // 2. Whole-padlock transform (dip, squash, open-shackle lean, hover tilt, press, rattle roll).
        float pivotX = (float)cx;
        float pivotY = (float)(bodyTop + (bodyH * 0.56));
        var lockTransform =
            Matrix3x2.CreateTranslation(-pivotX, -pivotY)
            * Matrix3x2.CreateScale((float)scaleX, (float)scaleY)
            * Matrix3x2.CreateRotation((float)rollRad)
            * Matrix3x2.CreateTranslation((float)(pivotX + tiltShiftX), (float)(pivotY + tiltShiftY + dipY));

        dc.Save();
        dc.Transform(lockTransform);

        // 3. 3D-projected hardened steel shackle (behind the body so seated legs disappear into sockets).
        DrawShackle(dc, cx, bodyTop, w, physics, locked, isFullMotion);

        // 4. Polished brushed-steel padlock body.
        DrawBody(dc, bodyRect, bodyRound, cx, bodyTop, w, bodyH, physics, locked, isFullMotion);

        // 5. Machined collar on the long leg & recessed latch socket on the top shoulder.
        DrawTopHardware(dc, cx, bodyTop, w, physics.ShackleTravel);

        dc.Restore();

        // 6. Clipped rolling state label and description (drawn crisp and level outside the lock tilt).
        if (showLabel)
        {
            double captionTop = (w * PadlockTogglePalette.StageHeightRatio) + PadlockTogglePalette.CaptionGap;
            DrawCaption(dc, cx, captionTop, boundsW, tokens, physics, isFullMotion);
        }
    }

    private void DrawGroundShadow(DrawingContext dc, double cx, double baseY, double w, double dipRatio)
    {
        double dipFactor = Math.Clamp(1.0 + (dipRatio * 3.5), 0.72, 1.35);
        double shadowY = baseY + (0.035 * w);

        double ambientOp = Math.Clamp(0.65 * dipFactor, 0.3, 1.0);
        float ambRx = (float)(0.54 * w);
        float ambRy = (float)(0.085 * w);
        float ambCy = (float)(shadowY + (0.02 * w));
        var ambRect = new Rect((float)cx - ambRx, ambCy - ambRy, ambRx * 2f, ambRy * 2f);
        var ambBrush = RadialEllipse(
            (float)cx,
            ambCy,
            ambRx,
            ambRy,
            (0f, PadlockTogglePalette.WithOpacity(_palette.ContactShadow, 0.55 * ambientOp)),
            (0.55f, PadlockTogglePalette.WithOpacity(_palette.ContactShadow, 0.22 * ambientOp)),
            (1f, Color.Transparent));
        dc.FillEllipse(ambRect, new Paint(ambBrush));

        double contactOp = Math.Clamp(0.85 * dipFactor, 0.4, 1.0);
        float conRx = (float)(0.42 * w / Math.Sqrt(dipFactor));
        float conRy = (float)(0.042 * w);
        float conCy = (float)shadowY;
        var conRect = new Rect((float)cx - conRx, conCy - conRy, conRx * 2f, conRy * 2f);
        var conBrush = RadialEllipse(
            (float)cx,
            conCy,
            conRx,
            conRy,
            (0f, PadlockTogglePalette.WithOpacity(_palette.ContactShadow, contactOp)),
            (0.58f, PadlockTogglePalette.WithOpacity(_palette.ContactShadow, 0.48 * contactOp)),
            (1f, Color.Transparent));
        dc.FillEllipse(conRect, new Paint(conBrush));
    }

    private void EnsureShackleGeometry(double w, double travel, double swivelDeg)
    {
        if (_shacklePath is not null
            && _shackleBodyPaint is not null
            && Math.Abs(_cachedShackleW - w) < 0.05
            && Math.Abs(_cachedShackleTravel - travel) < 0.0004
            && Math.Abs(_cachedShackleSwivel - swivelDeg) < 0.03)
        {
            return;
        }

        _cachedShackleW = w;
        _cachedShackleTravel = travel;
        _cachedShackleSwivel = swivelDeg;

        double r = PadlockTogglePalette.ShackleHalfSpan * w;
        double lift = PadlockTogglePalette.ShackleLift * w * travel;
        double archSpringY = -((PadlockTogglePalette.ShackleLockedStraight * w) + lift);
        double longBottomY = 0.16 * w;
        double shortBottomY = (0.09 * w) - lift;

        double phi = swivelDeg * Math.PI / 180.0;
        double cosPhi = Math.Cos(phi);
        double sinPhi = Math.Sin(phi);
        double depth = PadlockTogglePalette.PerspectiveDepth * w;

        Point Project(double u, double y, out double persp)
        {
            double x3 = -r + (u * cosPhi);
            double z3 = u * sinPhi;
            persp = depth / (depth - z3);
            return new Point((float)(x3 * persp), (float)(y * persp));
        }

        var pb = new PathBuilder();
        pb.MoveTo(Project(0, longBottomY, out _));
        pb.LineTo(Project(0, archSpringY, out _));

        var arch = s_shackleArchUnit;
        for (int i = 0; i < arch.Length; i++)
        {
            double u = r + (r * arch[i].Cos);
            double y = archSpringY - (r * arch[i].Sin);
            pb.LineTo(Project(u, y, out _));
        }

        _cachedTipPoint = Project(2.0 * r, shortBottomY, out _cachedTipPersp);
        pb.LineTo(_cachedTipPoint);

        _shacklePath = pb.ToPath();

        // Cylindrical metallic brush aligned to the shackle's bounding box (112 degrees).
        var b = _shacklePath.Bounds;
        float rodHalf = (float)(PadlockTogglePalette.ShackleThickness * w * 0.5);
        var gradBox = b.Inflate(rodHalf);
        _shackleBodyPaint = new Paint(Linear(
            112.0,
            gradBox,
            (0.0f, _palette.ShackleLow),
            (0.22f, _palette.ShackleHigh),
            (0.48f, _palette.ShackleMid),
            (0.74f, _palette.ShackleHigh),
            (1.0f, _palette.ShackleLow)));
    }

    private void DrawShackle(
        DrawingContext dc,
        double cx,
        double bodyTop,
        double w,
        PadlockTogglePhysics physics,
        bool locked,
        bool isFullMotion)
    {
        double swivel = physics.EffectiveSwivel(locked, isFullMotion);
        EnsureShackleGeometry(w, physics.ShackleTravel, swivel);
        var path = _shacklePath;
        if (path is null || _shackleBodyPaint is null)
        {
            return;
        }

        dc.Save();
        dc.Translate((float)cx, (float)bodyTop);

        // Soft cast shadow behind the shackle rod.
        dc.Save();
        dc.Translate((float)(0.014 * w), (float)(0.022 * w));
        dc.StrokePath(path, PadlockTogglePalette.WithOpacity(_palette.ContactShadow, 0.36), _shackleShadowStroke!);
        dc.Restore();

        // Outer steel contour + primary brushed cylindrical fill.
        dc.StrokePath(path, _palette.ShackleEdge, _shackleEdgeStroke!);
        dc.StrokePath(path, _shackleBodyPaint, _shackleBodyStroke!);

        // Lower cylindrical shade.
        dc.Save();
        dc.Translate((float)(0.008 * w), (float)(0.018 * w));
        dc.StrokePath(path, PadlockTogglePalette.WithOpacity(_palette.ShackleLow, 0.42), _shackleShadeStroke!);
        dc.Restore();

        // Specular ridge & razor chrome glint.
        dc.Save();
        dc.Translate((float)(-0.016 * w), (float)(-0.020 * w));
        dc.StrokePath(path, PadlockTogglePalette.WithOpacity(_palette.ShackleSpecular, 0.62), _shackleSpecStroke!);
        dc.StrokePath(path, PadlockTogglePalette.WithOpacity(_palette.ShackleSpecular, 0.85), _shackleGlintStroke!);
        dc.Restore();

        // Machined beveled end-cap on the exposed short leg when lifted clear of the body.
        if (physics.ShackleTravel > 0.34)
        {
            double capOpacity = Math.Clamp((physics.ShackleTravel - 0.34) / 0.16, 0.0, 1.0);
            float rx = (float)(PadlockTogglePalette.ShackleThickness * w * 0.50 * _cachedTipPersp);
            float ry = rx * 0.34f;
            var tipRect = new Rect(_cachedTipPoint.X - rx, _cachedTipPoint.Y - ry, rx * 2f, ry * 2f);
            var tipFill = new Paint(Linear(
                90.0,
                tipRect,
                (0.0f, PadlockTogglePalette.WithOpacity(_palette.ShackleLow, capOpacity)),
                (0.45f, PadlockTogglePalette.WithOpacity(_palette.ShackleMid, capOpacity)),
                (1.0f, PadlockTogglePalette.WithOpacity(_palette.ShackleLow, capOpacity))));
            dc.FillEllipse(tipRect, tipFill);
            dc.StrokePath(
                VectorPath.FromEllipse(tipRect),
                PadlockTogglePalette.WithOpacity(_palette.ShackleHigh, capOpacity),
                _shackleTipRimStroke!);
        }

        dc.Restore();
    }

    private void DrawTopHardware(DrawingContext dc, double cx, double bodyTop, double w, double shackleTravel)
    {
        // Right latch socket opening (milled oval well on top shoulder, revealed as short leg lifts).
        double rightX = cx + (PadlockTogglePalette.ShackleHalfSpan * w);
        double socketReveal = Math.Clamp((shackleTravel - 0.12) / 0.32, 0.0, 1.0);
        if (socketReveal > 0.02)
        {
            float rx = (float)(0.088 * w);
            float ry = (float)(0.022 * w);
            float sy = (float)(bodyTop + (0.012 * w));
            var socketRect = new Rect((float)rightX - rx, sy - ry, rx * 2f, ry * 2f);
            dc.PushLayer(new LayerOptions((float)socketReveal));
            dc.FillEllipse(socketRect, _socketWellBrush!);
            dc.StrokePath(VectorPath.FromEllipse(socketRect), _palette.SocketRim, _socketRimStroke!);
            dc.PopLayer();
        }

        // Left machined steel collar / sleeve where the anchored long leg enters the body.
        double leftX = cx - (PadlockTogglePalette.ShackleHalfSpan * w);
        double collarW = 0.215 * w;
        double collarH = 0.056 * w;
        var collarRect = new Rect(
            (float)(leftX - (collarW / 2.0)),
            (float)(bodyTop - (collarH * 0.58)),
            (float)collarW,
            (float)collarH);
        var collarRound = new RoundRect(collarRect, (float)(0.018 * w));

        float shadowRx = (float)(collarW * 0.56);
        float shadowRy = (float)(0.022 * w);
        float shadowY = (float)(bodyTop + (0.026 * w));
        dc.FillEllipse(
            new Rect((float)leftX - shadowRx, shadowY - shadowRy, shadowRx * 2f, shadowRy * 2f),
            PadlockTogglePalette.WithOpacity(_palette.ContactShadow, 0.55));
        dc.FillRoundRect(collarRound, _collarFill!);
        dc.StrokeRoundRect(collarRound, _palette.ShackleEdge, _collarEdgeStroke!);
        dc.DrawLine(
            new Point(collarRect.X + (float)(0.025 * w), collarRect.Y + (float)(0.008 * w)),
            new Point(collarRect.Right - (float)(0.025 * w), collarRect.Y + (float)(0.008 * w)),
            _palette.BevelHighlight,
            _collarHiStroke!);
    }

    private void DrawBody(
        DrawingContext dc,
        Rect bodyRect,
        RoundRect bodyRound,
        double cx,
        double bodyTop,
        double w,
        double bodyH,
        PadlockTogglePhysics physics,
        bool locked,
        bool isFullMotion)
    {
        // Base brushed-steel block with ambient + contact drop shadows.
        dc.DrawBoxShadow(bodyRound, _bodyShadowPrimaryPx);
        dc.DrawBoxShadow(bodyRound, _bodyShadowSecondaryPx);
        dc.FillRoundRect(bodyRound, _bodyFill!);

        dc.Save();
        dc.ClipRoundRect(bodyRound);

        // Curvature sheen, side chamfer reflections, diagonal studio key-light chamfer.
        dc.FillRect(bodyRect, _bodyCurveSheen!);
        dc.FillRect(bodyRect, _bodySideChamfer!);
        dc.FillRect(bodyRect, _bodyDiagChamfer!);

        // Horizontal brushed-steel micro-grain texture (deterministic Random(19) 256x256 tile).
        DrawBrushedGrain(dc, bodyRect);

        // Wandering / pointer-tracking / keyboard-focus-brightened light streak across the grain.
        DrawLightStreak(dc, bodyRect, w, bodyH, physics.StreakX, physics.StreakBoost);

        // Milled keyhole cut-out with accent illumination, ambient spill and bloom.
        var keyholeCenter = new Point((float)cx, (float)(bodyTop + (bodyH * 0.50)));
        DrawKeyhole(dc, keyholeCenter, w, physics.EffectiveGlow(locked, isFullMotion));

        // Lock-impact expanding accent shockwave ring from the keyhole.
        DrawShockwaveRing(dc, keyholeCenter, w, physics.RingClock);

        // Lock-impact sweeping specular metallic glint across the steel body.
        DrawImpactGlint(dc, bodyRect, w, bodyH, physics.GlintClock);

        // Crisp top catch-light bevel and bottom grounding bevel.
        float inset = bodyRect.Width * 0.16f;
        dc.DrawLine(
            new Point(bodyRect.X + inset, bodyRect.Y + 1f),
            new Point(bodyRect.Right - inset, bodyRect.Y + 1f),
            _palette.BevelHighlight,
            _bevelHiStroke!);
        dc.DrawLine(
            new Point(bodyRect.X + inset, bodyRect.Bottom - 1f),
            new Point(bodyRect.Right - inset, bodyRect.Bottom - 1f),
            _palette.BevelShadow,
            _bevelLoStroke!);

        dc.Restore();

        // Crisp 1 px metallic outer rim.
        dc.StrokeRoundRect(bodyRound, _palette.BodyEdge, _bodyEdgeStroke!);
    }

    private void DrawBrushedGrain(DrawingContext dc, Rect bodyRect)
    {
        var bmp = EnsureGrainBitmap();
        if (bmp is null || bmp.IsDisposed)
        {
            return;
        }
        float opacity = (float)_palette.BrushOpacity;
        if (opacity <= 0.001f)
        {
            return;
        }

        // Tile at 1:1 texel scale across bodyRect (matches Avalonia TileMode.Tile DestinationRect = 256x256).
        for (float y = bodyRect.Y; y < bodyRect.Bottom; y += GrainSide)
        {
            float tileH = MathF.Min(GrainSide, bodyRect.Bottom - y);
            for (float x = bodyRect.X; x < bodyRect.Right; x += GrainSide)
            {
                float tileW = MathF.Min(GrainSide, bodyRect.Right - x);
                dc.DrawImage(
                    bmp,
                    new Rect(0, 0, tileW, tileH),
                    new Rect(x, y, tileW, tileH),
                    ImageSampling.Linear,
                    opacity);
            }
        }
    }

    private void DrawLightStreak(DrawingContext dc, Rect bodyRect, double w, double bodyH, double streakX, double streakBoost)
    {
        float streakW = (float)(0.44 * w);
        float streakH = (float)(bodyH * 1.45);
        float sx = bodyRect.X + (float)(streakX * w);
        float sy = bodyRect.Y + (float)(bodyH * 0.5);
        float angle = (float)(18.0 * Math.PI / 180.0);

        var m = Matrix3x2.CreateTranslation(-streakW / 2f, -streakH / 2f)
                * Matrix3x2.CreateRotation(angle)
                * Matrix3x2.CreateTranslation(sx, sy);

        dc.Save();
        dc.Transform(m);
        var streakRect = new Rect(0, 0, streakW, streakH);
        dc.FillRect(streakRect, _streakBrush!);
        if (streakBoost > 0.01)
        {
            dc.PushLayer(new LayerOptions((float)Math.Clamp(streakBoost, 0.0, 1.0)));
            dc.FillRect(streakRect, _streakFocusBrush!);
            dc.PopLayer();
        }
        dc.Restore();
    }

    private void DrawKeyhole(DrawingContext dc, Point center, double w, double glow)
    {
        var accent = _palette.ResolvedAccent;

        // 1. Ambient accent spill across the brushed steel face around the keyhole.
        if (glow > 0.002)
        {
            float spillRadius = (float)(w * (0.40 + (0.06 * Math.Min(glow, 1.35))));
            double spillOp = Math.Clamp(glow, 0.0, 1.25) / 1.25;
            var spillBrush = new RadialGradientBrush(
                center,
                spillRadius,
                [
                    new GradientStop(0.0f, Oklch.WithAlpha(accent, 0.34 * spillOp)),
                    new GradientStop(0.50f, Oklch.WithAlpha(accent, 0.12 * spillOp)),
                    new GradientStop(1.0f, Oklch.WithAlpha(accent, 0.0)),
                ]);
            dc.FillCircle(center, spillRadius, new Paint(spillBrush));
        }

        var keyhole = _keyholePath;
        if (keyhole is null)
        {
            return;
        }

        // 2. Keyhole milled bevel (lower catch-light lip, upper dark milled shadow) and deep recess.
        dc.Save();
        dc.Translate(center.X, center.Y + (float)(0.012 * w));
        dc.FillPath(keyhole, _palette.KeyholeRimHighlight);
        dc.Restore();

        dc.Save();
        dc.Translate(center.X, center.Y - (float)(0.008 * w));
        dc.FillPath(keyhole, _palette.KeyholeRimShadow);
        dc.Restore();

        dc.Save();
        dc.Translate(center.X, center.Y);
        dc.FillPath(keyhole, _keyholeRecessBrush!);

        if (glow > 0.002)
        {
            dc.PushLayer(new LayerOptions((float)Math.Clamp(glow, 0.0, 1.0)));
            dc.FillPath(keyhole, _keyholeLitBrush!);
            dc.PopLayer();

            double coreOpacity = Math.Clamp((glow - 0.15) * 0.95, 0.0, 1.0);
            if (coreOpacity > 0.002)
            {
                dc.PushLayer(new LayerOptions((float)coreOpacity));
                dc.FillPath(keyhole, _keyholeHotCoreBrush!);
                dc.PopLayer();
            }
        }

        double innerShadowOp = Math.Clamp(1.0 - (glow * 0.55), 0.35, 1.0);
        dc.StrokePath(
            keyhole,
            PadlockTogglePalette.WithOpacity(_palette.KeyholeRimShadow, innerShadowOp),
            _keyholeInnerShadowStroke!);
        dc.Restore();

        // 3. Soft accent bloom halo radiating directly over the lit keyhole.
        if (glow > 0.002)
        {
            float bloomRadius = (float)(w * (0.23 + (0.055 * Math.Min(glow, 1.4))));
            double bloomOp = Math.Clamp(glow * 0.85, 0.0, 1.0);
            var bloomBrush = new RadialGradientBrush(
                center,
                bloomRadius,
                [
                    new GradientStop(0.0f, Oklch.WithAlpha(accent, 0.72 * bloomOp)),
                    new GradientStop(0.38f, Oklch.WithAlpha(accent, 0.30 * bloomOp)),
                    new GradientStop(1.0f, Oklch.WithAlpha(accent, 0.0)),
                ]);
            dc.FillCircle(center, bloomRadius, new Paint(bloomBrush));
        }
    }

    private void DrawShockwaveRing(DrawingContext dc, Point center, double w, double ringClock)
    {
        if (ringClock < 0)
        {
            return;
        }
        double u = Math.Clamp(ringClock / PadlockTogglePhysics.RingDuration, 0.0, 1.0);
        double eased = 1.0 - Math.Pow(1.0 - u, 2.8);
        float radius = (float)((0.11 + (0.56 * eased)) * w);
        double opacity = 0.88 * Math.Pow(1.0 - u, 1.45);
        if (opacity <= 0.002)
        {
            return;
        }
        var ringRect = new Rect(center.X - radius, center.Y - radius, radius * 2f, radius * 2f);
        dc.StrokePath(
            VectorPath.FromEllipse(ringRect),
            PadlockTogglePalette.WithOpacity(_shockwaveColor, opacity),
            _shockwaveStroke!);
    }

    private void DrawImpactGlint(DrawingContext dc, Rect bodyRect, double w, double bodyH, double glintClock)
    {
        if (glintClock < 0)
        {
            return;
        }
        double u = Math.Clamp(glintClock / PadlockTogglePhysics.GlintDuration, 0.0, 1.0);
        double eased = u < 0.5 ? 4 * u * u * u : 1 - (Math.Pow((-2 * u) + 2, 3) / 2);
        float gx = bodyRect.X - (float)(0.38 * w) + (float)(1.76 * w * eased);
        double opacity = 0.92 * Math.Sin(Math.PI * u);
        if (opacity <= 0.002)
        {
            return;
        }
        float glintW = (float)(0.40 * w);
        float glintH = (float)(bodyH * 1.4);
        var m = Matrix3x2.CreateTranslation(-glintW / 2f, -glintH / 2f)
                * Matrix3x2.CreateRotation((float)(16.0 * Math.PI / 180.0))
                * Matrix3x2.CreateTranslation(gx, bodyRect.Y + (float)(bodyH * 0.5));
        dc.Save();
        dc.PushLayer(new LayerOptions((float)opacity));
        dc.Transform(m);
        dc.FillRect(new Rect(0, 0, glintW, glintH), _glintBrush!);
        dc.PopLayer();
        dc.Restore();
    }

    private void DrawCaption(
        DrawingContext dc,
        double cx,
        double captionTop,
        double totalWidth,
        ArcDesignTokens tokens,
        PadlockTogglePhysics physics,
        bool isFullMotion)
    {
        double wrapW = _textWrapW > 0 ? _textWrapW : PadlockTogglePalette.DescriptionMaxWidth;
        float originX = (float)(cx - (wrapW / 2.0));
        double p = Math.Clamp(physics.LabelRollProgress, 0.0, 1.0);

        // 1. Clipped rolling state word ("Public" <-> "Private").
        if (LabelSlotHeight > 0)
        {
            var clipRect = new Rect(0f, (float)(captionTop - 2.0), (float)totalWidth, (float)(LabelSlotHeight + 4.0));
            dc.Save();
            dc.ClipRect(clipRect);

            if (p >= 0.999)
            {
                var current = physics.LabelToLocked ? _lockedLabelLayout : _unlockedLabelLayout;
                if (current is not null)
                {
                    float y = (float)(captionTop + ((LabelSlotHeight - current.Height) / 2.0));
                    current.Paint(dc, new Point(originX, y), new Paint(tokens.Foreground));
                }
            }
            else
            {
                double eased = 1.0 - Math.Pow(1.0 - p, 3);
                double travel = isFullMotion ? LabelSlotHeight * 0.92 : 0.0;
                int dir = physics.LabelRollDirection;

                var outgoing = physics.LabelFromLocked ? _lockedLabelLayout : _unlockedLabelLayout;
                var incoming = physics.LabelToLocked ? _lockedLabelLayout : _unlockedLabelLayout;

                double outOpacity = Math.Clamp(1.0 - (p * 1.55), 0.0, 1.0);
                if (outgoing is not null && outOpacity > 0.002)
                {
                    float y = (float)(captionTop + ((LabelSlotHeight - outgoing.Height) / 2.0) + (dir * travel * eased));
                    outgoing.Paint(dc, new Point(originX, y), new Paint(PadlockTogglePalette.WithOpacity(tokens.Foreground, outOpacity)));
                }

                double inOpacity = Math.Clamp((p - 0.12) / 0.88, 0.0, 1.0);
                if (incoming is not null && inOpacity > 0.002)
                {
                    float y = (float)(captionTop + ((LabelSlotHeight - incoming.Height) / 2.0) - (dir * travel * (1.0 - eased)));
                    incoming.Paint(dc, new Point(originX, y), new Paint(PadlockTogglePalette.WithOpacity(tokens.Foreground, inOpacity)));
                }
            }

            dc.Restore();
        }

        // 2. Description line underneath (stable fixed-height cell; wraps long text; crossfades smoothly).
        if (DescSlotHeight > 0)
        {
            double descTop = captionTop + LabelSlotHeight + PadlockTogglePalette.DescriptionGap;
            if (p >= 0.999)
            {
                var currentDesc = physics.LabelToLocked ? _lockedDescLayout : _unlockedDescLayout;
                currentDesc?.Paint(dc, new Point(originX, (float)descTop), new Paint(tokens.TextSecondary));
            }
            else
            {
                double eased = 1.0 - Math.Pow(1.0 - p, 3);
                double drift = isFullMotion ? 4.0 : 0.0;
                int dir = physics.LabelRollDirection;

                var outgoingDesc = physics.LabelFromLocked ? _lockedDescLayout : _unlockedDescLayout;
                var incomingDesc = physics.LabelToLocked ? _lockedDescLayout : _unlockedDescLayout;

                double outOpacity = Math.Clamp(1.0 - (p * 1.5), 0.0, 1.0);
                if (outgoingDesc is not null && outOpacity > 0.002)
                {
                    outgoingDesc.Paint(
                        dc,
                        new Point(originX, (float)(descTop + (dir * drift * eased))),
                        new Paint(PadlockTogglePalette.WithOpacity(tokens.TextSecondary, outOpacity)));
                }

                double inOpacity = Math.Clamp((p - 0.18) / 0.82, 0.0, 1.0);
                if (incomingDesc is not null && inOpacity > 0.002)
                {
                    incomingDesc.Paint(
                        dc,
                        new Point(originX, (float)(descTop - (dir * drift * (1.0 - eased)))),
                        new Paint(PadlockTogglePalette.WithOpacity(tokens.TextSecondary, inOpacity)));
                }
            }
        }
    }

    private void DrawFocusRing(DrawingContext dc, double boundsW, double boundsH, double w, Color focusRingColor)
    {
        double cx = boundsW / 2.0;
        double focusW = Math.Min(boundsW, Math.Max(w * 1.48, CaptionWidth + 24.0));
        var focusRect = new Rect((float)(cx - (focusW / 2.0)), 0f, (float)focusW, (float)boundsH)
            .Inflate(PadlockTogglePalette.FocusRingOutset);
        dc.StrokeRoundRect(new RoundRect(focusRect, PadlockTogglePalette.FocusRingRadius), focusRingColor, new Stroke(2f));
    }

    private void EnsureLook(double w, double boundsW, bool isDarkMode, ArcDesignTokens tokens, Color? explicitAccent)
    {
        Color exp = explicitAccent ?? Color.Transparent;
        if (!_lookDirty
            && Math.Abs(_sizedForW - w) < 0.05
            && Math.Abs(_sizedForBoundsW - boundsW) < 0.5
            && _sizedIsDark == isDarkMode
            && _sizedAccent == exp
            && _sizedTokensAccent == tokens.Accent
            && _sizedTokensFg == tokens.Foreground)
        {
            return;
        }

        _lookDirty = false;
        _sizedForW = w;
        _sizedForBoundsW = boundsW;
        _sizedIsDark = isDarkMode;
        _sizedAccent = exp;
        _sizedTokensAccent = tokens.Accent;
        _sizedTokensFg = tokens.Foreground;

        // Force shackle cylindrical brush rebuild on next draw.
        _shackleBodyPaint = null;

        var pal = PadlockTogglePalette.Create(isDarkMode, tokens, explicitAccent);
        _palette = pal;

        double cx = boundsW / 2.0;
        double bodyTop = w * PadlockTogglePalette.TopRoomRatio;
        double bodyH = w * PadlockTogglePalette.BodyHeightRatio;
        var bodyRect = new Rect((float)(cx - (w / 2.0)), (float)bodyTop, (float)w, (float)bodyH);
        float pxScale = (float)(w / PadlockTogglePalette.DefaultSize);

        _bodyFill = new Paint(Linear(
            102.0,
            bodyRect,
            (0.0f, pal.BodyMid),
            (0.18f, pal.BodyLight),
            (0.45f, pal.BodyMid),
            (0.72f, pal.BodyLight),
            (0.90f, pal.BodyMid),
            (1.0f, pal.BodyDark)));

        _bodyCurveSheen = new Paint(Linear(
            180.0,
            bodyRect,
            (0.0f, PadlockTogglePalette.WithOpacity(pal.BevelHighlight, 0.38)),
            (0.14f, Color.Transparent),
            (0.76f, Color.Transparent),
            (1.0f, PadlockTogglePalette.WithOpacity(pal.BevelShadow, 0.42))));

        _bodySideChamfer = new Paint(Linear(
            90.0,
            bodyRect,
            (0.0f, PadlockTogglePalette.WithOpacity(pal.BevelShadow, 0.28)),
            (0.09f, PadlockTogglePalette.WithOpacity(pal.BevelHighlight, 0.22)),
            (0.20f, Color.Transparent),
            (0.80f, Color.Transparent),
            (0.91f, PadlockTogglePalette.WithOpacity(pal.BevelHighlight, 0.18)),
            (1.0f, PadlockTogglePalette.WithOpacity(pal.BevelShadow, 0.30))));

        _bodyDiagChamfer = new Paint(Linear(
            156.0,
            bodyRect,
            (0.0f, pal.ChamferLight),
            (0.34f, Color.Transparent),
            (0.66f, Color.Transparent),
            (1.0f, pal.ChamferShadow)));

        var streakRect = new Rect(0f, 0f, (float)(0.44 * w), (float)(bodyH * 1.45));
        _streakBrush = new Paint(Linear(
            90.0,
            streakRect,
            (0.0f, Color.Transparent),
            (0.28f, PadlockTogglePalette.WithOpacity(pal.Streak, 0.38)),
            (0.50f, pal.Streak),
            (0.72f, PadlockTogglePalette.WithOpacity(pal.Streak, 0.38)),
            (1.0f, Color.Transparent)));

        _streakFocusBrush = new Paint(Linear(
            90.0,
            streakRect,
            (0.0f, Color.Transparent),
            (0.24f, PadlockTogglePalette.WithOpacity(pal.StreakFocus, 0.46)),
            (0.50f, pal.StreakFocus),
            (0.76f, PadlockTogglePalette.WithOpacity(pal.StreakFocus, 0.46)),
            (1.0f, Color.Transparent)));

        var glintRect = new Rect(0f, 0f, (float)(0.40 * w), (float)(bodyH * 1.4));
        _glintBrush = new Paint(Linear(
            106.0,
            glintRect,
            (0.0f, Color.Transparent),
            (0.25f, Color.Transparent),
            (0.48f, pal.Glint),
            (0.57f, PadlockTogglePalette.WithOpacity(pal.Glint, 0.32)),
            (0.78f, Color.Transparent),
            (1.0f, Color.Transparent)));

        _bodyEdgeStroke = new Stroke(MathF.Max(1.0f, 1.05f * pxScale));
        _bevelHiStroke = new Stroke(MathF.Max(1.0f, 1.35f * pxScale), StrokeCap.Round);
        _bevelLoStroke = new Stroke(MathF.Max(1.0f, 1.25f * pxScale), StrokeCap.Round);
        _bodyShadowPrimaryPx = ScaleShadow(pal.BodyShadowPrimary, pxScale);
        _bodyShadowSecondaryPx = ScaleShadow(pal.BodyShadowSecondary, pxScale);

        float rod = (float)(PadlockTogglePalette.ShackleThickness * w);
        _shackleShadowStroke = new Stroke(rod * 1.12f, StrokeCap.Butt, StrokeJoin.Round);
        _shackleEdgeStroke = new Stroke(rod + MathF.Max(1.6f, 2.0f * pxScale), StrokeCap.Butt, StrokeJoin.Round);
        _shackleBodyStroke = new Stroke(rod, StrokeCap.Butt, StrokeJoin.Round);
        _shackleShadeStroke = new Stroke(rod * 0.58f, StrokeCap.Butt, StrokeJoin.Round);
        _shackleSpecStroke = new Stroke(rod * 0.30f, StrokeCap.Round, StrokeJoin.Round);
        _shackleGlintStroke = new Stroke(rod * 0.11f, StrokeCap.Round, StrokeJoin.Round);
        _shackleTipRimStroke = new Stroke(MathF.Max(1.0f, 1.2f * pxScale));

        double leftX = cx - (PadlockTogglePalette.ShackleHalfSpan * w);
        double collarW = 0.215 * w;
        double collarH = 0.056 * w;
        var collarRect = new Rect(
            (float)(leftX - (collarW / 2.0)),
            (float)(bodyTop - (collarH * 0.58)),
            (float)collarW,
            (float)collarH);
        _collarFill = new Paint(Linear(
            90.0,
            collarRect,
            (0.0f, pal.CollarDark),
            (0.28f, pal.CollarLight),
            (0.52f, pal.ShackleHigh),
            (0.78f, pal.CollarLight),
            (1.0f, pal.CollarDark)));
        _collarHiStroke = new Stroke(MathF.Max(1.0f, 1.1f * pxScale), StrokeCap.Round);
        _collarEdgeStroke = new Stroke(MathF.Max(0.9f, 1.0f * pxScale));

        double rightX = cx + (PadlockTogglePalette.ShackleHalfSpan * w);
        float srx = (float)(0.088 * w);
        float sry = (float)(0.022 * w);
        float ssy = (float)(bodyTop + (0.012 * w));
        var socketRect = new Rect((float)rightX - srx, ssy - sry, srx * 2f, sry * 2f);
        _socketWellBrush = new Paint(Linear(
            180.0,
            socketRect,
            (0.0f, pal.SocketWell),
            (1.0f, Oklch.MixOklab(pal.SocketWell, pal.BodyDark, 0.35))));
        _socketRimStroke = new Stroke(MathF.Max(1.0f, 1.1f * pxScale));

        // Precision-milled keyhole silhouette built directly at pixel scale w for razor-sharp curves.
        _keyholePath = BuildKeyholePath(w, out Rect khBounds);
        Color accentHot = Oklch.MixOklab(pal.ResolvedAccent, Color.White, 0.72);
        Color accentDeep = Oklch.MixOklab(pal.ResolvedAccent, Color.Black, 0.24);

        _keyholeRecessBrush = new Paint(Linear(
            180.0,
            khBounds,
            (0.0f, pal.KeyholeRecessTop),
            (1.0f, pal.KeyholeRecessBottom)));

        _keyholeLitBrush = new Paint(RadialInRect(
            khBounds,
            0.5,
            0.29,
            0.65,
            0.78,
            (0.0f, accentHot),
            (0.28f, pal.ResolvedAccent),
            (1.0f, accentDeep)));

        _keyholeHotCoreBrush = new Paint(RadialInRect(
            khBounds,
            0.5,
            0.28,
            0.55,
            0.62,
            (0.0f, Color.White),
            (0.32f, accentHot),
            (1.0f, Oklch.WithAlpha(pal.ResolvedAccent, 0.0))));

        _keyholeInnerShadowStroke = new Stroke((float)(0.014 * w), StrokeCap.Round, StrokeJoin.Round);
        _shockwaveColor = Oklch.MixOklab(pal.ResolvedAccent, Color.White, 0.25);
        _shockwaveStroke = new Stroke(MathF.Max(1.6f, 2.2f * pxScale));
    }

    private Size MeasureCaption(
        double lockW,
        double wrapWidth,
        string lockedLabel,
        string unlockedLabel,
        string lockedDescription,
        string unlockedDescription,
        TextEngine textEngine,
        ArcDesignTokens tokens,
        out double labelSlotHeight,
        out double descSlotHeight)
    {
        EnsureText(lockW, wrapWidth, lockedLabel, unlockedLabel, lockedDescription, unlockedDescription, textEngine, tokens);

        double labelW = Math.Max(_lockedLabelLayout?.Width ?? 0.0, _unlockedLabelLayout?.Width ?? 0.0);
        double descW = Math.Max(_lockedDescLayout?.Width ?? 0.0, _unlockedDescLayout?.Width ?? 0.0);

        labelSlotHeight = Math.Ceiling(Math.Max(_lockedLabelLayout?.Height ?? 0.0, _unlockedLabelLayout?.Height ?? 0.0));
        descSlotHeight = Math.Ceiling(Math.Max(_lockedDescLayout?.Height ?? 0.0, _unlockedDescLayout?.Height ?? 0.0));

        bool hasDesc = descSlotHeight > 0;
        double descGap = hasDesc ? PadlockTogglePalette.DescriptionGap : 0.0;
        double totalHeight = labelSlotHeight + descGap + descSlotHeight;
        double totalWidth = Math.Ceiling(Math.Max(labelW, descW));
        return new Size((float)totalWidth, (float)totalHeight);
    }

    private void EnsureText(
        double lockW,
        double wrapWidth,
        string lockedLabel,
        string unlockedLabel,
        string lockedDescription,
        string unlockedDescription,
        TextEngine textEngine,
        ArcDesignTokens tokens)
    {
        wrapWidth = Math.Max(48.0, wrapWidth);
        if (ReferenceEquals(_cachedTextEngine, textEngine)
            && Math.Abs(lockW - _textLockW) < 0.05
            && Math.Abs(wrapWidth - _textWrapW) < 0.5
            && _cachedFg == tokens.Foreground
            && _cachedSecondaryFg == tokens.TextSecondary
            && string.Equals(_cachedLockedLabel, lockedLabel, StringComparison.Ordinal)
            && string.Equals(_cachedUnlockedLabel, unlockedLabel, StringComparison.Ordinal)
            && string.Equals(_cachedLockedDesc, lockedDescription, StringComparison.Ordinal)
            && string.Equals(_cachedUnlockedDesc, unlockedDescription, StringComparison.Ordinal))
        {
            return;
        }

        _cachedTextEngine = textEngine;
        _textLockW = lockW;
        _textWrapW = wrapWidth;
        _cachedFg = tokens.Foreground;
        _cachedSecondaryFg = tokens.TextSecondary;
        _cachedLockedLabel = lockedLabel;
        _cachedUnlockedLabel = unlockedLabel;
        _cachedLockedDesc = lockedDescription;
        _cachedUnlockedDesc = unlockedDescription;

        double scale = Math.Clamp(lockW / PadlockTogglePalette.DefaultSize, 0.78, 1.15);
        float labelFontSize = (float)Math.Round(PadlockTogglePalette.LabelFontSize * scale, 1);
        float descFontSize = (float)Math.Round(PadlockTogglePalette.DescriptionFontSize * scale, 1);

        var labelPara = new ParagraphStyle
        {
            TextAlign = TextAlign.Center,
            WhiteSpace = WhiteSpace.NoWrap,
            Ellipsis = "…",
            MaxLines = 1,
            LineHeight = LineHeight.Pixels(labelFontSize * 1.32f),
            TextStyle = new TextStyle
            {
                FontFamilies = s_fontFamilies,
                FontSize = labelFontSize,
                FontWeight = FontWeight.SemiBold,
                Color = tokens.Foreground,
                LetterSpacing = -0.015f * labelFontSize,
            },
        };

        var descPara = new ParagraphStyle
        {
            TextAlign = TextAlign.Center,
            WhiteSpace = WhiteSpace.Normal,
            MaxLines = 4,
            LineHeight = LineHeight.Pixels(descFontSize * 1.38f),
            TextStyle = new TextStyle
            {
                FontFamilies = s_fontFamilies,
                FontSize = descFontSize,
                FontWeight = FontWeight.Normal,
                Color = tokens.TextSecondary,
                LetterSpacing = -0.005f * descFontSize,
            },
        };

        _lockedLabelLayout = textEngine.CreateLayout(lockedLabel, labelPara, (float)wrapWidth);
        _unlockedLabelLayout = textEngine.CreateLayout(unlockedLabel, labelPara, (float)wrapWidth);
        _lockedDescLayout = lockedDescription.Length > 0
            ? textEngine.CreateLayout(lockedDescription, descPara, (float)wrapWidth)
            : null;
        _unlockedDescLayout = unlockedDescription.Length > 0
            ? textEngine.CreateLayout(unlockedDescription, descPara, (float)wrapWidth)
            : null;
    }

    private Bitmap? EnsureGrainBitmap()
    {
        if (_grainBitmap is not null && !_grainBitmap.IsDisposed)
        {
            return _grainBitmap;
        }
        var pixels = s_brushedGrainPixels.Value;
        var bmp = new Bitmap(new PixelSize(GrainSide, GrainSide), PixelFormat.Rgba8888);
        int rowStride = GrainSide * 4;
        for (int y = 0; y < GrainSide; y++)
        {
            pixels.AsSpan(y * rowStride, rowStride).CopyTo(bmp.GetRow(y));
        }
        bmp.Invalidate();
        _grainBitmap = bmp;
        return bmp;
    }

    private static VectorPath BuildKeyholePath(double w, out Rect bounds)
    {
        // Classic precision-milled keyhole silhouette around (0, 0), scaled by w.
        float boreR = (float)(0.092 * w);
        float boreCy = (float)(-0.056 * w);
        float slotTopX = (float)(0.044 * w);
        float joinY = boreCy + MathF.Sqrt((boreR * boreR) - (slotTopX * slotTopX));
        float slotBottomX = (float)(0.060 * w);
        float slotBottomY = (float)(0.172 * w);
        float cornerR = (float)(0.017 * w);

        var pb = new PathBuilder();
        pb.MoveTo(slotTopX, joinY);
        pb.LineTo(slotBottomX, slotBottomY - cornerR);
        pb.AddArc(
            new Point(slotBottomX - cornerR, slotBottomY - cornerR),
            cornerR,
            cornerR,
            0f,
            MathF.PI * 0.5f,
            connect: true);
        pb.LineTo(-(slotBottomX - cornerR), slotBottomY);
        pb.AddArc(
            new Point(-(slotBottomX - cornerR), slotBottomY - cornerR),
            cornerR,
            cornerR,
            MathF.PI * 0.5f,
            MathF.PI * 0.5f,
            connect: true);
        pb.LineTo(-slotTopX, joinY);

        float startAngle = MathF.Atan2(joinY - boreCy, -slotTopX);
        float endAngle = MathF.Atan2(joinY - boreCy, slotTopX);
        float sweep = (MathF.PI * 2f + endAngle) - startAngle;
        pb.AddArc(new Point(0f, boreCy), boreR, boreR, startAngle, sweep, connect: true);
        pb.Close();

        bounds = new Rect(-boreR, boreCy - boreR, boreR * 2f, slotBottomY - (boreCy - boreR));
        return pb.ToPath();
    }

    private static (double Cos, double Sin)[] BuildShackleArchUnit()
    {
        var table = new (double Cos, double Sin)[ShackleArchSteps];
        for (int i = 1; i <= ShackleArchSteps; i++)
        {
            double a = Math.PI * (1.0 - ((double)i / ShackleArchSteps));
            table[i - 1] = (Math.Cos(a), Math.Sin(a));
        }
        return table;
    }

    private static byte[] BuildBrushedGrainPixels()
    {
        const int side = GrainSide;
        var bytes = new byte[side * side * 4];
        var random = new Random(19);
        var rows = new double[side];
        for (int y = 0; y < side; y++)
        {
            rows[y] = random.NextDouble();
        }
        var knots = new double[side * 5];
        for (int i = 0; i < knots.Length; i++)
        {
            knots[i] = random.NextDouble();
        }
        for (int y = 0; y < side; y++)
        {
            int y2 = (y + 1) % side;
            double rowMix = 0.58 * ((rows[y] * 0.72) + (rows[y2] * 0.28));
            for (int x = 0; x < side; x++)
            {
                double fx = x / (double)side * 4.0;
                int k = (int)fx;
                double t = fx - k;
                t = t * t * (3.0 - (2.0 * t));
                double a = knots[(y * 5) + k];
                double b = knots[(y * 5) + ((k + 1) % 4)];
                double slow = a + ((b - a) * t);
                double v = rowMix + (0.42 * slow);
                double d = (v - 0.5) * 2.0;
                byte alpha = (byte)Math.Clamp(Math.Abs(d) * 78.0, 0.0, 255.0);
                byte c = d > 0 ? alpha : (byte)0;
                int offset = ((y * side) + x) * 4;
                bytes[offset] = c;
                bytes[offset + 1] = c;
                bytes[offset + 2] = c;
                bytes[offset + 3] = alpha;
            }
        }
        return bytes;
    }

    private static BoxShadow ScaleShadow(in BoxShadow s, float scale)
        => new(s.OffsetX * scale, s.OffsetY * scale, s.Blur * scale, s.Spread * scale, s.Color, s.Inset);

    private static LinearGradientBrush Linear(double angleDeg, Rect rect, params (float Offset, Color Color)[] stops)
    {
        double rad = angleDeg * Math.PI / 180.0;
        double dx = Math.Sin(rad);
        double dy = -Math.Cos(rad);
        double halfLen = (Math.Abs(rect.Width * dx) + Math.Abs(rect.Height * dy)) / 2.0;
        double cx = rect.X + (rect.Width / 2.0);
        double cy = rect.Y + (rect.Height / 2.0);
        var start = new Point((float)(cx - (dx * halfLen)), (float)(cy - (dy * halfLen)));
        var end = new Point((float)(cx + (dx * halfLen)), (float)(cy + (dy * halfLen)));
        return new LinearGradientBrush(start, end, BuildStops(stops));
    }

    private static RadialGradientBrush RadialEllipse(float cx, float cy, float rx, float ry, params (float Offset, Color Color)[] stops)
    {
        var transform = Matrix3x2.CreateScale(MathF.Max(0.5f, rx), MathF.Max(0.5f, ry))
                        * Matrix3x2.CreateTranslation(cx, cy);
        return new RadialGradientBrush(Point.Zero, 1f, BuildStops(stops), SpreadMode.Pad, transform);
    }

    private static RadialGradientBrush RadialInRect(
        Rect rect,
        double cxFrac,
        double cyFrac,
        double rxFrac,
        double ryFrac,
        params (float Offset, Color Color)[] stops)
    {
        float cx = rect.X + (float)(rect.Width * cxFrac);
        float cy = rect.Y + (float)(rect.Height * cyFrac);
        float rx = MathF.Max(0.5f, (float)(rect.Width * rxFrac));
        float ry = MathF.Max(0.5f, (float)(rect.Height * ryFrac));
        return RadialEllipse(cx, cy, rx, ry, stops);
    }

    private static GradientStop[] BuildStops((float Offset, Color Color)[] stops)
    {
        var list = new GradientStop[stops.Length];
        for (int i = 0; i < stops.Length; i++)
        {
            list[i] = new GradientStop(stops[i].Offset, stops[i].Color);
        }
        return list;
    }
}
