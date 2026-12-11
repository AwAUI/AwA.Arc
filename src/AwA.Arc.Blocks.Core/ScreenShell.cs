using System;
using AwAUI.Svg;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>
/// Shared whole-page screen chrome for <c>AwA.Arc.Blocks.Screens</c>: top navigation bar with title, subtitle,
/// optional search field, view switcher/actions slot, and main content area.
/// </summary>
public sealed partial class ScreenShell : Component
{
    public string Title { get; set; } = "Workspace";
    public string? Subtitle { get; set; }
    public SvgDocument? Icon { get; set; }
    public string? SearchValue { get; set; }
    public string SearchPlaceholder { get; set; } = "Search...";
    public Action<string>? SearchChanged { get; set; }
    public Node? Toolbar { get; set; }
    public Node? Actions { get; set; }
    public Node? Sidebar { get; set; }
    public Node? Footer { get; set; }
    public NodeList? Children { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var titleLeft = new NodeList();
        if (Icon is not null)
        {
            titleLeft.Add(new Div
            {
                Class = "flex size-9 shrink-0 items-center justify-center rounded-control border border-border bg-surface-muted text-foreground",
                Children = [BlockParts.Glyph(Icon, "size-4")],
            });
        }
        var titleStack = new NodeList
        {
            new Div { Class = "text-base font-semibold tracking-tight text-foreground", Children = [new UIText(Title)] },
        };
        if (!string.IsNullOrEmpty(Subtitle))
        {
            titleStack.Add(new Div { Class = "text-xs text-secondary", Children = [new UIText(Subtitle)] });
        }
        titleLeft.Add(new Div { Class = "flex flex-col gap-0.5 min-w-0", Children = titleStack });

        var headerRight = new NodeList();
        if (SearchChanged is not null)
        {
            headerRight.Add(new SearchField
            {
                Value = SearchValue ?? "",
                ValueChanged = SearchChanged,
                Placeholder = SearchPlaceholder,
                Size = ControlSize.Small,
                Class = "w-56",
            });
        }
        if (Actions is not null)
        {
            headerRight.Add(Actions);
        }

        var topBar = new Div
        {
            Class = "flex items-center justify-between gap-4 border-b border-border bg-surface px-5 py-3.5 flex-wrap",
            Children =
            [
                new Div { Class = "flex items-center gap-3 min-w-0", Children = titleLeft },
                new Div { Class = "flex items-center gap-2.5 flex-wrap", Children = headerRight },
            ],
        };

        var rootChildren = new NodeList { topBar };
        if (Toolbar is not null)
        {
            rootChildren.Add(new Div
            {
                Class = "flex items-center justify-between gap-3 border-b border-border-subtle bg-surface-muted/40 px-5 py-2.5 flex-wrap",
                Children = [Toolbar],
            });
        }

        var bodyRow = new NodeList();
        if (Sidebar is not null)
        {
            bodyRow.Add(new Div
            {
                Class = "w-64 shrink-0 border-r border-border-subtle bg-surface-muted/20 p-4",
                Children = [Sidebar],
            });
        }
        bodyRow.Add(new Div
        {
            Class = "flex-1 min-w-0 p-5",
            Children = Children ?? new NodeList(),
        });

        rootChildren.Add(new Div
        {
            Class = "flex w-full min-h-[420px]",
            Children = bodyRow,
        });

        if (Footer is not null)
        {
            rootChildren.Add(new Div
            {
                Class = "border-t border-border-subtle bg-surface-muted/30 px-5 py-3",
                Children = [Footer],
            });
        }

        var root = new Div { Children = rootChildren };
        return BlockParts.Style(
            root,
            "arc-screen-shell",
            "flex flex-col rounded-surface border border-border bg-surface text-foreground shadow-resting overflow-hidden",
            Class,
            Rest);
    }
}
