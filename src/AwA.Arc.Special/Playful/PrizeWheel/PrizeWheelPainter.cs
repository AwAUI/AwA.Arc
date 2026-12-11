using System;
using System.Collections.Generic;
using System.Numerics;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;

namespace AwA.Arc.Special;

/// <summary>
/// 1:1 vector renderer for <see cref="PrizeWheel"/> (direct port of official Arc <c>PrizeWheelFace</c>):
/// soft multi-layer wheel shadow, alternating/featured/custom slices, radial outward labels with ellipsis
/// and winner cross-fade, crisp dividers, metallic rim with stationary directional sheen, rim pegs with
/// specular dots, tapered capsule flapper pointer with pivot pin, and spring-scaled metallic hub with
/// clockwise charge arc ring. Caches slice paths, pointer path, brushes, and text layouts for zero-allocation frames.
/// </summary>
internal sealed class PrizeWheelPainter
{
    public const double Box = 400.0;
    public const double SliceRadius = 162.0;
    public const double RimRadius = 170.0;
    public const double HairlineRadius = 177.5;
    public const double ShadowRadius = 184.0;
    public const double HubRadius = 48.0;
    public const double LabelEnd = 148.0;
    public const double LabelSize = 14.0;
    public const double LabelRoom = 92.0;
    public const double DefaultRimWidth = 16.0;
    public const double DefaultPointerLength = 29.0;
    public const float HubFontSize = 15f;
    public const float HubCompactFontSize = 13f;

    private static readonly string[] s_bodyFonts = ["Geist", "Inter", "SF Pro Text", "Segoe UI", "system-ui", "sans-serif"];
    private static readonly Stroke s_dividerStroke = new(1f);
    private static readonly Stroke s_edgeStroke = new(1f);
    private static readonly Stroke s_hairlineStroke = new(1f);
    private static readonly Stroke s_pegStroke = new(0.8f);
    private static readonly Stroke s_pointerStroke = new(0.8f);
    private static readonly VectorPath s_sliceEdgeCircle = VectorPath.FromEllipse(CircleRect(200f, 200f, (float)SliceRadius));
    private static readonly VectorPath s_hairlineCircle = VectorPath.FromEllipse(CircleRect(200f, 200f, (float)HairlineRadius));
    private static readonly VectorPath s_pivotPinPath = VectorPath.FromEllipse(CircleRect((float)PrizeWheelModel.PivotX, (float)PrizeWheelModel.PivotY, 2.6f));

    private readonly record struct ShadowListKey(int CxKey, int CyKey, int RadiusKey, bool Dark, Color Accent);
    private readonly record struct InteriorListKey(int GeometryVersion, bool Dark, Color Accent, int Winner, bool Won);
    private readonly record struct PegsListKey(int GeometryVersion, bool Dark, Color Accent);
    private readonly record struct RimListKey(int RimWidthKey, bool Dark, Color Accent);
    private readonly record struct HubBodyListKey(int CxKey, int CyKey, int RadiusKey, bool Dark, Color Accent);

    private readonly List<VectorPath> _slices = new();
    private readonly List<TextLayout?> _labels = new();
    private readonly List<Color> _labelColors = new();
    private readonly List<Color> _fills = new();

    private TextEngine? _cachedEngine;
    private int _geometryVersion = -1;
    private bool _cachedDark;
    private Color _cachedAccent;
    private double _cachedRimWidth = -1;
    private double _cachedPointerLength = -1;

    private VectorPath? _rimAnnulusPath;
    private Paint? _rimPaint;
    private VectorPath? _pointerPath;

    private DisplayList? _wheelShadowList;
    private ShadowListKey _wheelShadowKey;
    private DisplayList? _interiorList;
    private InteriorListKey _interiorKey;
    private DisplayList? _pegsList;
    private PegsListKey _pegsKey;
    private DisplayList? _rimList;
    private RimListKey _rimKey;
    private DisplayList? _hubBodyList;
    private HubBodyListKey _hubBodyKey;

    private TextLayout? _hubLayout;
    private string? _hubText;
    private float _hubFontSize;
    private float _hubMaxWidth;

    public void InvalidateGeometry()
    {
        _geometryVersion = -1;
        _interiorList = null;
        _pegsList = null;
    }

    public void ReleaseCaches()
    {
        _wheelShadowList = null;
        _interiorList = null;
        _pegsList = null;
        _rimList = null;
        _hubBodyList = null;
    }

    public void Paint(
        DrawingContext dc,
        Size viewport,
        TextEngine engine,
        PrizeWheelModel model,
        IReadOnlyList<PrizeWheelSegment> segments,
        PrizeWheelPalette palette,
        int geometryVersion,
        double rimWidth,
        double pointerLength,
        int winnerIndex,
        double highlight,
        double charge,
        double hubScale,
        double hubLabelOpacity,
        string hubText,
        bool isClaimed)
    {
        float side = MathF.Min(viewport.Width, viewport.Height);
        if (side <= 1f || model.Count == 0)
        {
            return;
        }

        EnsureCaches(engine, model, segments, palette, geometryVersion, rimWidth, pointerLength);

        float unit = side / (float)Box;
        var center = new Point(viewport.Width * 0.5f, viewport.Height * 0.5f);
        bool isDark = palette.RimColor.R < 0.5f;

        // 1. Multi-layer soft wheel shadow (cached DPI-independent DisplayList)
        float outerRimRadius = (float)(RimRadius + Math.Max(2.0, rimWidth) * 0.5);
        float shadowR = outerRimRadius * unit;
        dc.DrawDisplayList(EnsureWheelShadowList(center, shadowR, palette, isDark));

        // 2. Wheel body in the 400-unit drawing box
        dc.Save();
        var boxMatrix = Matrix3x2.CreateScale(unit, unit)
            * Matrix3x2.CreateTranslation(center.X - 200f * unit, center.Y - 200f * unit);
        dc.Transform(boxMatrix);

        float rotRad = (float)Radians(model.Rotation);

        // 2a. Rotating wheel interior: cached DisplayList when settled/spinning, live cross-fade only during 360ms highlight
        dc.Save();
        dc.Transform(Matrix3x2.CreateRotation(rotRad, new Vector2(200f, 200f)));
        bool canCacheInterior = winnerIndex < 0 || highlight <= 0.001 || highlight >= 0.999;
        if (canCacheInterior)
        {
            bool won = winnerIndex >= 0 && highlight >= 0.999;
            int bakedWinner = won ? winnerIndex : -1;
            dc.DrawDisplayList(EnsureInteriorList(model, palette, geometryVersion, isDark, bakedWinner, won));
        }
        else
        {
            DrawWheelInterior(dc, model, palette, winnerIndex, highlight);
        }
        dc.Restore();

        // 2b. Stationary brushed metallic rim with fixed diagonal sheen + inner/outer hairlines (cached DisplayList)
        dc.DrawDisplayList(EnsureRimList(palette, rimWidth, isDark));

        // 2c. Rotating metallic rim pegs with specular highlights (cached DisplayList, zero per-frame VectorPath allocs)
        dc.Save();
        dc.Transform(Matrix3x2.CreateRotation(rotRad, new Vector2(200f, 200f)));
        dc.DrawDisplayList(EnsurePegsList(model, palette, geometryVersion, isDark));
        dc.Restore();

        // 2d. Spring-deflected tapered capsule pointer + metallic pivot pin
        DrawPointer(dc, palette, model.Flap);

        dc.Restore();

        // 3. Center metallic hub button, charge ring, and label (in pixel coordinates)
        DrawHub(dc, engine, side, center, unit, palette, isDark, charge, hubScale, hubLabelOpacity, hubText, isClaimed);
    }

    private DisplayList EnsureWheelShadowList(Point center, float shadowR, PrizeWheelPalette palette, bool isDark)
    {
        var key = new ShadowListKey(
            (int)MathF.Round(center.X * 4f),
            (int)MathF.Round(center.Y * 4f),
            (int)MathF.Round(shadowR * 4f),
            isDark,
            palette.Accent);
        if (_wheelShadowList is not null && _wheelShadowKey == key)
        {
            return _wheelShadowList;
        }
        using var rec = new DrawingContext(256);
        var shadowShape = new RoundRect(CircleRect(center.X, center.Y, shadowR), shadowR);
        for (int i = 0; i < palette.WheelShadows.Length; i++)
        {
            rec.DrawBoxShadow(shadowShape, palette.WheelShadows[i]);
        }
        _wheelShadowList = rec.Finish();
        _wheelShadowKey = key;
        return _wheelShadowList;
    }

    private DisplayList EnsureInteriorList(
        PrizeWheelModel model,
        PrizeWheelPalette palette,
        int geometryVersion,
        bool isDark,
        int bakedWinner,
        bool bakedWon)
    {
        var key = new InteriorListKey(geometryVersion, isDark, palette.Accent, bakedWinner, bakedWon);
        if (_interiorList is not null && _interiorKey == key)
        {
            return _interiorList;
        }
        using var rec = new DrawingContext(2048);
        DrawWheelInterior(rec, model, palette, bakedWinner, bakedWon ? 1.0 : 0.0);
        _interiorList = rec.Finish();
        _interiorKey = key;
        return _interiorList;
    }

    private DisplayList EnsureRimList(PrizeWheelPalette palette, double rimWidth, bool isDark)
    {
        var key = new RimListKey((int)Math.Round(rimWidth * 100.0), isDark, palette.Accent);
        if (_rimList is not null && _rimKey == key)
        {
            return _rimList;
        }
        using var rec = new DrawingContext(256);
        rec.StrokePath(s_sliceEdgeCircle, palette.Edge, s_edgeStroke);
        if (_rimPaint is { } rimPaint && _rimAnnulusPath is not null)
        {
            rec.FillPath(_rimAnnulusPath, rimPaint);
        }
        rec.StrokePath(s_hairlineCircle, palette.OuterHairline, s_hairlineStroke);
        _rimList = rec.Finish();
        _rimKey = key;
        return _rimList;
    }

    private DisplayList EnsurePegsList(PrizeWheelModel model, PrizeWheelPalette palette, int geometryVersion, bool isDark)
    {
        var key = new PegsListKey(geometryVersion, isDark, palette.Accent);
        if (_pegsList is not null && _pegsKey == key)
        {
            return _pegsList;
        }
        using var rec = new DrawingContext(512);
        DrawPegs(rec, model, palette);
        _pegsList = rec.Finish();
        _pegsKey = key;
        return _pegsList;
    }

    private DisplayList EnsureHubBodyList(Point center, float radius, PrizeWheelPalette palette, bool isDark)
    {
        var key = new HubBodyListKey(
            (int)MathF.Round(center.X * 4f),
            (int)MathF.Round(center.Y * 4f),
            (int)MathF.Round(radius * 4f),
            isDark,
            palette.Accent);
        if (_hubBodyList is not null && _hubBodyKey == key)
        {
            return _hubBodyList;
        }
        using var rec = new DrawingContext(512);
        var hubRect = CircleRect(center.X, center.Y, radius);
        var hubRoundRect = new RoundRect(hubRect, radius);

        for (int i = 0; i < palette.HubOuterShadows.Length; i++)
        {
            rec.DrawBoxShadow(hubRoundRect, palette.HubOuterShadows[i]);
        }

        // Brushed metallic hub gradient fill (top-left to bottom-right).
        // BlendMode.Src on opaque stops gives exact anti-aliased SrcOver coverage while avoiding
        // AwAUI.Render Vector128Kernels.SrcOver inverted coverage mask bug.
        var hubBrush = new LinearGradientBrush(
            new Point(hubRect.Left, hubRect.Top),
            new Point(hubRect.Right, hubRect.Bottom),
            [
                new GradientStop(0.00f, palette.HubTop),
                new GradientStop(0.55f, palette.HubMiddle),
                new GradientStop(1.00f, palette.HubBottom),
            ]);
        rec.FillEllipse(hubRect, new Paint(hubBrush, BlendMode.Src));

        for (int i = 0; i < palette.HubInsetShadows.Length; i++)
        {
            rec.DrawBoxShadow(hubRoundRect, palette.HubInsetShadows[i]);
        }

        _hubBodyList = rec.Finish();
        _hubBodyKey = key;
        return _hubBodyList;
    }

    private void DrawWheelInterior(
        DrawingContext dc,
        PrizeWheelModel model,
        PrizeWheelPalette palette,
        int winnerIndex,
        double highlight)
    {
        int count = Math.Min(_slices.Count, model.Count);

        // Slices + winning slice accent cross-fade
        for (int i = 0; i < count; i++)
        {
            var slice = _slices[i];
            if (!slice.IsEmpty)
            {
                dc.FillPath(slice, _fills[i]);
                if (i == winnerIndex && highlight > 0.001)
                {
                    Color lit = Oklch.WithAlpha(palette.Accent, palette.Accent.A * highlight);
                    dc.FillPath(slice, lit);
                }
            }
        }

        // Divider spokes between slices
        if (count > 1)
        {
            var centre = new Point(200f, 200f);
            for (int i = 0; i < count; i++)
            {
                double a = Radians(model.Start(i));
                var edge = new Point(
                    200f + (float)(Math.Sin(a) * SliceRadius),
                    200f - (float)(Math.Cos(a) * SliceRadius));
                dc.DrawLine(centre, edge, palette.Divider, s_dividerStroke);
            }
        }

        // Radial slice labels extending outward from hub toward rim
        double dim = winnerIndex >= 0 ? 1.0 - 0.5 * highlight : 1.0;
        for (int i = 0; i < count && i < _labels.Count; i++)
        {
            var label = _labels[i];
            if (label is null)
            {
                continue;
            }
            double middle = model.Start(i) + model.Sweep(i) * 0.5;
            dc.Save();
            dc.Transform(Matrix3x2.CreateRotation((float)Radians(middle - 90.0), new Vector2(200f, 200f)));

            var origin = new Point(200f + (float)LabelEnd - label.Width, 200f - label.Height * 0.5f);
            Color baseColor = _labelColors[i];

            if (i == winnerIndex && highlight > 0.001)
            {
                if (highlight < 0.999)
                {
                    Color fadeOut = Oklch.WithAlpha(baseColor, baseColor.A * (1.0 - highlight));
                    label.Paint(dc, origin, new Paint(fadeOut));
                }
                Color fadeIn = Oklch.WithAlpha(palette.AccentForeground, palette.AccentForeground.A * highlight);
                label.Paint(dc, origin, new Paint(fadeIn));
            }
            else if (dim < 0.999)
            {
                Color dimmed = Oklch.WithAlpha(baseColor, baseColor.A * dim);
                label.Paint(dc, origin, new Paint(dimmed));
            }
            else
            {
                label.Paint(dc, origin, new Paint(baseColor));
            }

            dc.Restore();
        }
    }

    private static void DrawPegs(DrawingContext dc, PrizeWheelModel model, PrizeWheelPalette palette)
    {
        int count = model.Count;
        for (int i = 0; i < count; i++)
        {
            double a = Radians(model.Start(i));
            float px = 200f + (float)(Math.Sin(a) * RimRadius);
            float py = 200f - (float)(Math.Cos(a) * RimRadius);
            var pegPath = VectorPath.FromEllipse(CircleRect(px, py, (float)PrizeWheelModel.PegRadius));
            dc.FillPath(pegPath, palette.PegFill);
            dc.StrokePath(pegPath, palette.PegStroke, s_pegStroke);
            dc.FillCircle(new Point(px - 0.9f, py - 0.9f), 1.2f, palette.PegHighlight);
        }
    }

    private void DrawPointer(DrawingContext dc, PrizeWheelPalette palette, double flap)
    {
        if (_pointerPath is null)
        {
            return;
        }
        var pivot = new Point((float)PrizeWheelModel.PivotX, (float)PrizeWheelModel.PivotY);

        dc.Save();
        var bend = Matrix3x2.CreateRotation((float)Radians(flap))
            * Matrix3x2.CreateTranslation(pivot.X, pivot.Y);
        dc.Transform(bend);
        dc.FillPath(_pointerPath, palette.Accent);
        dc.StrokePath(_pointerPath, palette.PointerStroke, s_pointerStroke);
        dc.Restore();

        // Metallic pivot pin on top of the pointer head (cached static path)
        dc.FillPath(s_pivotPinPath, palette.PegFill);
        dc.StrokePath(s_pivotPinPath, palette.PegStroke, s_pegStroke);
    }

    private void DrawHub(
        DrawingContext dc,
        TextEngine engine,
        float side,
        Point center,
        float unit,
        PrizeWheelPalette palette,
        bool isDark,
        double charge,
        double hubScale,
        double hubLabelOpacity,
        string hubText,
        bool isClaimed)
    {
        float radius = (float)HubRadius * unit;
        float scale = (float)hubScale;

        bool hasScale = MathF.Abs(scale - 1f) > 0.0005f;
        if (hasScale)
        {
            dc.Save();
            dc.Transform(Matrix3x2.CreateScale(scale, scale, new Vector2(center.X, center.Y)));
        }

        // Cached hub body DisplayList (outer elevation shadows + metallic gradient fill + inner bevel shadows)
        dc.DrawDisplayList(EnsureHubBodyList(center, radius, palette, isDark));

        // Clockwise accent charge arc ring while holding the hub
        if (charge > 0.001)
        {
            float ringRadius = radius * 0.92f;
            float ringThickness = MathF.Max(2f, radius * 0.08f);
            float sweepRad = (float)(Math.Clamp(charge, 0.0, 1.0) * Math.PI * 2.0);
            var pb = new PathBuilder();
            pb.AddArc(center, ringRadius, ringRadius, -MathF.PI * 0.5f, sweepRad, connect: false);
            dc.StrokePath(pb.ToPath(), palette.Accent, new Stroke(ringThickness, StrokeCap.Round));
        }

        // Hub label ("Spin" / "Claimed" / custom)
        if (!string.IsNullOrEmpty(hubText))
        {
            float fontSize = side >= 420f ? HubFontSize : HubCompactFontSize;
            float maxWidth = MathF.Max(16f, radius * 1.7f);
            EnsureHubLabel(engine, hubText, fontSize, maxWidth);
            if (_hubLayout is { } layout)
            {
                Color baseFg = isClaimed ? palette.MutedColor : palette.HubForeground;
                Color fg = hubLabelOpacity < 0.995
                    ? Oklch.WithAlpha(baseFg, baseFg.A * Math.Clamp(hubLabelOpacity, 0.0, 1.0))
                    : baseFg;
                var origin = new Point(center.X - layout.Width * 0.5f, center.Y - layout.Height * 0.5f);
                layout.Paint(dc, origin, new Paint(fg));
            }
        }

        if (hasScale)
        {
            dc.Restore();
        }
    }

    private void EnsureCaches(
        TextEngine engine,
        PrizeWheelModel model,
        IReadOnlyList<PrizeWheelSegment> segments,
        PrizeWheelPalette palette,
        int geometryVersion,
        double rimWidth,
        double pointerLength)
    {
        bool paletteChanged = _cachedDark != (palette.RimColor.R < 0.5f) || _cachedAccent != palette.Accent;
        bool geomChanged = _geometryVersion != geometryVersion || !ReferenceEquals(_cachedEngine, engine) || paletteChanged;
        bool rimChanged = Math.Abs(_cachedRimWidth - rimWidth) > 0.01 || paletteChanged || _rimPaint is null;
        bool ptrChanged = Math.Abs(_cachedPointerLength - pointerLength) > 0.01 || _pointerPath is null;

        if (geomChanged)
        {
            _cachedEngine = engine;
            _geometryVersion = geometryVersion;
            _cachedDark = palette.RimColor.R < 0.5f;
            _cachedAccent = palette.Accent;
            RebuildSlicesAndLabels(engine, model, segments, palette);
        }

        if (rimChanged)
        {
            _cachedRimWidth = rimWidth;
            float rw = (float)Math.Max(2.0, rimWidth);
            float outer = (float)RimRadius + rw * 0.5f;
            float inner = MathF.Max(1f, (float)RimRadius - rw * 0.5f);
            var pb = new PathBuilder { FillRule = FillRule.EvenOdd };
            pb.AddCircle(new Point(200f, 200f), outer);
            pb.AddCircle(new Point(200f, 200f), inner);
            _rimAnnulusPath = pb.ToPath();

            float left = 200f - outer;
            float span = outer * 2f;
            // Pre-composite the directional sheen over the opaque rim color and paint with BlendMode.Src
            // for smooth, artifact-free metallic specular falloff.
            Color sheenStart = CompositeOver(palette.RimColor, palette.RimSheenStart);
            Color sheenEnd = CompositeOver(palette.RimColor, palette.RimSheenEnd);
            _rimPaint = new Paint(new LinearGradientBrush(
                new Point(left + span * 0.15f, left),
                new Point(left + span * 0.85f, left + span),
                [
                    new GradientStop(0.00f, sheenStart),
                    new GradientStop(0.45f, palette.RimColor),
                    new GradientStop(1.00f, sheenEnd),
                ]), BlendMode.Src);
        }

        if (ptrChanged)
        {
            _cachedPointerLength = pointerLength;
            double scale = Math.Max(8.0, pointerLength) / DefaultPointerLength;
            _pointerPath = BuildPointerPath(scale);
        }
    }

    private void RebuildSlicesAndLabels(
        TextEngine engine,
        PrizeWheelModel model,
        IReadOnlyList<PrizeWheelSegment> segments,
        PrizeWheelPalette palette)
    {
        _slices.Clear();
        _labels.Clear();
        _labelColors.Clear();
        _fills.Clear();

        var labelStyle = new TextStyle
        {
            FontFamilies = s_bodyFonts,
            FontSize = (float)LabelSize,
            FontWeight = FontWeight.Medium,
            LetterSpacing = -0.14f,
            Color = Color.Black,
        };
        var paraStyle = new ParagraphStyle
        {
            TextStyle = labelStyle,
            MaxLines = 1,
            WhiteSpace = WhiteSpace.NoWrap,
            Ellipsis = "…",
        };

        int count = Math.Min(model.Count, segments.Count);
        for (int i = 0; i < count; i++)
        {
            var seg = segments[i];
            _slices.Add(BuildSlicePath(model.Start(i), model.Sweep(i)));

            Color fill = seg.Color ?? (seg.IsFeatured
                ? palette.FeaturedFill
                : (i % 2 == 0 ? palette.SliceFill : palette.SliceAlternate));
            _fills.Add(fill);

            Color fg = seg.Foreground ?? (seg.IsFeatured && !seg.Color.HasValue
                ? palette.FeaturedLabel
                : palette.LabelColor);
            _labelColors.Add(fg);

            // Drop label when slice chord at mid-radius is too narrow for a readable line of text
            double room = Radians(model.Sweep(i)) * (HubRadius + LabelEnd) * 0.5;
            if (string.IsNullOrEmpty(seg.Label) || room < LabelSize * 1.25)
            {
                _labels.Add(null);
            }
            else
            {
                _labels.Add(engine.CreateLayout(seg.Label, paraStyle, (float)LabelRoom));
            }
        }
    }

    private void EnsureHubLabel(TextEngine engine, string text, float fontSize, float maxWidth)
    {
        if (_hubLayout is not null
            && ReferenceEquals(_cachedEngine, engine)
            && string.Equals(_hubText, text, StringComparison.Ordinal)
            && MathF.Abs(_hubFontSize - fontSize) < 0.05f
            && MathF.Abs(_hubMaxWidth - maxWidth) < 0.5f)
        {
            return;
        }
        _hubText = text;
        _hubFontSize = fontSize;
        _hubMaxWidth = maxWidth;
        var style = new TextStyle
        {
            FontFamilies = s_bodyFonts,
            FontSize = fontSize,
            FontWeight = FontWeight.Medium,
            LetterSpacing = -fontSize * 0.01f,
            Color = Color.Black,
        };
        var para = new ParagraphStyle
        {
            TextStyle = style,
            MaxLines = 1,
            WhiteSpace = WhiteSpace.NoWrap,
            Ellipsis = "…",
        };
        _hubLayout = engine.CreateLayout(text, para, maxWidth);
    }

    private static VectorPath BuildSlicePath(double startDeg, double sweepDeg)
    {
        if (sweepDeg <= 0.0)
        {
            return new PathBuilder().ToPath();
        }
        if (sweepDeg >= 359.999)
        {
            return VectorPath.FromEllipse(CircleRect(200f, 200f, (float)SliceRadius));
        }
        var pb = new PathBuilder();
        pb.MoveTo(200f, 200f);
        float startRad = (float)Radians(startDeg - 90.0);
        float sweepRad = (float)Radians(sweepDeg);
        pb.AddArc(new Point(200f, 200f), (float)SliceRadius, (float)SliceRadius, startRad, sweepRad, connect: true);
        pb.Close();
        return pb.ToPath();
    }

    /// <summary>
    /// Tapered capsule pointer hanging from pivot (0, 0): round head of radius <c>r1</c> tapering
    /// smoothly along tangents to round tip of radius <c>r2</c> at <c>(0, h)</c>.
    /// </summary>
    private static VectorPath BuildPointerPath(double scale)
    {
        float r1 = (float)(PrizeWheelModel.HeadRadius * scale);
        float r2 = (float)(PrizeWheelModel.TipRadius * scale);
        float h = (float)(PrizeWheelModel.TipLength * scale);
        float b = (r1 - r2) / h;
        float a = MathF.Sqrt(MathF.Max(0f, 1f - b * b));
        float phi = MathF.Atan2(b, a);

        var pb = new PathBuilder();
        pb.MoveTo(r1 * a, r1 * b);
        pb.LineTo(r2 * a, h + r2 * b);
        pb.AddArc(new Point(0f, h), r2, r2, phi, MathF.PI - 2f * phi, connect: true);
        pb.LineTo(-r1 * a, r1 * b);
        pb.AddArc(new Point(0f, 0f), r1, r1, MathF.PI - phi, MathF.PI + 2f * phi, connect: true);
        pb.Close();
        return pb.ToPath();
    }

    private static Color CompositeOver(Color bottom, Color top)
    {
        float a = Math.Clamp(top.A, 0f, 1f);
        float inv = 1f - a;
        return new Color(
            top.R * a + bottom.R * inv,
            top.G * a + bottom.G * inv,
            top.B * a + bottom.B * inv,
            1f);
    }

    private static Rect CircleRect(float cx, float cy, float r)
        => new(cx - r, cy - r, r * 2f, r * 2f);

    private static double Radians(double degrees) => degrees * Math.PI / 180.0;
}
