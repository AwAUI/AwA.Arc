using System;
using System.Globalization;
using AwAUI.Tailwind;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Corner of a scroll container or viewport where <see cref="BackToTop"/> sits.</summary>
public enum BackToTopPlacement
{
    BottomRight,
    BottomLeft,
    TopRight,
    TopLeft,
}

/// <summary>
/// Floating action button that appears once scroll offset passes <see cref="Threshold"/>
/// and smoothly scrolls back to top when clicked.
/// </summary>
public sealed partial class BackToTop : Component
{
    private static readonly Cva<BackToTopPlacement> s_placement = new(
        "z-30",
        new System.Collections.Generic.Dictionary<BackToTopPlacement, string>
        {
            [BackToTopPlacement.BottomRight] = "bottom-4 right-4",
            [BackToTopPlacement.BottomLeft] = "bottom-4 left-4",
            [BackToTopPlacement.TopRight] = "top-4 right-4",
            [BackToTopPlacement.TopLeft] = "top-4 left-4",
        });

    /// <summary>Current vertical scroll offset in logical pixels (used with <see cref="Threshold"/>).</summary>
    public double ScrollOffset { get; set; }

    /// <summary>Scroll threshold in logical pixels above which the button becomes visible (default 200).</summary>
    public double Threshold { get; set; } = 200.0;

    /// <summary>Optional explicit visibility override. When null, computed as <c>ScrollOffset &gt;= Threshold</c>.</summary>
    public bool? Visible { get; set; }

    /// <summary>Corner placement inside the positioning host (default <see cref="BackToTopPlacement.BottomRight"/>).</summary>
    public BackToTopPlacement Placement { get; set; } = BackToTopPlacement.BottomRight;

    /// <summary>Uses viewport-fixed positioning when true; container-absolute positioning when false (default false).</summary>
    public bool Fixed { get; set; }

    /// <summary>Optional short label rendered next to the upward arrow (turns the circle into a pill).</summary>
    public string? Label { get; set; }

    /// <summary>Control size scale (default <see cref="ControlSize.Medium"/>).</summary>
    public ControlSize Size { get; set; } = ControlSize.Medium;

    /// <summary>Invoked when the user clicks the button to scroll back to top.</summary>
    public Action? OnScrollToTop { get; set; }

    /// <summary>Additional Tailwind classes merged onto the button.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        bool shown = Visible ?? (ScrollOffset >= Threshold);
        bool hasLabel = !string.IsNullOrEmpty(Label);

        string sizeClass = (Size, hasLabel) switch
        {
            (ControlSize.Small, false) => "size-8",
            (ControlSize.Large, false) => "size-11",
            (_, false) => "size-10",
            (ControlSize.Small, true) => "h-8 px-3 text-xs",
            (ControlSize.Large, true) => "h-11 px-4 text-sm",
            (_, true) => "h-10 px-3.5 text-xs",
        };

        var children = new NodeList(2)
        {
            ArcParts.Glyph(ArcIcons.ArrowUp, "size-4 shrink-0 pointer-events-none"),
        };
        if (hasLabel)
        {
            children.Add(new UIText(Label!) { Class = "font-medium" });
        }

        var btn = new UIButton
        {
            Disabled = !shown,
            OnClick = _ => OnScrollToTop?.Invoke(),
            Children = children,
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["aria-label"] = hasLabel ? Label! : "Back to top";
        btn.Attributes["data-shown"] = shown ? "true" : "false";
        btn.Attributes["data-placement"] = Placement.ToString().ToLowerInvariant();
        btn.Attributes["data-threshold"] = Threshold.ToString("0.##", CultureInfo.InvariantCulture);

        string defaults = ArcParts.Cn(
            Fixed ? "fixed" : "absolute",
            s_placement.Of(Placement),
            sizeClass,
            "inline-flex items-center justify-center gap-1.5 rounded-pill border border-border bg-surface-raised text-foreground shadow-floating hover:border-border-strong hover:bg-surface-muted arc-press-96 transition-all outline-none focus-visible:ring-2 focus-visible:ring-focus-ring cursor-pointer");

        string visibilityClass = shown
            ? "opacity-100 translate-y-0 pointer-events-auto"
            : "opacity-0 translate-y-2 pointer-events-none";

        return ArcParts.Style(
            btn,
            "arc-back-to-top",
            ArcParts.Cn(defaults, visibilityClass),
            Class,
            Rest);
    }
}
