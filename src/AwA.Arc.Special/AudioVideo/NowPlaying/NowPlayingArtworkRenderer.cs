using System;
using System.Numerics;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Svg;

namespace AwA.Arc.Special;

/// <summary>
/// Lucide transport glyphs matching official Arc <c>NowPlayingGlyph</c> / <c>NowPlayingIcons</c> 1:1:
/// filled with <c>currentColor</c> and stroked at 1.75 with round caps and joins (24×24 viewBox),
/// except <see cref="ChevronDown"/> which is stroke-only.
/// </summary>
internal static class NowPlayingGlyphs
{
    private const string PlayPath =
        "M5 5a2 2 0 0 1 3.008-1.728l11.997 6.998a2 2 0 0 1 .003 3.458l-12 7A2 2 0 0 1 5 19z";

    private const string PausePath =
        "M15 3h3a1 1 0 0 1 1 1v16a1 1 0 0 1 -1 1h-3a1 1 0 0 1 -1 -1v-16a1 1 0 0 1 1 -1z " +
        "M6 3h3a1 1 0 0 1 1 1v16a1 1 0 0 1 -1 1h-3a1 1 0 0 1 -1 -1v-16a1 1 0 0 1 1 -1z";

    private const string SkipForwardPath =
        "M21 4v16 M6.029 4.285A2 2 0 0 0 3 6v12a2 2 0 0 0 3.029 1.715l9.997-5.998a2 2 0 0 0 .003-3.432z";

    private const string SkipBackPath =
        "M17.971 4.285A2 2 0 0 1 21 6v12a2 2 0 0 1-3.029 1.715l-9.997-5.998a2 2 0 0 1-.003-3.432z M3 20V4";

    private const string ChevronDownPath = "M6 9l6 6 6-6";

    public static readonly SvgDocument Play = Build(PlayPath, filled: true);
    public static readonly SvgDocument Pause = Build(PausePath, filled: true);
    public static readonly SvgDocument SkipForward = Build(SkipForwardPath, filled: true);
    public static readonly SvgDocument SkipBack = Build(SkipBackPath, filled: true);
    public static readonly SvgDocument ChevronDown = Build(ChevronDownPath, filled: false);

    private static SvgDocument Build(string d, bool filled)
    {
        string fill = filled ? "currentColor" : "none";
        return SvgDocument.Parse(
            $"<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"24\" height=\"24\" viewBox=\"0 0 24 24\" " +
            $"fill=\"{fill}\" stroke=\"currentColor\" stroke-width=\"1.75\" stroke-linecap=\"round\" stroke-linejoin=\"round\">" +
            $"<path d=\"{d}\"/></svg>");
    }

    /// <summary>
    /// Draws a transport glyph centred in <paramref name="box"/> at <paramref name="glyphSize"/> with optional
    /// optical horizontal shift (6% for Play), scale, opacity, and Gaussian blur.
    /// </summary>
    public static void DrawGlyph(
        DrawingContext dc,
        Rect box,
        SvgDocument doc,
        float glyphSize,
        Color color,
        float opticalShift = 0f,
        float scale = 1f,
        float opacity = 1f,
        float blurSigma = 0f)
    {
        if (opacity <= 0.001f || glyphSize <= 0.5f)
        {
            return;
        }
        float cx = box.Center.X;
        float cy = box.Center.Y;
        float x = cx - glyphSize * 0.5f + opticalShift * glyphSize;
        float y = cy - glyphSize * 0.5f;
        var dest = new Rect(x, y, glyphSize, glyphSize);

        bool useLayer = blurSigma > 0.05f;
        if (useLayer)
        {
            var filter = new Filter([FilterOperation.Blur(blurSigma)]);
            dc.PushLayer(new LayerOptions(Math.Clamp(opacity, 0f, 1f), BlendMode.SrcOver, box.Inflate(8f), filter));
        }
        dc.Save();
        if (MathF.Abs(scale - 1f) > 0.001f)
        {
            var m = Matrix3x2.CreateScale(scale, scale, new Vector2(cx, cy));
            dc.Transform(in m);
        }
        doc.Draw(dc, dest, new SvgRenderOptions
        {
            CurrentColor = color,
            Opacity = useLayer ? 1f : Math.Clamp(opacity, 0f, 1f),
            ClipToViewport = false,
        });
        dc.Restore();
        if (useLayer)
        {
            dc.PopLayer();
        }
    }
}

/// <summary>
/// Renders official Arc 900×900 procedural album covers (LowOrbit, Saltwind, Lanterns, Facets, Riverglass)
/// and custom bitmaps with square-aspect center-cropping, rounded clipping, and track-skip slide/scale/blur/crossfade.
/// </summary>
internal static class NowPlayingArtworkRenderer
{
    private const float SceneSide = 900f;

    private static readonly Color[] s_saltwindBands =
    [
        FromArgb(0xFFE8C48Bu),
        FromArgb(0xFFD39A5Bu),
        FromArgb(0xFFB57841u),
    ];

    private static readonly (Point A, Point B, Point C, Color Color)[] s_facets =
    [
        (new Point(0, 0), new Point(520, 0), new Point(0, 610), FromArgb(0xFF8D8D8Fu)),
        (new Point(520, 0), new Point(900, 0), new Point(260, 900), FromArgb(0xFFD7D7D5u)),
        (new Point(0, 610), new Point(520, 0), new Point(260, 900), FromArgb(0xFF5A5A5Cu)),
        (new Point(900, 0), new Point(900, 520), new Point(260, 900), FromArgb(0xFF3B3B3Du)),
        (new Point(900, 520), new Point(900, 900), new Point(260, 900), FromArgb(0xFFB4B4B2u)),
        (new Point(0, 610), new Point(260, 900), new Point(0, 900), FromArgb(0xFF1D1D1Eu)),
    ];

    private static readonly VectorPath[] s_saltwindPaths = BuildSaltwindPaths();
    private static readonly VectorPath[] s_facetPaths = BuildFacetPaths();
    private static readonly VectorPath s_riverCurve1 = BuildCubic(new Point(-60, 640), new Point(250, 120), new Point(700, 980), new Point(980, 300));
    private static readonly VectorPath s_riverCurve2 = BuildCubic(new Point(80, -40), new Point(-20, 520), new Point(820, 420), new Point(560, 960));

    /// <summary>
    /// Draws the rounded cover container with optional track-skip transition between <paramref name="outgoing"/>
    /// and <paramref name="incoming"/>.
    /// </summary>
    public static void DrawCoverTransition(
        DrawingContext dc,
        Rect rect,
        float cornerRadius,
        Color surfaceMuted,
        NowPlayingTrack? incoming,
        NowPlayingTrack? outgoing,
        double slideProgress,
        double fadeProgress,
        double sign,
        bool travel)
    {
        if (rect.Width <= 0.5f || rect.Height <= 0.5f)
        {
            return;
        }

        float r = Math.Clamp(cornerRadius, 0f, MathF.Min(rect.Width, rect.Height) * 0.5f);
        var rr = new RoundRect(rect, r);

        dc.Save();
        dc.ClipRoundRect(in rr);
        dc.FillRect(rect, surfaceMuted);

        double f = Math.Clamp(fadeProgress, 0.0, 1.0);
        double q = slideProgress;
        bool swapping = outgoing is not null && (f < 0.999 || (travel && Math.Abs(1.0 - q) > 0.001));

        if (swapping && outgoing is not null)
        {
            double outOpacity = Math.Clamp(1.0 - f, 0.0, 1.0);
            if (outOpacity > 0.002)
            {
                float dx = travel ? (float)(-sign * 0.24 * rect.Width * q) : 0f;
                float scale = travel ? (float)(1.0 - 0.04 * q) : 1f;
                float blur = travel ? (float)Math.Max(0.0, 4.0 * q) : 0f;
                DrawCoverLayer(dc, rect, outgoing, dx, scale, blur, (float)outOpacity);
            }
            if (incoming is not null && f > 0.002)
            {
                float dx = travel ? (float)(sign * 0.24 * rect.Width * (1.0 - q)) : 0f;
                float scale = travel ? (float)(0.96 + 0.04 * q) : 1f;
                float blur = travel ? (float)Math.Max(0.0, 4.0 * (1.0 - q)) : 0f;
                DrawCoverLayer(dc, rect, incoming, dx, scale, blur, (float)f);
            }
        }
        else if (incoming is not null)
        {
            DrawCoverContent(dc, rect, incoming);
        }

        dc.Restore();
    }

    private static void DrawCoverLayer(
        DrawingContext dc,
        Rect box,
        NowPlayingTrack track,
        float offsetX,
        float scale,
        float blurSigma,
        float opacity)
    {
        bool useLayer = blurSigma > 0.08f || opacity < 0.999f;
        if (useLayer)
        {
            Filter? filter = blurSigma > 0.08f ? new Filter([FilterOperation.Blur(blurSigma)]) : null;
            dc.PushLayer(new LayerOptions(Math.Clamp(opacity, 0f, 1f), BlendMode.SrcOver, box.Inflate(12f), filter));
        }

        dc.Save();
        if (MathF.Abs(offsetX) > 0.01f || MathF.Abs(scale - 1f) > 0.0005f)
        {
            var m = Matrix3x2.CreateScale(scale, scale, new Vector2(box.Center.X, box.Center.Y))
                * Matrix3x2.CreateTranslation(offsetX, 0f);
            dc.Transform(in m);
        }
        DrawCoverContent(dc, box, track);
        dc.Restore();

        if (useLayer)
        {
            dc.PopLayer();
        }
    }

    /// <summary>
    /// Draws a single cover as a square as wide/tall as <paramref name="box"/>'s longest edge, centered
    /// vertically/horizontally (exact 1:1 match to <c>NowPlayingArtLayer.Render</c>).
    /// </summary>
    public static void DrawCoverContent(DrawingContext dc, Rect box, NowPlayingTrack track)
    {
        float side = MathF.Max(box.Width, box.Height);
        if (side <= 0.5f)
        {
            return;
        }
        var square = new Rect(
            box.Left + (box.Width - side) * 0.5f,
            box.Top + (box.Height - side) * 0.5f,
            side,
            side);

        if (track.ArtworkBitmap is { IsDisposed: false, Width: > 0, Height: > 0 } bmp)
        {
            float crop = MathF.Min(bmp.Width, bmp.Height);
            var src = new Rect((bmp.Width - crop) * 0.5f, (bmp.Height - crop) * 0.5f, crop, crop);
            dc.DrawImage(bmp, src, square, ImageSampling.Linear, 1f);
            return;
        }

        DrawProceduralScene(dc, square, track.Artwork);
    }

    /// <summary>Renders one of the 5 official 900×900 abstract scenes scaled into <paramref name="square"/>.</summary>
    public static void DrawProceduralScene(DrawingContext dc, Rect square, NowPlayingArtworkKind kind)
    {
        float scale = square.Width / SceneSide;
        dc.Save();
        dc.Translate(square.Left, square.Top);
        var m = Matrix3x2.CreateScale(scale, scale);
        dc.Transform(in m);
        var full = new Rect(0f, 0f, SceneSide, SceneSide);

        switch (kind)
        {
            case NowPlayingArtworkKind.LowOrbit:
            {
                var bg = new LinearGradientBrush(
                    new Point(0f, 0f),
                    new Point(SceneSide, SceneSide),
                    [
                        new GradientStop(0f, FromArgb(0xFF1B1C4Bu)),
                        new GradientStop(0.55f, FromArgb(0xFF6A3A5Cu)),
                        new GradientStop(1f, FromArgb(0xFFF0A24Au)),
                    ]);
                dc.FillRect(full, (Paint)bg);
                var shadow = new LinearGradientBrush(
                    new Point(SceneSide * 0.5f, 0f),
                    new Point(SceneSide * 0.5f, SceneSide),
                    [
                        new GradientStop(0f, Color.Transparent),
                        new GradientStop(0.7f, Color.Transparent),
                        new GradientStop(1f, FromArgb(0x55120C2Au)),
                    ]);
                dc.FillRect(full, (Paint)shadow);
                var stroke = new Stroke(4f, StrokeCap.Round, StrokeJoin.Round);
                var ringCol = FromArgb(0x2EFFFFFFu);
                for (int i = 0; i < 3; i++)
                {
                    float r = 380f + i * 110f;
                    ArcSpecialParts.StrokeCircle(dc, SceneSide - 120f, SceneSide - 80f, r, ringCol, stroke);
                }
                break;
            }
            case NowPlayingArtworkKind.Saltwind:
            {
                var bg = new LinearGradientBrush(
                    new Point(SceneSide * 0.5f, 0f),
                    new Point(SceneSide * 0.5f, SceneSide),
                    [
                        new GradientStop(0f, FromArgb(0xFFB9C7D6u)),
                        new GradientStop(0.42f, FromArgb(0xFFE4DCCDu)),
                        new GradientStop(1f, FromArgb(0xFFD9A867u)),
                    ]);
                dc.FillRect(full, (Paint)bg);
                for (int b = 0; b < s_saltwindPaths.Length; b++)
                {
                    dc.FillPath(s_saltwindPaths[b], s_saltwindBands[b]);
                }
                break;
            }
            case NowPlayingArtworkKind.Lanterns:
            {
                dc.FillRect(full, FromArgb(0xFF0E0D0Cu));
                var ring = VectorPath.FromEllipse(new Rect(210f, 210f, 480f, 480f));
                dc.StrokePath(ring, FromArgb(0x14FFD9A0u), new Stroke(150f, StrokeCap.Round, StrokeJoin.Round));
                dc.StrokePath(ring, FromArgb(0x26FFDDA8u), new Stroke(96f, StrokeCap.Round, StrokeJoin.Round));
                dc.StrokePath(ring, FromArgb(0x55FFE3B6u), new Stroke(60f, StrokeCap.Round, StrokeJoin.Round));
                dc.StrokePath(ring, FromArgb(0xE6FFF1D8u), new Stroke(26f, StrokeCap.Round, StrokeJoin.Round));
                break;
            }
            case NowPlayingArtworkKind.Facets:
            {
                dc.FillRect(full, FromArgb(0xFF2A2A2Bu));
                for (int i = 0; i < s_facetPaths.Length; i++)
                {
                    dc.FillPath(s_facetPaths[i], s_facets[i].Color);
                }
                break;
            }
            default:
            {
                var bg = new LinearGradientBrush(
                    new Point(0f, 0f),
                    new Point(SceneSide * 0.8f, SceneSide),
                    [
                        new GradientStop(0f, FromArgb(0xFF2BB3A6u)),
                        new GradientStop(0.5f, FromArgb(0xFF137582u)),
                        new GradientStop(1f, FromArgb(0xFF0B2A4Au)),
                    ]);
                dc.FillRect(full, (Paint)bg);
                dc.StrokePath(s_riverCurve1, FromArgb(0x40C9FFF4u), new Stroke(70f, StrokeCap.Round, StrokeJoin.Round));
                dc.StrokePath(s_riverCurve2, FromArgb(0x2EE6FFFBu), new Stroke(38f, StrokeCap.Round, StrokeJoin.Round));
                break;
            }
        }

        dc.Restore();
    }

    private static VectorPath[] BuildSaltwindPaths()
    {
        var paths = new VectorPath[3];
        for (int b = 0; b < 3; b++)
        {
            float baseline = 430f + b * 150f;
            float amplitude = 46f - b * 8f;
            double phase = b * 1.7;
            var pb = new PathBuilder();
            pb.MoveTo(0f, SceneSide);
            for (int x = 0; x <= 900; x += 30)
            {
                float y = baseline + amplitude * (float)Math.Sin(x / (double)SceneSide * Math.PI * 2.2 + phase);
                pb.LineTo(x, y);
            }
            pb.LineTo(SceneSide, SceneSide);
            pb.Close();
            paths[b] = pb.ToPath();
        }
        return paths;
    }

    private static VectorPath[] BuildFacetPaths()
    {
        var paths = new VectorPath[s_facets.Length];
        for (int i = 0; i < s_facets.Length; i++)
        {
            var (a, b, c, _) = s_facets[i];
            var pb = new PathBuilder();
            pb.MoveTo(a);
            pb.LineTo(b);
            pb.LineTo(c);
            pb.Close();
            paths[i] = pb.ToPath();
        }
        return paths;
    }

    private static VectorPath BuildCubic(Point start, Point c1, Point c2, Point end)
    {
        var pb = new PathBuilder();
        pb.MoveTo(start);
        pb.CubicTo(c1, c2, end);
        return pb.ToPath();
    }

    private static Color FromArgb(uint argb) => Color.FromRgba(
        (byte)((argb >> 16) & 0xFF),
        (byte)((argb >> 8) & 0xFF),
        (byte)(argb & 0xFF),
        (byte)((argb >> 24) & 0xFF));
}
