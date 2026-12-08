using System;
using AwAUI.Svg;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>
/// Custom window title bar with leading icon/slot, title &amp; subtitle, optional centered content slot,
/// trailing action controls, and integrated <see cref="WindowCaptionButtons"/>.
/// </summary>
public sealed partial class TitleBar : Component
{
    /// <summary>Primary window title.</summary>
    public string Title { get; set; } = "";

    /// <summary>Optional secondary subtitle or document path.</summary>
    public string? Subtitle { get; set; }

    /// <summary>Optional leading icon glyph.</summary>
    public SvgDocument? Icon { get; set; }

    /// <summary>Optional custom leading slot rendered before the title.</summary>
    public Node? Leading { get; set; }

    /// <summary>Optional center slot (e.g. search trigger or tab strip).</summary>
    public Node? CenterContent { get; set; }

    /// <summary>Optional trailing action nodes rendered before right-side caption buttons.</summary>
    public NodeList? Actions { get; set; }

    /// <summary>Shows the window caption buttons (default true).</summary>
    public bool ShowCaptionButtons { get; set; } = true;

    /// <summary>Platform chrome style for the caption buttons.</summary>
    public WindowCaptionStyle CaptionStyle { get; set; } = WindowCaptionStyle.Windows;

    /// <summary>Whether the host window is currently maximized.</summary>
    public bool IsMaximized { get; set; }

    /// <summary>Compact height variant (36px vs 44px).</summary>
    public bool Compact { get; set; }

    /// <summary>Invoked when Minimize is clicked.</summary>
    public Action? OnMinimize { get; set; }

    /// <summary>Invoked when Maximize or Restore is clicked.</summary>
    public Action? OnMaximizeRestore { get; set; }

    /// <summary>Invoked when Close is clicked.</summary>
    public Action? OnClose { get; set; }

    /// <summary>Additional Tailwind classes merged onto the title bar.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        bool macLeading = ShowCaptionButtons && CaptionStyle == WindowCaptionStyle.MacOS;
        var captions = ShowCaptionButtons
            ? new WindowCaptionButtons
            {
                StyleMode = CaptionStyle,
                IsMaximized = IsMaximized,
                OnMinimize = OnMinimize,
                OnMaximizeRestore = OnMaximizeRestore,
                OnClose = OnClose,
            }
            : null;

        var leftNodes = new NodeList(4);
        if (macLeading && captions is not null)
        {
            leftNodes.Add(captions);
        }
        if (Leading is not null)
        {
            leftNodes.Add(Leading);
        }
        if (Icon is not null)
        {
            leftNodes.Add(ArcParts.Glyph(Icon, "size-4 shrink-0 text-secondary pointer-events-none"));
        }
        if (!string.IsNullOrEmpty(Title) || !string.IsNullOrEmpty(Subtitle))
        {
            var titleStack = new NodeList(2);
            if (!string.IsNullOrEmpty(Title))
            {
                titleStack.Add(new UIText(Title) { Class = "truncate text-xs font-semibold text-foreground" });
            }
            if (!string.IsNullOrEmpty(Subtitle))
            {
                titleStack.Add(new UIText(Subtitle) { Class = "truncate text-[11px] text-muted" });
            }
            leftNodes.Add(new Div { Class = "flex min-w-0 items-baseline gap-2", Children = titleStack });
        }

        var rightNodes = new NodeList(3);
        if (Actions is { Count: > 0 })
        {
            rightNodes.Add(new Div { Class = "flex items-center gap-1.5", Children = Actions });
        }
        if (!macLeading && captions is not null)
        {
            rightNodes.Add(captions);
        }

        var rowChildren = new NodeList(3)
        {
            new Div { Class = "flex min-w-0 flex-1 items-center gap-2.5", Children = leftNodes },
        };
        if (CenterContent is not null)
        {
            rowChildren.Add(new Div { Class = "flex shrink-0 items-center justify-center px-2", Children = [CenterContent] });
        }
        rowChildren.Add(new Div { Class = "flex shrink-0 items-center justify-end gap-2", Children = rightNodes });

        var bar = new Div
        {
            Role = Role.Region,
            AriaLabel = string.IsNullOrEmpty(Title) ? "Title bar" : Title,
            Children = rowChildren,
        };
        bar.Attributes["data-compact"] = Compact ? "true" : "false";

        return ArcParts.Style(
            bar,
            "arc-title-bar",
            ArcParts.Cn(
                "flex w-full select-none items-center justify-between gap-3 border-b border-border bg-surface-muted/50 px-3",
                Compact ? "h-9" : "h-11"),
            Class,
            Rest);
    }
}
