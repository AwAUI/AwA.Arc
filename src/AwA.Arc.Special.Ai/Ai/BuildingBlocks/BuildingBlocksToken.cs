namespace AwA.Arc.Special.Ai;

/// <summary>
/// Geometry and opacity tokens of <see cref="BuildingBlocks"/>, matching official <c>TKCode.Arc.BuildingBlocksToken</c>
/// 1:1 across Light and Dark appearances. Radii are specified at the 400 px reference width and scale proportionally.
/// </summary>
internal readonly struct BuildingBlocksToken
{
    /// <summary>Preset frame widths: Small 280 px, Medium 400 px, Large 560 px.</summary>
    public const float WidthSM = 280f;
    public const float WidthMD = 400f;
    public const float WidthLG = 560f;

    /// <summary>The frame's height as a share of its width (0.7).</summary>
    public const float FrameAspect = 0.7f;

    /// <summary>Frame corner radius at the 400 px reference width.</summary>
    public const float FrameCornerRadius = 16f;

    /// <summary>Block corner radius at the 400 px reference width.</summary>
    public const float BlockCornerRadius = 8f;

    /// <summary>Reference width the radii and stroke widths scale from.</summary>
    public const float ReferenceWidth = 400f;

    /// <summary>Gap between the stage frame and the status line.</summary>
    public const float StatusGap = 10f;

    /// <summary>Fixed height of the status line.</summary>
    public const float StatusHeight = 28f;

    /// <summary>Status mark square side and gap before the phase label.</summary>
    public const float MarkSize = 16f;
    public const float MarkGap = 8f;

    /// <summary>Phase label font sizes (13 px normal, 12 px below 320 px).</summary>
    public const float LabelFontSize = 13f;
    public const float NarrowLabelFontSize = 12f;
    public const float NarrowWidth = 320f;

    /// <summary>Replay pill button dimensions.</summary>
    public const float ReplayHeight = 28f;
    public const float ReplayPadX = 10f;

    public static readonly BuildingBlocksToken Light = new(
        placeholderOpacity: 0.16,
        fillOpacity: 0.14,
        titleInkOpacity: 0.50,
        lineInkOpacity: 0.26);

    public static readonly BuildingBlocksToken Dark = new(
        placeholderOpacity: 0.24,
        fillOpacity: 0.20,
        titleInkOpacity: 0.62,
        lineInkOpacity: 0.34);

    public BuildingBlocksToken(
        double placeholderOpacity,
        double fillOpacity,
        double titleInkOpacity,
        double lineInkOpacity)
    {
        PlaceholderOpacity = placeholderOpacity;
        FillOpacity = fillOpacity;
        TitleInkOpacity = titleInkOpacity;
        LineInkOpacity = lineInkOpacity;
    }

    /// <summary>How opaque the tint is in a landed placeholder.</summary>
    public double PlaceholderOpacity { get; }

    /// <summary>How opaque the tint is under the chart line and in the hero price chip.</summary>
    public double FillOpacity { get; }

    /// <summary>Neutral content title bar opacity as a share of muted ink.</summary>
    public double TitleInkOpacity { get; }

    /// <summary>Neutral content body line opacity as a share of muted ink.</summary>
    public double LineInkOpacity { get; }

    public static BuildingBlocksToken For(bool isDark) => isDark ? Dark : Light;

    public static float WidthFor(BuildingBlocksSize size) => size switch
    {
        BuildingBlocksSize.Small => WidthSM,
        BuildingBlocksSize.Large => WidthLG,
        _ => WidthMD,
    };
}
