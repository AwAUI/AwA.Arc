using System;
using System.Collections.Generic;
using System.Numerics;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;
using static AwA.Arc.Special.ArmingSwitchPaint;

namespace AwA.Arc.Special;

/// <summary>
/// Full 3D perspective stage renderer for <see cref="ArmingSwitch"/>, ported 1:1 from <c>ArmingSwitchStage.Render.cs</c>
/// and <c>ArmingSwitchStage.Look.cs</c>. All planes render in crisp stage-pixel coordinates through
/// <see cref="DrawingContext.PushPerspectiveLayer"/> so Retina DPI stays tack-sharp and steady-state animation allocates
/// zero brushes, strokes, or text layouts.
/// </summary>
internal sealed class ArmingSwitchRenderer
{
    private static readonly string[] s_bodyFonts = ["Geist", "Inter", "SF Pro Text", "Segoe UI", "system-ui", "sans-serif"];

    private const double LampCx = 0.73;
    private const double LampCy = 0.30;
    private const double PivotX = 0.32;
    private const double PivotY = 0.34;
    private const double PivotZ = 0.016;
    private const double RingRadius = 0.1288;

    private static readonly double[] s_shadowAngles = [0, 1.7, 5.6, 10.1, 16.2, 23.5, 32, 41.2, 51.2, 61.6, 72.3, 83.2, 94, 96];
    private static readonly double[] s_shadowScaleY = [1.015, 1.0236, 1.0398, 1.0527, 1.0596, 1.0522, 1.0223, 0.9639, 0.8732, 0.7508, 0.5985, 0.4231, 0.2326, 0.1967];
    private static readonly double[] s_shadowX = [0.0288, 0.0299, 0.0323, 0.0350, 0.0384, 0.0422, 0.0460, 0.0493, 0.0519, 0.0534, 0.0536, 0.0524, 0.0498, 0.0492];
    private static readonly double[] s_shadowY = [0.1620, 0.1596, 0.1541, 0.1476, 0.1388, 0.1281, 0.1160, 0.1033, 0.0907, 0.0791, 0.0691, 0.0614, 0.0565, 0.0559];
    private static readonly double[] s_shadowOpacity = [0.806, 0.789, 0.752, 0.710, 0.657, 0.599, 0.541, 0.489, 0.449, 0.426, 0.423, 0.441, 0.481, 0.490];
    private static readonly double[] s_glareY = [-0.1568, -0.1504, -0.1360, -0.1191, -0.0965, -0.0690, -0.0374, -0.0028, 0.0344, 0.0731, 0.1132, 0.1537, 0.1942, 0.2016];
    private static readonly double[] s_glareOpacity = [0.42, 0.531, 0.721, 0.771, 0.844, 0.959, 0.999, 0.923, 0.72, 0.43, 0.42, 0.42, 0.42, 0.42];
    private static readonly double[] s_earX = [0.166, 0.448];

    private static readonly Color s_ribLight = Color.FromRgba(255, 255, 255, 56);

    // Static unit geometries
    private static readonly VectorPath s_unitHexagon = BuildHexagon();
    private static readonly VectorPath[] s_unitNutFaces = BuildNutFaces();
    private static readonly VectorPath s_unitFacetsA = BuildFacets(0);
    private static readonly VectorPath s_unitFacetsB = BuildFacets(1);

    // Cache keys
    private bool _cachedDark;
    private Color _cachedAccent;
    private Color _cachedCoverSource;
    private float _cachedW = -1f;
    private TextEngine? _cachedTextEngine;
    private string _cachedArm = "";
    private string _cachedSafe = "";
    private string _cachedReady = "";
    private string _cachedHold = "";

    // Cached palette & pixel-scaled brushes/strokes/paths
    private ArmingSwitchPalette _pal;
    private Brush _plateFill = null!, _plateSheen = null!, _plateChamfer = null!;
    private Brush _glow = null!, _streak = null!, _streakFaint = null!;
    private Brush _base = null!, _baseSheen = null!, _earLeft = null!, _earRight = null!, _barrel = null!;
    private Brush _screwWell = null!, _screwHead = null!, _screwSocket = null!, _screwSpec = null!;
    private Brush _ledLit = null!, _ledBloom = null!;
    private Brush _bezel = null!, _bezelGroove = null!, _lensFill = null!, _lensShade = null!, _gloss = null!, _facetMask = null!;
    private Brush _glintBand = null!;
    private Brush _washer = null!, _washerGroove = null!, _bushing = null!, _bushingHole = null!;
    private Brush _shaft = null!, _band = null!, _ball = null!, _ballShade = null!, _ballSpec = null!;
    private Brush _lid = null!, _lidSheen = null!, _wallTop = null!, _wallSide = null!, _wallBottom = null!, _wallBottomSheen = null!;
    private Brush _tab = null!, _glare = null!;
    private readonly Brush[] _lit = new Brush[3];
    private readonly Brush[] _bloom = new Brush[3];
    private readonly Brush[] _spill = new Brush[3];
    private readonly Color[] _lampColours = new Color[3];
    private readonly Color[] _nutColours = new Color[6];

    private Color _engrave, _engraveHi, _engraveLo, _tick, _ledOff, _barrelShadow, _facetA, _facetB, _headFill;
    private Color _cover, _rib, _coverShadow, _plateEdgeCol, _bevelHiCol, _bevelLoCol, _baseHiCol, _baseRingCol;
    private Color _bezelRingCol, _fineRingLightCol, _fineRingDarkCol, _lensRingCol, _lensRingLightCol, _lensRingDarkCol;
    private Color _ringTrackCol, _ringTrackHiCol, _leverShadowCol, _leverShadowSoftCol;
    private Color _lidRingCol, _lidHiCol, _lidLoCol, _tabRingCol, _contactCol, _fillAccentCol;

    private Stroke _plateEdgeStroke = null!, _bevelStroke = null!, _baseHiStroke = null!, _baseRingStroke = null!;
    private Stroke _bezelRingStroke = null!, _fineRingStroke = null!, _lensRingStroke = null!, _lensCheckerStroke = null!;
    private Stroke _ringTrackStroke = null!, _ringTrackHiStroke = null!, _ringFillStroke = null!, _headRingStroke = null!;
    private Stroke _leverShadowStroke = null!, _leverShadowSoftStroke = null!;
    private Stroke _lidRingStroke = null!, _lidHiStroke = null!, _lidLoStroke = null!, _tabRingStroke = null!, _contactStroke = null!;
    private Stroke _burst2Stroke = null!, _burst3Stroke = null!;

    private BoxShadow _plateShadowMain, _plateShadowTight;
    private VectorPath _shaftPath = null!;
    private VectorPath _spinArcPath = null!;
    private VectorPath? _cachedHoldArc;
    private double _cachedHoldArcVal = -1.0;

    // Cached text layouts
    private TextLayout? _armLayout, _safeLayout, _readyLayout, _holdLayout;

    // Scratch array for 5 depth-sorted cover faces
    private readonly (ArmingVec O, ArmingVec U, ArmingVec V, int Kind, double Depth)[] _faces =
        new (ArmingVec, ArmingVec, ArmingVec, int, double)[5];

    public void Render(
        DrawingContext dc,
        TextEngine textEngine,
        ArmingSwitchView view,
        ArmingSwitchMotion motion,
        ArmingSwitchStatus status,
        bool isDark,
        Color accentColor,
        Color coverSourceColor,
        string armLabel,
        string safeLabel,
        string readyLabel,
        string holdLabel,
        bool fullMotion)
    {
        float w = (float)view.Scale;
        if (w <= 1f) return;

        EnsureLook(isDark, accentColor, coverSourceColor, w);
        EnsureText(textEngine, w, armLabel, safeLabel, readyLabel, holdLabel);

        DrawPlate(dc, view, motion, status, w, fullMotion);
        DrawAssembly(dc, view, motion, w);
        DrawHingeBarrel(dc, view, w);
        DrawCover(dc, view, motion, w);
    }

    private void EnsureLook(bool isDark, Color accentColor, Color coverSourceColor, float w)
    {
        if (_cachedW > 0f
            && MathF.Abs(_cachedW - w) < 0.05f
            && _cachedDark == isDark
            && _cachedAccent == accentColor
            && _cachedCoverSource == coverSourceColor)
        {
            return;
        }

        _cachedDark = isDark;
        _cachedAccent = accentColor;
        _cachedCoverSource = coverSourceColor;
        _cachedW = w;
        _cachedHoldArc = null;
        _cachedHoldArcVal = -1.0;

        _pal = ArmingSwitchPalette.For(isDark);
        float ph = (float)ArmingSwitchView.PlateHeight * w;
        var plateRect = new Rect(0f, 0f, w, ph);
        var transparent = Color.Transparent;

        // Plate brushes
        _plateFill = Linear(100, plateRect,
            (0.0, _pal.PlateMid), (0.2, _pal.PlateLight), (0.46, _pal.PlateMid),
            (0.68, _pal.PlateLight), (0.86, _pal.PlateMid), (1.0, _pal.PlateDark));
        _plateSheen = Linear(180, plateRect,
            (0.0, Color.FromRgba(255, 255, 255, 41)), (0.3, transparent),
            (0.72, transparent), (1.0, Color.FromRgba(0, 0, 0, 15)));
        _plateChamfer = Linear(162, plateRect,
            (0.0, _pal.ChamferLight), (0.34, transparent), (0.66, transparent), (1.0, _pal.ChamferShadow));

        _plateEdgeCol = _pal.PlateEdge;
        _bevelHiCol = _pal.BevelHighlight;
        _bevelLoCol = _pal.BevelShadow;
        _plateEdgeStroke = new Stroke(MathF.Max(0.75f, 0.0023f * w));
        _bevelStroke = new Stroke(MathF.Max(0.75f, 0.0025f * w));

        _plateShadowMain = new BoxShadow(0f, 0.026f * w, 0.044f * w, -0.018f * w, _pal.PlateDrop);
        _plateShadowTight = new BoxShadow(0f, 0.005f * w, 0.010f * w, -0.003f * w, _pal.PlateDrop);

        var glowRect = new Rect(-0.12f * w, -0.1488f * w, 1.24f * w, 0.5332f * w);
        _glow = Radial(glowRect, 0.22, 0.08, 0.58 * 0.72, 0.56 * 0.72, (0.0, _pal.Glow), (1.0, A(_pal.Glow, 0.0)));
        var streakRect = new Rect(0.16f * w, -0.0744f * w, 0.36f * w, 0.7688f * w);
        _streak = Radial(streakRect, 0.5, 0.42, 0.5 * 0.72, 0.62 * 0.72, (0.0, _pal.Streak), (1.0, A(_pal.Streak, 0.0)));
        var streakFaintRect = new Rect(0.62f * w, -0.0744f * w, 0.18f * w, 0.7688f * w);
        _streakFaint = Radial(streakFaintRect, 0.5, 0.5, 0.5 * 0.7, 0.7 * 0.7, (0.0, A(_pal.Streak, 0.55)), (1.0, A(_pal.Streak, 0.0)));

        // Base, hinge ears, barrel
        var baseRect = new Rect(0.165f * w, 0.085f * w, 0.31f * w, 0.47f * w);
        _base = Linear(180, baseRect, (0.0, _pal.BaseTop), (1.0, _pal.BaseBottom));
        _baseSheen = Linear(100, baseRect,
            (0.0, Color.FromRgba(255, 255, 255, 15)), (0.4, transparent),
            (0.7, Color.FromRgba(255, 255, 255, 10)), (1.0, transparent));
        _baseHiCol = _pal.BaseHighlight;
        _baseRingCol = Color.FromRgba(0, 0, 0, 56);
        _baseHiStroke = new Stroke(MathF.Max(0.75f, 0.0022f * w));
        _baseRingStroke = new Stroke(MathF.Max(0.6f, 0.0015f * w));

        _earLeft = Linear(90, new Rect((float)s_earX[0] * w, 0.089f * w, 0.026f * w, 0.054f * w),
            (0.0, _pal.ChromeLow), (0.4, _pal.ChromeHigh), (0.7, _pal.ChromeMid), (1.0, _pal.ChromeLow));
        _earRight = Linear(90, new Rect((float)s_earX[1] * w, 0.089f * w, 0.026f * w, 0.054f * w),
            (0.0, _pal.ChromeLow), (0.4, _pal.ChromeHigh), (0.7, _pal.ChromeMid), (1.0, _pal.ChromeLow));
        _barrel = Linear(180, new Rect(0.172f * w, 0.099f * w, 0.296f * w, 0.021f * w),
            (0.0, _pal.ChromeLow), (0.34, _pal.ChromeHigh), (0.58, _pal.ChromeMid), (1.0, _pal.ChromeEdge));
        _barrelShadow = Color.FromRgba(0, 0, 0, 64);

        // Engraving & screws (screw brushes defined in local origin-centered coordinates!)
        _engrave = _pal.Engrave;
        _engraveHi = _pal.EngraveHighlight;
        _engraveLo = _pal.EngraveShadow;
        _tick = A(_pal.Engrave, 0.72);

        float srWell = 0.022f * w;
        _screwWell = RadialCircle(Point.Zero, srWell * 1.44f,
            (0.0, Color.FromRgba(0, 0, 0, 77)), (0.58 / 0.72, Color.FromRgba(0, 0, 0, 77)),
            (0.7 / 0.72, Color.FromRgba(0, 0, 0, 20)), (1.0, transparent));
        float srHead = 0.0175f * w;
        _screwHead = Radial(new Rect(-srHead, -srHead, srHead * 2f, srHead * 2f), 0.38, 0.30, 0.9, 0.9,
            (0.0, _pal.ScrewLight), (0.78, _pal.ScrewDark), (1.0, _pal.ScrewDark));
        _screwSocket = Linear(180, new Rect(-1f, -1f, 2f, 2f),
            (0.0, Oklch.ToColor(0.12, 0, 0)), (1.0, Oklch.ToColor(0.34, 0, 0)));
        _screwSpec = Radial(new Rect(-0.0075f * w, -0.0057f * w, 0.015f * w, 0.0114f * w), 0.5, 0.5, 0.5, 0.5,
            (0.0, Color.FromRgba(255, 255, 255, 217)), (0.7, transparent), (1.0, transparent));

        // Ready LED
        _ledOff = _pal.LedOff;
        float ledR = 0.009f * w;
        float ledBloomR = 0.026f * w;
        var ledPt = new Point(0.673f * w, 0.094f * w);
        _ledLit = Radial(new Rect(ledPt.X - ledR, ledPt.Y - ledR, ledR * 2f, ledR * 2f), 0.4, 0.35, 0.75, 0.75,
            (0.0, Lighten(_pal.LampGreen, 0.6)), (0.62, _pal.LampGreen), (1.0, _pal.LampGreen));
        _ledBloom = RadialCircle(ledPt, ledBloomR,
            (0.0, A(_pal.LampGreen, 0.62)), (0.25, A(_pal.LampGreen, 0.32)), (1.0, A(_pal.LampGreen, 0.0)));

        // Lamp
        var lampCenter = new Point((float)LampCx * w, (float)LampCy * w);
        float bezelR = 0.10f * w;
        _bezel = Conic(lampCenter, 210.0,
            (0.0, _pal.ChromeHigh), (0.16, _pal.ChromeMid), (0.36, _pal.ChromeLow),
            (0.54, _pal.ChromeMid), (0.70, _pal.ChromeHigh), (0.86, _pal.ChromeMid), (1.0, _pal.ChromeHigh));
        _bezelGroove = RadialCircle(lampCenter, bezelR * 1.4142f,
            (0.0, transparent), (0.66, transparent), (0.69, Color.FromRgba(0, 0, 0, 82)), (0.72, transparent), (1.0, transparent));
        _bezelRingCol = Color.FromRgba(0, 0, 0, 51);
        _bezelRingStroke = new Stroke(MathF.Max(0.6f, 0.0018f * w));
        _fineRingLightCol = Color.FromRgba(255, 255, 255, 26);
        _fineRingDarkCol = Color.FromRgba(0, 0, 0, 15);
        _fineRingStroke = new Stroke(MathF.Max(0.45f, 0.001f * w));

        // Lens brushes defined at base radius 0.07w around LampCentre (scaled cleanly by _lens when pressed)
        float lensR = 0.07f * w;
        var lensRect = new Rect(lampCenter.X - lensR, lampCenter.Y - lensR, lensR * 2f, lensR * 2f);
        _lensFill = Radial(lensRect, 0.5, 0.4, 0.594, 0.594, (0.0, _pal.LensLight), (1.0, _pal.LensDark));
        _lensShade = Linear(180, lensRect, (0.0, Color.FromRgba(0, 0, 0, 110)), (0.16, transparent), (1.0, transparent));
        _lensRingCol = Color.FromRgba(0, 0, 0, 82);
        _lensRingStroke = new Stroke(MathF.Max(0.8f, 0.0032f * w));
        _lensRingLightCol = Color.FromRgba(255, 255, 255, 23);
        _lensRingDarkCol = Color.FromRgba(0, 0, 0, 18);
        _lensCheckerStroke = new Stroke(MathF.Max(0.5f, 0.009f * w));
        _facetA = Color.FromRgba(255, 255, 255, 33);
        _facetB = Color.FromRgba(0, 0, 0, 31);
        _facetMask = RadialCircle(lampCenter, lensR, (0.0, Color.Black), (0.55, Color.Black), (1.0, transparent));
        var glossRect = new Rect(0f, 0f, 0.0728f * w, 0.0476f * w);
        _gloss = Radial(glossRect, 0.5, 0.4, 0.6, 0.6, (0.0, Color.FromRgba(255, 255, 255, 184)), (1.0, transparent));

        _ringTrackCol = _pal.RingTrack;
        _ringTrackHiCol = _pal.RingTrackHighlight;
        _ringTrackStroke = new Stroke(MathF.Max(1.0f, 0.00672f * w));
        _ringTrackHiStroke = new Stroke(MathF.Max(0.6f, 0.0028f * w));
        _ringFillStroke = new Stroke(MathF.Max(1.2f, 0.00896f * w), StrokeCap.Round);
        _headRingStroke = new Stroke(MathF.Max(0.8f, 0.0045f * w));
        _headFill = Oklch.ToColor(0.24, 0, 0);
        _fillAccentCol = accentColor;
        _burst2Stroke = new Stroke(2f);
        _burst3Stroke = new Stroke(3f);

        _lampColours[0] = _pal.LampAmber;
        _lampColours[1] = _pal.LampGreen;
        _lampColours[2] = _pal.LampRed;
        for (int i = 0; i < 3; i++)
        {
            Color c = _lampColours[i];
            _lit[i] = Radial(lensRect, 0.5, 0.44, 0.7433, 0.7433,
                (0.0, Lighten(c, 0.72)), (0.13, Lighten(c, 0.72)), (0.46, c), (1.0, Shade(c, 0.7)));
            // Bloom defined at unit/base radius 0.18w around LampCentre (scaled dynamically)
            _bloom[i] = RadialCircle(lampCenter, 0.18f * w * 1.4142f,
                (0.0, A(c, 0.62)), (0.17, A(c, 0.62)), (0.30, A(c, 0.24)), (0.62, A(c, 0.0)), (1.0, A(c, 0.0)));
            _spill[i] = RadialCircle(lampCenter, 0.287f * w,
                (0.0, A(c, 0.46)), (0.472, A(c, 0.16)), (1.0, A(c, 0.0)));
        }

        _glintBand = Linear(104, new Rect(0f, -0.062f * w, 0.34f * w, 0.744f * w),
            (0.0, transparent), (0.22, transparent), (0.48, Color.FromRgba(255, 255, 255, 128)),
            (0.56, Color.FromRgba(255, 255, 255, 36)), (0.76, transparent), (1.0, transparent));

        // Toggle assembly (washer, nut, bushing, shaft, ball)
        var pivotPt = new Point((float)PivotX * w, (float)PivotY * w);
        float washerR = 0.056f * w;
        _washer = Conic(pivotPt, 200.0,
            (0.0, Oklch.ToColor(0.36, 0, 0)), (0.25, Oklch.ToColor(0.2, 0, 0)),
            (0.5, Oklch.ToColor(0.31, 0, 0)), (0.75, Oklch.ToColor(0.17, 0, 0)), (1.0, Oklch.ToColor(0.36, 0, 0)));
        _washerGroove = RadialCircle(pivotPt, washerR * 1.4142f,
            (0.0, transparent), (0.40, transparent), (0.43, Color.FromRgba(0, 0, 0, 102)), (0.47, transparent), (1.0, transparent));

        _nutColours[0] = _pal.ChromeHigh;
        _nutColours[1] = _pal.ChromeMid;
        _nutColours[2] = _pal.ChromeLow;
        _nutColours[3] = _pal.ChromeEdge;
        _nutColours[4] = _pal.ChromeMid;
        _nutColours[5] = _pal.ChromeHigh;

        float bushR = 0.028f * w;
        _bushing = RadialCircle(pivotPt, bushR, (0.0, _pal.ChromeMid), (0.5, _pal.ChromeHigh), (0.75, _pal.ChromeLow), (1.0, _pal.ChromeMid));
        _bushingHole = RadialCircle(pivotPt, bushR * 1.4142f,
            (0.0, Oklch.ToColor(0.1, 0, 0)), (0.30, Oklch.ToColor(0.1, 0, 0)),
            (0.34, _pal.ChromeLow), (0.37, A(_pal.ChromeLow, 0.0)), (1.0, A(_pal.ChromeLow, 0.0)));

        _shaft = Linear(90, new Rect(0f, 0f, 0.04f * w, 0.135f * w),
            (0.0, _pal.ChromeEdge), (0.12, _pal.ChromeLow), (0.26, _pal.ChromeMid), (0.38, _pal.ChromeHigh),
            (0.52, _pal.ChromeMid), (0.74, _pal.ChromeLow), (0.90, _pal.ChromeMid), (1.0, _pal.ChromeEdge));
        _band = Linear(180, new Rect(0f, -0.0675f * w, 0.04f * w, 0.27f * w),
            (0.0, transparent), (0.30, transparent), (0.42, Color.FromRgba(0, 0, 0, 77)),
            (0.49, Color.FromRgba(255, 255, 255, 158)), (0.56, Color.FromRgba(255, 255, 255, 26)),
            (0.66, transparent), (1.0, transparent));

        // Ball brushes defined around (0,0) with base radius 0.026w
        float ballR = 0.026f * w;
        var ballRect = new Rect(-ballR, -ballR, ballR * 2f, ballR * 2f);
        _ball = Radial(ballRect, 0.36, 0.30, 0.83, 0.83,
            (0.0, _pal.ChromeHigh), (0.09, _pal.ChromeHigh), (0.36, _pal.ChromeMid), (0.70, _pal.ChromeLow), (1.0, _pal.ChromeEdge));
        _ballShade = Linear(180, ballRect,
            (0.0, Color.FromRgba(255, 255, 255, 70)), (0.12, transparent), (0.8, transparent), (1.0, Color.FromRgba(0, 0, 0, 82)));
        float specRx = ballR * 0.36f;
        float specRy = ballR * 0.30f;
        float specCx = (-ballR) + (0.318f * ballR * 2f);
        float specCy = (-ballR) + (0.28f * ballR * 2f);
        _ballSpec = Radial(new Rect(specCx - specRx, specCy - specRy, specRx * 2f, specRy * 2f), 0.5, 0.5, 0.5, 0.5,
            (0.0, Color.FromRgba(255, 255, 255, 242)), (0.7, transparent), (1.0, transparent));

        _leverShadowCol = Color.FromRgba(0, 0, 0, 107);
        _leverShadowSoftCol = Color.FromRgba(0, 0, 0, 46);
        _leverShadowStroke = new Stroke(MathF.Max(1.0f, 0.026f * w), StrokeCap.Round);
        _leverShadowSoftStroke = new Stroke(MathF.Max(1.5f, 0.04f * w), StrokeCap.Round);

        // Translucent 3D cover derived in OKLCH lightness band
        var (l, ch, hue) = Oklch.FromColor(coverSourceColor);
        _cover = Oklch.ToColor(Math.Clamp(l, _pal.CoverLightnessMin, _pal.CoverLightnessMax), ch, hue);
        double wallAlpha = _pal.CoverWallOpacity;
        Color deep = Shade(_cover, 0.9167);
        Color light = Shade(_cover, 1.05);

        var lidRect = new Rect(0f, 0f, 0.26f * w, 0.40f * w);
        _lid = Linear(180, lidRect, (0.0, A(_cover, 0.40)), (0.58, A(_cover, 0.50)), (1.0, A(_cover, 0.64)));
        _lidSheen = Linear(180, lidRect, (0.0, Color.FromRgba(255, 255, 255, 36)), (0.22, transparent), (1.0, transparent));
        _lidRingCol = A(light, 0.88);
        _lidHiCol = Color.FromRgba(255, 255, 255, 102);
        _lidLoCol = A(Shade(_cover, 0.75), 0.8);
        _lidRingStroke = new Stroke(MathF.Max(0.75f, 0.002f * w));
        _lidHiStroke = new Stroke(MathF.Max(0.9f, 0.0035f * w));
        _lidLoStroke = new Stroke(MathF.Max(1.0f, 0.005f * w));

        var wallHRect = new Rect(0f, 0f, 0.26f * w, 0.16f * w);
        var wallSRect = new Rect(0f, 0f, 0.16f * w, 0.40f * w);
        _wallTop = Linear(180, wallHRect, (0.0, A(deep, 0.96)), (1.0, A(_cover, wallAlpha)));
        _wallSide = Linear(90, wallSRect, (0.0, A(deep, 0.96)), (1.0, A(_cover, wallAlpha)));
        _wallBottom = Linear(180, wallHRect, (0.0, A(_cover, wallAlpha)), (1.0, A(deep, 0.96)));
        _wallBottomSheen = Linear(180, wallHRect, (0.0, Color.FromRgba(255, 255, 255, 66)), (0.18, transparent), (1.0, transparent));

        _tab = Linear(180, new Rect(0.07f * w, 0.395f * w, 0.12f * w, 0.03f * w), (0.0, A(_cover, 0.68)), (1.0, A(_cover, 0.56)));
        _tabRingCol = A(light, 0.88);
        _tabRingStroke = new Stroke(MathF.Max(0.6f, 0.0018f * w));
        _rib = A(Shade(_cover, 0.7778), 0.9);
        _glare = Linear(166, new Rect(-0.078f * w, 0f, 0.416f * w, 0.28f * w),
            (0.0, transparent), (0.18, transparent), (0.44, Color.FromRgba(255, 255, 255, 128)),
            (0.54, Color.FromRgba(255, 255, 255, 31)), (0.74, transparent), (1.0, transparent));
        _coverShadow = Shade(_cover, 0.595);
        _contactCol = Color.FromRgba(0, 0, 0, 115);
        _contactStroke = new Stroke(MathF.Max(0.75f, 0.0022f * w));

        _shaftPath = BuildShaft(w);
        _spinArcPath = BuildSpinArc(w);
    }

    private void EnsureText(TextEngine engine, float w, string armLabel, string safeLabel, string readyLabel, string holdLabel)
    {
        if (ReferenceEquals(_cachedTextEngine, engine)
            && _armLayout is not null
            && string.Equals(_cachedArm, armLabel, StringComparison.Ordinal)
            && string.Equals(_cachedSafe, safeLabel, StringComparison.Ordinal)
            && string.Equals(_cachedReady, readyLabel, StringComparison.Ordinal)
            && string.Equals(_cachedHold, holdLabel, StringComparison.Ordinal)
            && MathF.Abs(_cachedW - w) < 0.05f)
        {
            return;
        }

        _cachedTextEngine = engine;
        _cachedArm = armLabel;
        _cachedSafe = safeLabel;
        _cachedReady = readyLabel;
        _cachedHold = holdLabel;

        float min = (float)ArmingSwitchPalette.EngraveMinFontSize;
        float mainSize = MathF.Max(min, 0.029f * w);
        float smallSize = MathF.Max(min, 0.024f * w);

        _armLayout = CreateEngravedLayout(engine, armLabel, mainSize, 0.11f * w);
        _safeLayout = CreateEngravedLayout(engine, safeLabel, mainSize, 0.11f * w);
        _readyLayout = CreateEngravedLayout(engine, readyLabel, smallSize, 0.22f * w);
        _holdLayout = CreateEngravedLayout(engine, holdLabel, mainSize, 0.38f * w);
    }

    private static TextLayout CreateEngravedLayout(TextEngine engine, string text, float fontSize, float maxWidth)
    {
        var style = new TextStyle
        {
            FontFamilies = s_bodyFonts,
            FontSize = fontSize,
            FontWeight = FontWeight.Medium,
            Color = Color.White,
        };
        return engine.CreateLayout(
            text ?? string.Empty,
            new ParagraphStyle { TextStyle = style, MaxLines = 1, Ellipsis = ParagraphStyle.HorizontalEllipsis },
            MathF.Max(16f, maxWidth));
    }

    // --- Plate ---

    private void DrawPlate(DrawingContext dc, ArmingSwitchView view, ArmingSwitchMotion motion, ArmingSwitchStatus status, float w, bool fullMotion)
    {
        float ph = (float)ArmingSwitchView.PlateHeight * w;
        var plateRect = new Rect(0f, 0f, w, ph);
        var plateRound = new RoundRect(plateRect, 0.034f * w);
        var layerBounds = new Rect(-0.07f * w, -0.04f * w, 1.14f * w, ph + (0.12f * w));

        var plateMatrix = view.PlaneMatrix4x4(0.0);
        dc.PushPerspectiveLayer(in plateMatrix, new LayerOptions(1f, BlendMode.SrcOver, layerBounds), backfaceHidden: false);
        try
        {
            dc.DrawBoxShadow(plateRound, _plateShadowMain);
            dc.DrawBoxShadow(plateRound, _plateShadowTight);
            dc.FillRoundRect(plateRound, _plateFill);

            dc.Save();
            dc.ClipRoundRect(plateRound);

            dc.FillRect(plateRect, _plateSheen);
            dc.FillRect(plateRect, _plateChamfer);

            // Brushed aluminium horizontal-streak grain tile
            var noise = GetBrushedNoiseTile();
            float brushOp = (float)_pal.BrushOpacity;
            for (float ny = 0f; ny < ph; ny += noise.Height)
            {
                for (float nx = 0f; nx < w; nx += noise.Width)
                {
                    dc.DrawImage(noise, new Rect(nx, ny, noise.Width, noise.Height), ImageSampling.Linear, brushOp);
                }
            }

            // Drifting brushed streaks & room glow
            var (dx, dy) = motion.Drift(fullMotion);
            dc.Save();
            dc.Translate((float)(dx * w), (float)(dy * w));
            dc.FillRect(new Rect(0.16f * w, -0.0744f * w, 0.36f * w, 0.7688f * w), _streak);
            dc.FillRect(new Rect(0.62f * w, -0.0744f * w, 0.18f * w, 0.7688f * w), _streakFaint);
            dc.Restore();
            dc.FillRect(new Rect(-0.12f * w, -0.1488f * w, 1.24f * w, 0.5332f * w), _glow);

            DrawLightsSpill(dc, motion, w, fullMotion);
            DrawBase(dc, w);
            DrawCoverShadow(dc, motion, w);
            DrawLeverShadow(dc, motion, w);
            DrawEngraving(dc, motion, status, w, fullMotion);
            DrawScrews(dc, w);
            DrawLamp(dc, motion, w, fullMotion);
            DrawGlint(dc, motion, w);

            dc.Restore();

            // Plate bevel highlight, shadow, and 1px edge ring
            dc.DrawLine(new Point(0.03f * w, 0.00125f * w), new Point(0.97f * w, 0.00125f * w), _bevelHiCol, _bevelStroke);
            dc.DrawLine(new Point(0.03f * w, ph - (0.00125f * w)), new Point(0.97f * w, ph - (0.00125f * w)), _bevelLoCol, _bevelStroke);
            dc.StrokeRoundRect(plateRound, _plateEdgeCol, _plateEdgeStroke);
        }
        finally
        {
            dc.PopLayer();
        }
    }

    private void DrawBase(DrawingContext dc, float w)
    {
        var baseRect = new RoundRect(new Rect(0.165f * w, 0.085f * w, 0.31f * w, 0.47f * w), 0.03f * w);
        SoftRect(dc, new Rect(0.17f * w, 0.095f * w, 0.31f * w, 0.47f * w), 0.03f * w, 0.012f * w, Color.Black, 0.45f);
        dc.FillRoundRect(baseRect, _base);
        dc.StrokeRoundRect(baseRect, _baseRingCol, _baseRingStroke);
        dc.FillRoundRect(baseRect, _baseSheen);
        dc.DrawLine(new Point(0.19f * w, 0.0862f * w), new Point(0.45f * w, 0.0862f * w), _baseHiCol, _baseHiStroke);

        // Barrel shadow and two chrome hinge ears
        SoftRect(dc, new Rect(0.184f * w, 0.122f * w, 0.296f * w, 0.026f * w), 0.013f * w, 0.006f * w, _barrelShadow, 1f);
        for (int i = 0; i < s_earX.Length; i++)
        {
            float ex = (float)s_earX[i] * w;
            SoftRect(dc, new Rect(ex + (0.005f * w), 0.096f * w, 0.026f * w, 0.054f * w), 0.009f * w, 0.005f * w, Color.Black, 0.4f);
            dc.FillRoundRect(new RoundRect(new Rect(ex, 0.089f * w, 0.026f * w, 0.054f * w), 0.009f * w), i == 0 ? _earLeft : _earRight);
        }
    }

    private static void SoftRect(DrawingContext dc, Rect rect, float radius, float blur, Color color, float opacity)
    {
        const int layers = 4;
        float layerAlpha = (opacity / layers) * 1.15f;
        Color layerColor = A(color, layerAlpha);
        for (int i = 0; i < layers; i++)
        {
            float grow = (blur * (1f - ((i + 0.5f) / layers))) - (blur * 0.25f);
            var r = rect.Inflate(grow);
            if (r.Width <= 0f || r.Height <= 0f) continue;
            dc.FillRoundRect(new RoundRect(r, MathF.Max(0f, radius + grow)), layerColor);
        }
    }

    private static void SoftCircle(DrawingContext dc, Point c, float radius, float blur, float opacity)
    {
        const int layers = 4;
        Color layerColor = A(Color.Black, (opacity / layers) * 1.15f);
        for (int i = 0; i < layers; i++)
        {
            float r = radius + (blur * (1f - ((i + 0.5f) / layers))) - (blur * 0.25f);
            if (r <= 0f) continue;
            dc.FillCircle(c, r, layerColor);
        }
    }

    private void DrawCoverShadow(DrawingContext dc, ArmingSwitchMotion motion, float w)
    {
        double angle = Math.Clamp(motion.CoverAngle, 0.0, ArmingSwitchMotion.CoverOpenAngle);
        double sy = Interp(s_shadowAngles, s_shadowScaleY, angle);
        double tx = Interp(s_shadowAngles, s_shadowX, angle);
        double ty = Interp(s_shadowAngles, s_shadowY, angle);
        double op = Interp(s_shadowAngles, s_shadowOpacity, angle) * _pal.CoverShadowOpacity;
        SoftRect(dc, new Rect((float)(0.19 + tx) * w, (float)ty * w, 0.26f * w, (float)(0.4 * sy) * w),
            0.022f * w, 0.022f * w, _coverShadow, (float)op);

        double contact = Math.Clamp(1.0 - (motion.CoverAngle / 12.0), 0.0, 1.0);
        if (contact > 0.01)
        {
            dc.StrokeRoundRect(
                new RoundRect(new Rect(0.19f * w, 0.12f * w, 0.26f * w, 0.40f * w), 0.014f * w),
                A(_contactCol, contact),
                _contactStroke);
        }
    }

    private void DrawLeverShadow(DrawingContext dc, ArmingSwitchMotion motion, float w)
    {
        double r = motion.BatAngle * Math.PI / 180.0;
        double tipY = PivotY + (0.135 * Math.Sin(r));
        double tipZ = PivotZ + (0.135 * Math.Cos(r));
        var from = new Point((float)(PivotX + (0.19 * PivotZ)) * w, (float)(PivotY + (0.30 * PivotZ)) * w);
        var to = new Point((float)(PivotX + (0.19 * tipZ)) * w, (float)(tipY + (0.30 * tipZ)) * w);
        dc.DrawLine(from, to, _leverShadowSoftCol, _leverShadowSoftStroke);
        dc.DrawLine(from, to, _leverShadowCol, _leverShadowStroke);
    }

    private void DrawEngraving(DrawingContext dc, ArmingSwitchMotion motion, ArmingSwitchStatus status, float w, bool fullMotion)
    {
        // Ticks beside Arm/Safe labels
        dc.FillRoundRect(new RoundRect(new Rect(0.132f * w, (0.266f - 0.0017f) * w, 0.023f * w, 0.0034f * w), 0.002f * w), _tick);
        dc.FillRoundRect(new RoundRect(new Rect(0.132f * w, (0.414f - 0.0017f) * w, 0.023f * w, 0.0034f * w), 0.002f * w), _tick);

        // Ready heartbeat LED
        var led = new Point(0.673f * w, 0.094f * w);
        float ledR = 0.009f * w;
        dc.FillCircle(led, ledR, _ledOff);
        double beat = motion.Heartbeat(status, fullMotion);
        if (beat > 0.005)
        {
            float bloomR = 0.026f * w;
            var ledBounds = new Rect(led.X - bloomR, led.Y - bloomR, bloomR * 2f, bloomR * 2f);
            dc.PushLayer(new LayerOptions((float)beat, BlendMode.SrcOver, ledBounds));
            dc.FillCircle(led, bloomR, _ledBloom);
            dc.FillCircle(led, ledR, _ledLit);
            dc.PopLayer();
        }

        // 3-pass recessed engraved text
        if (_armLayout is not null)
        {
            DrawEngravedText(dc, _armLayout, (0.126f * w) - _armLayout.Width, 0.266f * w);
        }
        if (_safeLayout is not null)
        {
            DrawEngravedText(dc, _safeLayout, (0.126f * w) - _safeLayout.Width, 0.414f * w);
        }
        if (_readyLayout is not null)
        {
            DrawEngravedText(dc, _readyLayout, 0.694f * w, 0.094f * w);
        }
        if (_holdLayout is not null)
        {
            DrawEngravedText(dc, _holdLayout, (0.73f * w) - (_holdLayout.Width * 0.5f), 0.51f * w);
        }
    }

    private void DrawEngravedText(DrawingContext dc, TextLayout layout, float x, float centerY)
    {
        float y = centerY - (layout.Height * 0.5f);
        layout.Paint(dc, new Point(x, y + 0.6f), new Paint(_engraveLo));
        layout.Paint(dc, new Point(x, y - 0.5f), new Paint(_engraveHi));
        layout.Paint(dc, new Point(x, y), new Paint(_engrave));
    }

    private void DrawScrews(DrawingContext dc, float w)
    {
        DrawScrew(dc, new Point(0.05f * w, 0.05f * w), 14.0, w);
        DrawScrew(dc, new Point(0.95f * w, 0.05f * w), 71.0, w);
        DrawScrew(dc, new Point(0.05f * w, 0.57f * w), 43.0, w);
        DrawScrew(dc, new Point(0.95f * w, 0.57f * w), 104.0, w);
    }

    private void DrawScrew(DrawingContext dc, Point c, double turnDeg, float w)
    {
        dc.Save();
        dc.Translate(c.X, c.Y);
        dc.FillCircle(Point.Zero, 0.022f * w, _screwWell);
        dc.FillCircle(new Point(0f, 0.0018f * w), 0.0175f * w, Color.Black);
        dc.FillCircle(Point.Zero, 0.0175f * w, _screwHead);

        dc.Save();
        float sockScale = 0.008f * w;
        dc.Transform(Matrix3x2.CreateScale(sockScale, sockScale) * Matrix3x2.CreateRotation((float)(turnDeg * Math.PI / 180.0)));
        dc.FillPath(s_unitHexagon, _screwSocket);
        dc.Restore();

        dc.Save();
        dc.Translate(-0.0065f * w, -0.008f * w);
        dc.FillEllipse(new Rect(-0.0075f * w, -0.0057f * w, 0.015f * w, 0.0114f * w), _screwSpec);
        dc.Restore();

        dc.Restore();
    }

    // --- Lamp ---

    private void DrawLightsSpill(DrawingContext dc, ArmingSwitchMotion motion, float w, bool fullMotion)
    {
        if (motion.LampLevel <= 0.002) return;
        var (a, g, r) = motion.LightWeights();
        double breath = motion.Breath(fullMotion);
        var c = new Point((float)LampCx * w, (float)LampCy * w);
        float sr = 0.287f * w;
        var spillRect = new Rect(c.X - sr, c.Y - sr, sr * 2f, sr * 2f);
        Span<double> weights = [a, g, r];
        for (int i = 0; i < 3; i++)
        {
            double o = 0.75 * motion.LampLevel * weights[i] * breath;
            if (o > 0.002)
            {
                dc.PushLayer(new LayerOptions((float)Math.Min(1.0, o), BlendMode.SrcOver, spillRect));
                dc.FillCircle(c, sr, _spill[i]);
                dc.PopLayer();
            }
        }
    }

    private void DrawLamp(DrawingContext dc, ArmingSwitchMotion motion, float w, bool fullMotion)
    {
        var c = new Point((float)LampCx * w, (float)LampCy * w);
        float ringR = (float)RingRadius * w;

        // Hold ring track + highlight
        ArcSpecialParts.StrokeCircle(dc, c.X, c.Y, ringR, _ringTrackCol, _ringTrackStroke);
        ArcSpecialParts.StrokeCircle(dc, c.X, c.Y + (0.0012f * w), ringR, _ringTrackHiCol, _ringTrackHiStroke);

        // Hold ring fill, leading head, and running spinner
        Color fillCol = motion.DoneClock >= 0.0 ? _lampColours[1]
            : motion.FailClock >= 0.0 ? _lampColours[2]
            : _fillAccentCol;

        if (motion.FillOpacity > 0.002 && motion.HoldProgress > 0.0005)
        {
            var arc = GetHoldArc(motion.HoldProgress, w);
            dc.StrokePath(arc, A(fillCol, motion.FillOpacity), _ringFillStroke);
            if (motion.CompleteClock < 0.0 && motion.DoneClock < 0.0 && motion.FailClock < 0.0)
            {
                double headOp = Math.Clamp(motion.HoldProgress / 0.04, 0.0, 1.0) * Math.Clamp(motion.FillOpacity, 0.0, 1.0);
                if (headOp > 0.01)
                {
                    double ang = ((motion.HoldProgress * 360.0) - 90.0) * Math.PI / 180.0;
                    var hp = new Point(c.X + (float)(ringR * Math.Cos(ang)), c.Y + (float)(ringR * Math.Sin(ang)));
                    float hr = 0.00672f * w;
                    dc.FillCircle(hp, hr, A(_headFill, headOp));
                    ArcSpecialParts.StrokeCircle(dc, hp.X, hp.Y, hr, A(_fillAccentCol, headOp), _headRingStroke);
                }
            }
        }

        if (motion.SpinOpacity > 0.002)
        {
            dc.Save();
            dc.Transform(Matrix3x2.CreateRotation((float)(motion.SpinDegrees * Math.PI / 180.0)) * Matrix3x2.CreateTranslation(c.X, c.Y));
            dc.StrokePath(_spinArcPath, A(_lampColours[0], motion.SpinOpacity), _ringFillStroke);
            dc.Restore();
        }

        // Conic chrome bezel with drop shadow, 7 fine turned rings, and groove
        float bezelR = 0.10f * w;
        SoftCircle(dc, new Point(c.X + (0.005f * w), c.Y + (0.009f * w)), bezelR, 0.012f * w, 0.45f);
        dc.FillCircle(c, bezelR, _bezel);
        ArcSpecialParts.StrokeCircle(dc, c.X, c.Y, bezelR, _bezelRingCol, _bezelRingStroke);
        for (int i = 0; i < 7; i++)
        {
            float rr = (0.071f + (i * 0.0042f)) * w;
            ArcSpecialParts.StrokeCircle(dc, c.X, c.Y, rr, (i & 1) == 0 ? _fineRingLightCol : _fineRingDarkCol, _fineRingStroke);
        }
        dc.FillCircle(c, bezelR, _bezelGroove);

        // Jewel lens (scaled smoothly by motion.LensScale around LampCentre)
        float baseLr = 0.07f * w;
        float lensScale = (float)motion.LensScale;
        var baseLensRect = new Rect(c.X - baseLr, c.Y - baseLr, baseLr * 2f, baseLr * 2f);

        dc.Save();
        if (MathF.Abs(lensScale - 1f) > 0.0002f)
        {
            dc.Transform(Matrix3x2.CreateTranslation(-c.X, -c.Y)
                * Matrix3x2.CreateScale(lensScale, lensScale)
                * Matrix3x2.CreateTranslation(c.X, c.Y));
        }

        dc.Save();
        dc.ClipRoundRect(new RoundRect(baseLensRect, baseLr));

        // Base unlit lens + 3-color lit radial overlays
        dc.FillCircle(c, baseLr, _lensFill);
        var (la, lg, lrW) = motion.LightWeights();
        double breath = motion.Breath(fullMotion);
        Span<double> weights = [la, lg, lrW];
        for (int i = 0; i < 3; i++)
        {
            double o = motion.LampLevel * weights[i] * breath;
            if (o > 0.002)
            {
                dc.PushLayer(new LayerOptions((float)Math.Min(1.0, o), BlendMode.SrcOver, baseLensRect));
                dc.FillCircle(c, baseLr, _lit[i]);
                dc.PopLayer();
            }
        }

        // Radial-masked 24-wedge facets + alternating turned concentric rings (exact checker jewel look)
        dc.PushLayer(new LayerOptions(1f, BlendMode.SrcOver, baseLensRect));
        dc.Save();
        dc.Transform(Matrix3x2.CreateScale(baseLr, baseLr) * Matrix3x2.CreateTranslation(c.X, c.Y));
        dc.FillPath(s_unitFacetsA, _facetA);
        dc.FillPath(s_unitFacetsB, _facetB);
        dc.Restore();
        for (float rr = 0.0045f; rr < 0.075f; rr += 0.018f)
        {
            ArcSpecialParts.StrokeCircle(dc, c.X, c.Y, rr * w, _lensRingLightCol, _lensCheckerStroke);
            ArcSpecialParts.StrokeCircle(dc, c.X, c.Y, (rr + 0.009f) * w, _lensRingDarkCol, _lensCheckerStroke);
        }
        dc.FillCircle(c, baseLr, new Paint(_facetMask, BlendMode.DstIn));
        dc.PopLayer();

        // Top bezel shade & angled specular gloss
        dc.FillRect(baseLensRect, _lensShade);
        dc.Save();
        float gx = c.X - (0.07f * w) + (0.0196f * w) + (0.0364f * w);
        float gy = c.Y - (0.07f * w) + (0.0098f * w) + (0.0238f * w);
        dc.Transform(
            Matrix3x2.CreateTranslation(-0.0364f * w, -0.0238f * w)
            * Matrix3x2.CreateRotation((float)(-22.0 * Math.PI / 180.0))
            * Matrix3x2.CreateTranslation(gx, gy));
        dc.FillEllipse(new Rect(0f, 0f, 0.0728f * w, 0.0476f * w), _gloss);
        dc.Restore();

        dc.Restore(); // end lens clip
        ArcSpecialParts.StrokeCircle(dc, c.X, c.Y, baseLr, _lensRingCol, _lensRingStroke);
        dc.Restore(); // end lens scale

        // Blooms & burst rings
        DrawBlooms(dc, motion, w, fullMotion);
        DrawBurst(dc, motion.BurstAccentClock, 0.7, 0.9, _fillAccentCol, _burst2Stroke, w);
        DrawBurst(dc, motion.BurstGreenClock, 1.05, 0.84, _lampColours[1], _burst3Stroke, w);
        DrawBurst(dc, motion.BurstRedClock, 0.7, 0.9, _lampColours[2], _burst2Stroke, w);
    }

    private void DrawBlooms(DrawingContext dc, ArmingSwitchMotion motion, float w, bool fullMotion)
    {
        if (motion.LampLevel <= 0.002) return;
        var (a, g, r) = motion.LightWeights();
        double breath = motion.Breath(fullMotion);
        float scale = (float)((0.84 + (0.24 * motion.LampLevel)) * (1.0 + (0.1 * (motion.IsHolding ? motion.HoldProgress : 0.0))));
        var c = new Point((float)LampCx * w, (float)LampCy * w);
        float baseR = 0.18f * w;
        var baseBounds = new Rect(c.X - baseR, c.Y - baseR, baseR * 2f, baseR * 2f);
        Span<double> weights = [a, g, r];

        dc.Save();
        dc.Transform(Matrix3x2.CreateTranslation(-c.X, -c.Y) * Matrix3x2.CreateScale(scale, scale) * Matrix3x2.CreateTranslation(c.X, c.Y));
        for (int i = 0; i < 3; i++)
        {
            double o = 0.95 * motion.LampLevel * weights[i] * breath;
            if (o > 0.002)
            {
                dc.PushLayer(new LayerOptions((float)Math.Min(1.0, o), BlendMode.SrcOver, baseBounds));
                dc.FillCircle(c, baseR, _bloom[i]);
                dc.PopLayer();
            }
        }
        dc.Restore();
    }

    private static void DrawBurst(DrawingContext dc, double clock, double grow, double startOpacity, Color color, Stroke stroke, float w)
    {
        if (clock < 0.0) return;
        double u = Math.Clamp(clock / 0.78, 0.0, 1.0);
        double scale = 1.0 + (grow * (1.0 - Math.Pow(1.0 - u, 2.6)));
        double opacity = startOpacity * Math.Pow(1.0 - u, 1.3);
        if (opacity <= 0.002) return;
        float r = (float)(0.14 * scale * w);
        ArcSpecialParts.StrokeCircle(dc, (float)LampCx * w, (float)LampCy * w, r, A(color, opacity), stroke);
    }

    private void DrawGlint(DrawingContext dc, ArmingSwitchMotion motion, float w)
    {
        if (motion.GlintClock < 0.0) return;
        double u = Math.Clamp(motion.GlintClock, 0.0, 1.0);
        double e = u < 0.5 ? 4.0 * u * u * u : 1.0 - (Math.Pow((-2.0 * u) + 2.0, 3.0) / 2.0);
        float x = (float)((-0.4 + (1.5 * e)) * w);
        float op = (float)(0.95 * Math.Sin(Math.PI * u));
        if (op <= 0.002f) return;

        var bandRect = new Rect(0f, -0.062f * w, 0.34f * w, 0.744f * w);
        dc.Save();
        dc.Translate(x, 0f);
        dc.PushLayer(new LayerOptions(op, BlendMode.SrcOver, bandRect));
        dc.FillRect(bandRect, _glintBand);
        dc.PopLayer();
        dc.Restore();
    }

    // --- Toggle Assembly ---

    private void DrawAssembly(DrawingContext dc, ArmingSwitchView view, ArmingSwitchMotion motion, float w)
    {
        var pivot = new Point((float)PivotX * w, (float)PivotY * w);

        // 1. Washer at z = 0.0025
        var washerMat = view.PlaneMatrix4x4(0.0025);
        var washerBounds = new Rect(pivot.X - (0.08f * w), pivot.Y - (0.08f * w), 0.16f * w, 0.16f * w);
        dc.PushPerspectiveLayer(in washerMat, new LayerOptions(1f, BlendMode.SrcOver, washerBounds), backfaceHidden: false);
        try
        {
            SoftCircle(dc, new Point(pivot.X + (0.003f * w), pivot.Y + (0.005f * w)), 0.056f * w, 0.008f * w, 0.45f);
            dc.FillCircle(pivot, 0.056f * w, _washer);
            dc.FillCircle(pivot, 0.056f * w, _washerGroove);
        }
        finally
        {
            dc.PopLayer();
        }

        // 2. Hex nut at z = 0.008
        var nutMat = view.PlaneMatrix4x4(0.008);
        var nutBounds = new Rect(pivot.X - (0.06f * w), pivot.Y - (0.06f * w), 0.12f * w, 0.12f * w);
        dc.PushPerspectiveLayer(in nutMat, new LayerOptions(1f, BlendMode.SrcOver, nutBounds), backfaceHidden: false);
        try
        {
            dc.Save();
            dc.Transform(Matrix3x2.CreateScale(0.046f * w, 0.040f * w) * Matrix3x2.CreateTranslation(pivot.X, pivot.Y));
            for (int i = 0; i < 6; i++)
            {
                dc.FillPath(s_unitNutFaces[i], _nutColours[i]);
            }
            dc.Restore();
        }
        finally
        {
            dc.PopLayer();
        }

        // 3. Bushing at z = 0.015
        var bushMat = view.PlaneMatrix4x4(0.015);
        var bushBounds = new Rect(pivot.X - (0.045f * w), pivot.Y - (0.045f * w), 0.09f * w, 0.09f * w);
        dc.PushPerspectiveLayer(in bushMat, new LayerOptions(1f, BlendMode.SrcOver, bushBounds), backfaceHidden: false);
        try
        {
            dc.FillCircle(new Point(pivot.X + (0.002f * w), pivot.Y + (0.0035f * w)), 0.028f * w, Color.Black);
            dc.FillCircle(pivot, 0.028f * w, _bushing);
            for (int i = 0; i < 5; i++)
            {
                float r = (0.012f + (i * 0.0032f)) * w;
                ArcSpecialParts.StrokeCircle(dc, pivot.X, pivot.Y, r, (i & 1) == 0 ? _fineRingLightCol : _fineRingDarkCol, _fineRingStroke);
            }
            dc.FillCircle(pivot, 0.028f * w, _bushingHole);
        }
        finally
        {
            dc.PopLayer();
        }

        // 4. Tapering chrome bat shaft in 3D
        double r0 = motion.BatAngle * Math.PI / 180.0;
        var dir = new ArmingVec(0.0, Math.Sin(r0), Math.Cos(r0));
        var origin = new ArmingVec(PivotX - 0.02, PivotY, PivotZ);
        var shaftMat = view.FaceMatrix4x4(origin, new ArmingVec(1.0, 0.0, 0.0), dir, 1.0 / w);
        var shaftBounds = new Rect(-0.005f * w, -0.005f * w, 0.05f * w, 0.145f * w);
        dc.PushPerspectiveLayer(in shaftMat, new LayerOptions(1f, BlendMode.SrcOver, shaftBounds), backfaceHidden: false);
        try
        {
            dc.FillPath(_shaftPath, _shaft);
            dc.Save();
            dc.ClipPath(_shaftPath);
            float slide = (float)(-0.0459 * (motion.BatAngle / ArmingSwitchMotion.BatThrow) * w);
            dc.Translate(0f, slide);
            dc.FillRect(new Rect(0f, -0.0675f * w, 0.04f * w, 0.27f * w), _band);
            dc.Restore();
        }
        finally
        {
            dc.PopLayer();
        }

        // 5. Chrome ball tip facing viewer in stage pixels
        var tip = new ArmingVec(PivotX, PivotY + (0.135 * dir.Y), PivotZ + (0.135 * dir.Z));
        var centre = view.Project(tip);
        float baseBallR = 0.026f * w;
        float persp = (float)view.PerspectiveAt(tip);
        dc.Save();
        dc.Transform(Matrix3x2.CreateScale(persp, persp) * Matrix3x2.CreateTranslation(centre.X, centre.Y));
        dc.FillCircle(Point.Zero, baseBallR, _ball);
        dc.FillCircle(Point.Zero, baseBallR, _ballShade);
        float specRx = baseBallR * 0.36f;
        float specRy = baseBallR * 0.30f;
        float specCx = (-baseBallR) + (0.318f * baseBallR * 2f);
        float specCy = (-baseBallR) + (0.28f * baseBallR * 2f);
        dc.FillEllipse(new Rect(specCx - specRx, specCy - specRy, specRx * 2f, specRy * 2f), _ballSpec);
        dc.Restore();
    }

    // --- Hinge Barrel ---

    private void DrawHingeBarrel(DrawingContext dc, ArmingSwitchView view, float w)
    {
        var mat = view.PlaneMatrix4x4(0.08);
        var bounds = new Rect(0.165f * w, 0.092f * w, 0.31f * w, 0.035f * w);
        dc.PushPerspectiveLayer(in mat, new LayerOptions(1f, BlendMode.SrcOver, bounds), backfaceHidden: false);
        try
        {
            dc.FillRoundRect(new RoundRect(new Rect(0.172f * w, 0.099f * w, 0.296f * w, 0.021f * w), 0.0105f * w), _barrel);
        }
        finally
        {
            dc.PopLayer();
        }
    }

    // --- 3D Translucent Hinged Cover (5 depth-sorted faces) ---

    private void DrawCover(DrawingContext dc, ArmingSwitchView view, ArmingSwitchMotion motion, float w)
    {
        double cov = motion.CoverAngle;
        _faces[0] = (ArmingSwitchView.CoverPoint(cov, 0, 0, 0.16), ArmingSwitchView.CoverAxis(cov, 1, 0, 0), ArmingSwitchView.CoverAxis(cov, 0, 1, 0), 0, 0);
        _faces[1] = (ArmingSwitchView.CoverPoint(cov, 0, 0, 0), ArmingSwitchView.CoverAxis(cov, 1, 0, 0), ArmingSwitchView.CoverAxis(cov, 0, 0, 1), 1, 0);
        _faces[2] = (ArmingSwitchView.CoverPoint(cov, 0, 0.4, 0.16), ArmingSwitchView.CoverAxis(cov, 1, 0, 0), ArmingSwitchView.CoverAxis(cov, 0, 0, -1), 2, 0);
        _faces[3] = (ArmingSwitchView.CoverPoint(cov, 0, 0, 0), ArmingSwitchView.CoverAxis(cov, 0, 0, 1), ArmingSwitchView.CoverAxis(cov, 0, 1, 0), 3, 0);
        _faces[4] = (ArmingSwitchView.CoverPoint(cov, 0.26, 0, 0.16), ArmingSwitchView.CoverAxis(cov, 0, 0, -1), ArmingSwitchView.CoverAxis(cov, 0, 1, 0), 4, 0);

        for (int i = 0; i < 5; i++)
        {
            var f = _faces[i];
            var (uLen, vLen) = FaceSize(f.Kind);
            var mid = f.O + (f.U * (uLen * 0.5)) + (f.V * (vLen * 0.5));
            _faces[i].Depth = view.DepthOf(mid);
        }

        // Insertion sort far to near
        for (int i = 1; i < 5; i++)
        {
            var item = _faces[i];
            int j = i - 1;
            while (j >= 0 && _faces[j].Depth > item.Depth)
            {
                _faces[j + 1] = _faces[j];
                j--;
            }
            _faces[j + 1] = item;
        }

        for (int i = 0; i < 5; i++)
        {
            var f = _faces[i];
            var (uLen, vLen) = FaceSize(f.Kind);
            var mat = view.FaceMatrix4x4(f.O, f.U, f.V, 1.0 / w);
            Rect bounds = f.Kind == 0
                ? new Rect(-0.008f * w, -0.008f * w, 0.276f * w, 0.445f * w)
                : new Rect(-0.004f * w, -0.004f * w, ((float)uLen + 0.008f) * w, ((float)vLen + 0.008f) * w);

            dc.PushPerspectiveLayer(in mat, new LayerOptions(1f, BlendMode.SrcOver, bounds), backfaceHidden: false);
            try
            {
                DrawCoverFace(dc, f.Kind, motion, w);
            }
            finally
            {
                dc.PopLayer();
            }
        }
    }

    private static (double U, double V) FaceSize(int kind) => kind switch
    {
        0 => (0.26, 0.40),
        1 or 2 => (0.26, 0.16),
        _ => (0.16, 0.40),
    };

    private void DrawCoverFace(DrawingContext dc, int kind, ArmingSwitchMotion motion, float w)
    {
        switch (kind)
        {
            case 0:
                DrawLid(dc, motion, w);
                break;
            case 1:
                dc.FillRect(new Rect(0f, 0f, 0.26f * w, 0.16f * w), _wallTop);
                break;
            case 2:
                dc.FillRect(new Rect(0f, 0f, 0.26f * w, 0.16f * w), _wallBottom);
                dc.FillRect(new Rect(0f, 0f, 0.26f * w, 0.16f * w), _wallBottomSheen);
                break;
            default:
                dc.FillRect(new Rect(0f, 0f, 0.16f * w, 0.40f * w), _wallSide);
                break;
        }
    }

    private void DrawLid(DrawingContext dc, ArmingSwitchMotion motion, float w)
    {
        var lidRect = new Rect(0f, 0f, 0.26f * w, 0.40f * w);
        var lid = new RoundRect(lidRect, 0.014f * w);

        // Finger tab under the lip (bottom corners rounded)
        float tr = 0.015f * w;
        var tab = new RoundRect(new Rect(0.07f * w, 0.395f * w, 0.12f * w, 0.03f * w), 0f, 0f, tr, tr);
        dc.FillRoundRect(tab, _tab);
        dc.StrokeRoundRect(tab, _tabRingCol, _tabRingStroke);

        // Lid base fill
        dc.FillRoundRect(lid, _lid);

        dc.Save();
        dc.ClipRoundRect(lid);
        dc.FillRect(lidRect, _lidSheen);

        // Five ribbed grip bars near the lip
        Color ribLight80 = A(s_ribLight, 0.8);
        Color rib80 = A(_rib, 0.8);
        for (int i = 0; i < 5; i++)
        {
            float y = (0.328f + (i * 0.009f)) * w;
            dc.FillRect(new Rect(0.0312f * w, y, 0.1976f * w, 0.0022f * w), ribLight80);
            dc.FillRect(new Rect(0.0312f * w, y + (0.0022f * w), 0.1976f * w, 0.0068f * w), rib80);
        }

        // Glare sweeping down the lid as it lifts
        double angle = Math.Clamp(motion.CoverAngle, 0.0, ArmingSwitchMotion.CoverOpenAngle);
        float gy = (float)(Interp(s_shadowAngles, s_glareY, angle) * w);
        float glareOp = (float)Interp(s_shadowAngles, s_glareOpacity, angle);
        var glareBase = new Rect(-0.078f * w, 0f, 0.416f * w, 0.28f * w);
        dc.Save();
        dc.Translate(0f, gy);
        dc.PushLayer(new LayerOptions(glareOp, BlendMode.SrcOver, glareBase));
        dc.FillRect(glareBase, _glare);
        dc.PopLayer();
        dc.Restore();

        // Top highlight & bottom shadow edge inside lid
        dc.DrawLine(new Point(0.01f * w, 0.0018f * w), new Point(0.25f * w, 0.0018f * w), _lidHiCol, _lidHiStroke);
        dc.DrawLine(new Point(0.01f * w, 0.3975f * w), new Point(0.25f * w, 0.3975f * w), _lidLoCol, _lidLoStroke);
        dc.Restore();

        // Lid perimeter stroke
        dc.StrokeRoundRect(new RoundRect(new Rect(0.001f * w, 0.001f * w, 0.258f * w, 0.398f * w), 0.013f * w), _lidRingCol, _lidRingStroke);
    }

    // --- Geometries & Interpolation ---

    private VectorPath GetHoldArc(double value, float w)
    {
        value = Math.Clamp(value, 0.0, 1.0);
        if (_cachedHoldArc is not null && Math.Abs(value - _cachedHoldArcVal) < 0.0005)
        {
            return _cachedHoldArc;
        }
        _cachedHoldArcVal = value;
        float cx = (float)LampCx * w;
        float cy = (float)LampCy * w;
        float r = (float)RingRadius * w;
        _cachedHoldArc = ArcSpecialParts.BuildArcPath(cx, cy, r, -Math.PI * 0.5, Math.PI * 2.0 * value, segments: 64);
        return _cachedHoldArc;
    }

    private static VectorPath BuildSpinArc(float w)
    {
        float r = (float)RingRadius * w;
        return ArcSpecialParts.BuildArcPath(0f, 0f, r, -Math.PI * 0.5, Math.PI * 2.0 * 0.22, segments: 24);
    }

    private static VectorPath BuildShaft(float w)
    {
        var pb = new PathBuilder();
        pb.MoveTo(0.0096f * w, 0f);
        pb.LineTo(0.0304f * w, 0f);
        pb.LineTo(0.04f * w, 0.1296f * w);
        pb.LineTo(0f, 0.1296f * w);
        pb.Close();
        return pb.ToPath();
    }

    private static VectorPath BuildHexagon()
    {
        var pb = new PathBuilder();
        pb.MoveTo(-0.5f, -0.86f);
        pb.LineTo(0.5f, -0.86f);
        pb.LineTo(1f, 0f);
        pb.LineTo(0.5f, 0.86f);
        pb.LineTo(-0.5f, 0.86f);
        pb.LineTo(-1f, 0f);
        pb.Close();
        return pb.ToPath();
    }

    private static VectorPath[] BuildNutFaces()
    {
        Point[] corners =
        [
            new(-0.5f, -1f), new(0.5f, -1f), new(1f, 0f),
            new(0.5f, 1f), new(-0.5f, 1f), new(-1f, 0f),
        ];
        var faces = new VectorPath[6];
        for (int i = 0; i < 6; i++)
        {
            var pb = new PathBuilder();
            pb.MoveTo(0f, 0f);
            pb.LineTo(corners[i].X, corners[i].Y);
            pb.LineTo(corners[(i + 1) % 6].X, corners[(i + 1) % 6].Y);
            pb.Close();
            faces[i] = pb.ToPath();
        }
        return faces;
    }

    private static VectorPath BuildFacets(int phase)
    {
        var pb = new PathBuilder();
        for (int i = phase; i < 24; i += 2)
        {
            double a0 = ((15 + (i * 15)) - 90) * Math.PI / 180.0;
            double a1 = ((15 + ((i + 1) * 15)) - 90) * Math.PI / 180.0;
            pb.MoveTo(0f, 0f);
            pb.LineTo((float)Math.Cos(a0), (float)Math.Sin(a0));
            const int arcSteps = 4;
            for (int s = 1; s <= arcSteps; s++)
            {
                double a = a0 + ((a1 - a0) * (s / (double)arcSteps));
                pb.LineTo((float)Math.Cos(a), (float)Math.Sin(a));
            }
            pb.Close();
        }
        return pb.ToPath();
    }

    private static double Interp(double[] xs, double[] ys, double x)
    {
        if (x <= xs[0]) return ys[0];
        for (int i = 1; i < xs.Length; i++)
        {
            if (x <= xs[i])
            {
                double t = (x - xs[i - 1]) / (xs[i] - xs[i - 1]);
                return ys[i - 1] + ((ys[i] - ys[i - 1]) * t);
            }
        }
        return ys[^1];
    }
}
