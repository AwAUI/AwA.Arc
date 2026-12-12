using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwAUI;
using AwAUI.Svg;

namespace AwA.Arc.Special;

/// <summary>
/// Geometry and OKLab-derived surface tokens for <see cref="CursorTrailDraw"/> (1:1 port of <c>TKCode.Arc.CursorTrailDrawToken</c>).
/// </summary>
internal readonly record struct CursorTrailDrawTokens
{
    public const double CardPadding = 8.0;
    public const double CardSpacing = 8.0;
    public const double TitleFontSize = 15.0;
    public const double TitleLetterSpacing = -0.45;
    public const double SmallFontSize = 13.0;
    public const double StageAspect = 1.6;
    public const double StageAspectCompact = 0.8;
    public const double CompactWidth = 560.0;
    public const double NarrowWidth = 360.0;
    public const double ToolSize = 40.0;
    public const double ToolSizeCompact = 38.0;
    public const double ToolSizeNarrow = 30.0;
    public const double SwatchWidthNarrow = 28.0;
    public const double ToolbarPadding = 4.0;
    public const double ToolbarPaddingNarrow = 3.0;
    public const double ToolbarSpacing = 2.0;
    public const double ToolbarMarginBottom = 12.0;
    public const double ChipMarginTop = 12.0;
    public const double DividerHeight = 20.0;
    public const double DividerMarginX = 4.0;
    public const double DividerMarginXNarrow = 2.0;
    public const double IconSize = 18.0;
    public const double SwatchSize = 16.0;
    public const double SwatchRingSize = 23.0;
    public const double SwatchRingThickness = 1.5;
    public const double SwatchSelectedScale = 1.12;
    public const double ChipHeight = 40.0;
    public const double ChipSpacing = 8.0;
    public const double ChipCheckSize = 16.0;
    public const double ChipButtonHeight = 32.0;
    public const double ChipButtonPaddingX = 12.0;
    public const double HintMarginBottom = 64.0;
    public const double GridSpacing = 22.0;
    public const double GridDotRadius = 0.9;
    public const double CleanWidth = 3.37;
    public const double PenRingRadius = 8.4;
    public const double PenNibRadius = 2.4;
    public const double LaserRingRadius = 11.0;
    public const double LaserDotRadius = 4.5;
    public const double CursorThickness = 1.24;
    public const double LaserWidth = 7.0;
    public const double DisabledOpacity = 0.4;
    public const double DimmedGroupOpacity = 0.55;
    public const double HighlightOpacity = 0.14;
    public static readonly TimeSpan ChipLifetime = TimeSpan.FromMilliseconds(4200);

    public Color StageBackground { get; init; }
    public string StageHighlightShadow { get; init; }
    public Color ToolbarBackground { get; init; }
    public string ToolbarBoxShadow { get; init; }
    public Color ToolHoverBackground { get; init; }
    public Color SwatchEdge { get; init; }

    public static CursorTrailDrawTokens Resolve(ArcDesignTokens tokens)
    {
        bool isDark = tokens.IsDark;
        Color stageBg = isDark
            ? Oklch.MixOklab(tokens.Surface, tokens.Background, 0.2)
            : Oklch.MixOklab(tokens.Surface, tokens.SurfaceMuted, 0.5);

        Color highlightColor = isDark
            ? Oklch.WithAlpha(tokens.Foreground, 0.04)
            : Oklch.WithAlpha(Color.White, 0.7);
        string stageHighlight = FormattableString.Invariant($"inset 0 1px 0 0 {ArcSpecialParts.CssColor(highlightColor)}");

        Color toolbarBg = isDark
            ? Oklch.WithAlpha(tokens.SurfaceRaised, 0.72)
            : Oklch.WithAlpha(tokens.Surface, 0.80);

        string ring = FormattableString.Invariant($"0 0 0 1px {ArcSpecialParts.CssColor(tokens.Border)}");
        string toolbarShadow = isDark
            ? $"{ring}, 0 22px 55px 0 rgba(0,0,0,0.341)"
            : $"{ring}, 0 20px 48px 0 rgba(0,0,0,0.106), 0 3px 10px 0 rgba(0,0,0,0.043)";

        return new CursorTrailDrawTokens
        {
            StageBackground = stageBg,
            StageHighlightShadow = stageHighlight,
            ToolbarBackground = toolbarBg,
            ToolbarBoxShadow = toolbarShadow,
            ToolHoverBackground = Oklch.WithAlpha(tokens.Foreground, 0.07),
            SwatchEdge = Oklch.WithAlpha(tokens.Foreground, 0.12),
        };
    }
}

/// <summary>Lucide glyphs used by <see cref="CursorTrailDraw"/> beyond Core's set (ISC license, Lucide 1.59.0).</summary>
internal static class CursorTrailDrawIcons
{
    public static readonly SvgDocument Wand = Parse(
        "M15 4V2 M15 16v-2 M8 9h2 M20 9h2 M17.8 11.8 19 13 M15 9h.01 M17.8 6.2 19 5 M3 21l9-9 M12.2 6.2 11 5");

    public static readonly SvgDocument Shapes = Parse(
        "M8.3 10a.7.7 0 0 1-.626-1.079L11.4 3a.7.7 0 0 1 1.198-.043L16.3 8.9a.7.7 0 0 1-.572 1.1Z " +
        "M4 14h5a1 1 0 0 1 1 1v5a1 1 0 0 1 -1 1h-5a1 1 0 0 1 -1 -1v-5a1 1 0 0 1 1 -1z " +
        "M14 17.5a3.5 3.5 0 1 0 7 0a3.5 3.5 0 1 0 -7 0z");

    private static SvgDocument Parse(string pathData) => SvgDocument.Parse(
        "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"24\" height=\"24\" viewBox=\"0 0 24 24\" " +
        "fill=\"none\" stroke=\"currentColor\" stroke-width=\"1.75\" stroke-linecap=\"round\" stroke-linejoin=\"round\">" +
        "<path d=\"" + pathData + "\"/></svg>");
}

/// <summary>Accessible labels, live-region announcements and summary text (1:1 port of <c>TKCode.Arc.CursorTrailDrawTexts</c>).</summary>
internal sealed class CursorTrailDrawTexts
{
    public string CanvasName { get; set; } = "{0} drawing area";
    public string CountOne { get; set; } = "{0} item";
    public string CountMany { get; set; } = "{0} items";
    public string InkName { get; set; } = "{0} color";
    public string ChipText { get; set; } = "Tidied into a {0}";
    public string Snapped { get; set; } = "Tidied into a {0}";
    public string Added { get; set; } = "Stroke drawn";
    public string Kept { get; set; } = "Kept the stroke as you drew it";
    public string Removed { get; set; } = "Took away the {0}";
    public string NothingToUndo { get; set; } = "Nothing left to undo";
    public string Cleared { get; set; } = "Board wiped clean";
    public string Cancelled { get; set; } = "Stroke dropped";
    public string PenPicked { get; set; } = "Pen in hand";
    public string LaserPicked { get; set; } = "Laser pointer in hand; its trail fades by itself";
    public string SnapOn { get; set; } = "Shapes tidy up when the pen lifts";
    public string SnapOff { get; set; } = "Shapes stay as drawn";
    public string InkPicked { get; set; } = "{0} color in use";
    public string PenDown { get; set; } = "Pen on the board. Arrow keys draw, Space lifts the pen";
    public string PenUp { get; set; } = "Pen lifted";

    public string Help { get; set; } =
        "Draw with a pointer or the keyboard. Arrow keys move the cursor and Shift slows it; Space or Enter puts the pen " +
        "on the board and lifts it; Escape drops the stroke in progress. P takes the pen, L the laser pointer, S turns " +
        "shape tidying on or off, and Ctrl or Cmd with Z undoes.";

    public string ShapeName(CursorTrailDrawShape shape) => shape switch
    {
        CursorTrailDrawShape.Line => "line",
        CursorTrailDrawShape.Circle => "circle",
        CursorTrailDrawShape.Ellipse => "ellipse",
        CursorTrailDrawShape.Rectangle => "rectangle",
        CursorTrailDrawShape.Square => "square",
        CursorTrailDrawShape.Triangle => "triangle",
        CursorTrailDrawShape.Quad => "four sided shape",
        _ => "stroke",
    };

    private string Plural(CursorTrailDrawShape shape) => shape switch
    {
        CursorTrailDrawShape.Ellipse => "ellipses",
        CursorTrailDrawShape.Quad => "four sided shapes",
        _ => ShapeName(shape) + "s",
    };

    public string Summary(IEnumerable<CursorTrailDrawShape> shapes)
    {
        var groups = shapes.GroupBy(static s => s).ToList();
        if (groups.Count == 0)
        {
            return "Nothing on the board yet.";
        }
        var parts = groups.Select(g => g.Count() == 1
            ? "1 " + ShapeName(g.Key)
            : g.Count().ToString(CultureInfo.InvariantCulture) + " " + Plural(g.Key));
        return "Board contents: " + string.Join(", ", parts) + ".";
    }
}
