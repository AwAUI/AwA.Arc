using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI.Svg;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Mail sidebar with Compose action, folders with unread counts, colored labels, storage meter, and icon-rail collapse toggle.</summary>
public sealed partial class InboxSidebar : Component
{
    public sealed record MailFolder(string Id, string Label, SvgDocument Icon, int UnreadCount);
    public sealed record MailLabel(string Id, string Name, string DotClass, int Count);

    private readonly State<string> _selectedId = new("inbox");
    private readonly State<bool> _collapsed = new(false);
    private readonly State<int> _draftCount = new(3);
    private readonly State<string?> _status = new((string?)null);

    public IReadOnlyList<MailFolder> Folders { get; set; } = DefaultFolders();
    public IReadOnlyList<MailLabel> Labels { get; set; } = DefaultLabels();
    public double StorageUsedGb { get; set; } = 11.4;
    public double StorageTotalGb { get; set; } = 15.0;
    public Action<string>? FolderSelected { get; set; }
    public Action? OnCompose { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    private static IReadOnlyList<MailFolder> DefaultFolders() =>
    [
        new("inbox", "Inbox", ArcIcons.Inbox, 12),
        new("starred", "Starred", ArcIcons.Star, 2),
        new("sent", "Sent", ArcIcons.Send, 0),
        new("drafts", "Drafts", ArcIcons.SquarePen, 3),
        new("archive", "Archive", ArcIcons.Archive, 0),
        new("trash", "Trash", ArcIcons.Trash2, 0),
    ];

    private static IReadOnlyList<MailLabel> DefaultLabels() =>
    [
        new("lbl-customers", "Customers", "bg-accent", 9),
        new("lbl-billing", "Billing", "bg-warning", 4),
        new("lbl-releases", "Releases", "bg-success", 6),
        new("lbl-security", "Security", "bg-danger", 2),
    ];

    protected override Node Build()
    {
        bool collapsed = _collapsed.Value;
        string selected = _selectedId.Value;
        int drafts = _draftCount.Value;

        var topBar = new Div
        {
            Class = BlockParts.Cn("flex items-center gap-2 border-b border-border-subtle p-3", collapsed ? "justify-center flex-col" : "justify-between"),
            Children = collapsed
                ? new NodeList
                {
                    new ArcButton
                    {
                        Variant = ButtonVariant.Ghost,
                        Size = ControlSize.Small,
                        OnClick = _ => _collapsed.Value = false,
                        Children = [BlockParts.Glyph(ArcIcons.PanelLeft, "size-4")],
                    },
                    new ArcButton
                    {
                        Variant = ButtonVariant.Primary,
                        Size = ControlSize.Small,
                        OnClick = _ => HandleCompose(),
                        Children = [BlockParts.Glyph(ArcIcons.SquarePen, "size-4")],
                    },
                }
                : new NodeList
                {
                    new ArcButton
                    {
                        Variant = ButtonVariant.Primary,
                        Size = ControlSize.Small,
                        Class = "flex-1",
                        OnClick = _ => HandleCompose(),
                        Children = [BlockParts.Glyph(ArcIcons.SquarePen, "size-3.5"), new UIText("Compose")],
                    },
                    new ArcButton
                    {
                        Variant = ButtonVariant.Ghost,
                        Size = ControlSize.Small,
                        OnClick = _ => _collapsed.Value = true,
                        Children = [BlockParts.Glyph(ArcIcons.PanelLeft, "size-4")],
                    },
                },
        };

        var folderNodes = new NodeList();
        foreach (var folder in Folders ?? Array.Empty<MailFolder>())
        {
            bool active = string.Equals(folder.Id, selected, StringComparison.Ordinal);
            int count = string.Equals(folder.Id, "drafts", StringComparison.Ordinal) ? drafts : folder.UnreadCount;
            string fid = folder.Id;

            var btnChildren = new NodeList
            {
                BlockParts.Glyph(folder.Icon, BlockParts.Cn("size-4 shrink-0", active ? "text-accent" : "text-secondary")),
            };
            if (!collapsed)
            {
                btnChildren.Add(new Span { Class = "flex-1 truncate text-left", Children = [new UIText(folder.Label)] });
                if (count > 0)
                {
                    btnChildren.Add(new Span
                    {
                        Class = BlockParts.Cn(
                            "rounded-pill px-1.5 py-0.5 text-[11px] font-semibold tabular-nums",
                            active ? "bg-accent text-accent-foreground" : "bg-surface-muted text-secondary"),
                        Children = [new UIText(count.ToString(CultureInfo.InvariantCulture))],
                    });
                }
            }

            var btn = new UIButton
            {
                Class = BlockParts.Cn(
                    "arc-app-row flex items-center gap-2.5 rounded-control px-2.5 py-2 text-xs font-medium cursor-pointer outline-none",
                    collapsed ? "justify-center" : "w-full",
                    active ? "bg-accent-subtle text-accent" : "text-foreground hover:bg-surface-muted"),
                OnClick = _ =>
                {
                    _selectedId.Value = fid;
                    _status.Value = "Opened " + folder.Label;
                    FolderSelected?.Invoke(fid);
                },
                Children = btnChildren,
            };
            btn.Attributes["type"] = "button";
            folderNodes.Add(btn);
        }

        var bodyNodes = new NodeList
        {
            new Div { Class = "flex flex-col gap-0.5 p-2", Children = folderNodes },
        };

        if (!collapsed)
        {
            var labelNodes = new NodeList
            {
                new Div { Class = "px-2.5 pt-2 pb-1 text-[11px] font-semibold uppercase tracking-wide text-muted", Children = [new UIText("Labels")] },
            };
            foreach (var lbl in Labels ?? Array.Empty<MailLabel>())
            {
                bool active = string.Equals(lbl.Id, selected, StringComparison.Ordinal);
                string lid = lbl.Id;
                var btn = new UIButton
                {
                    Class = BlockParts.Cn(
                        "arc-app-row flex w-full items-center gap-2.5 rounded-control px-2.5 py-1.5 text-xs cursor-pointer outline-none",
                        active ? "bg-surface-muted font-semibold text-foreground" : "text-secondary hover:bg-surface-muted hover:text-foreground"),
                    OnClick = _ =>
                    {
                        _selectedId.Value = lid;
                        _status.Value = "Filtered by " + lbl.Name;
                        FolderSelected?.Invoke(lid);
                    },
                    Children =
                    [
                        new Div { Class = BlockParts.Cn("size-2.5 rounded-pill shrink-0", lbl.DotClass) },
                        new Span { Class = "flex-1 truncate text-left", Children = [new UIText(lbl.Name)] },
                        new Span { Class = "text-[11px] text-muted tabular-nums", Children = [new UIText(lbl.Count.ToString(CultureInfo.InvariantCulture))] },
                    ],
                };
                btn.Attributes["type"] = "button";
                labelNodes.Add(btn);
            }
            bodyNodes.Add(new Div { Class = "flex flex-col gap-0.5 border-t border-border-subtle p-2", Children = labelNodes });

            bodyNodes.Add(new Div
            {
                Class = "border-t border-border-subtle p-3.5 bg-surface-muted/30",
                Children =
                [
                    new UsageMeter
                    {
                        Label = "Mailbox storage",
                        Used = StorageUsedGb,
                        Total = StorageTotalGb,
                        Unit = "GB",
                    },
                ],
            });
        }

        if (!string.IsNullOrEmpty(_status.Value) && !collapsed)
        {
            bodyNodes.Add(new Div
            {
                Class = "border-t border-border-subtle px-3.5 py-2 text-[11px] text-muted",
                Children = [new UIText(_status.Value)],
            });
        }

        bodyNodes.Add(new BlockAnnouncer { Message = _status.Value });

        var children = new NodeList { topBar };
        foreach (var n in bodyNodes) children.Add(n);

        return BlockParts.Shell(
            "arc-block-inbox-sidebar",
            Class,
            Rest,
            children,
            collapsed ? "w-16" : "w-64");
    }

    private void HandleCompose()
    {
        _draftCount.Value++;
        _status.Value = "New draft created";
        OnCompose?.Invoke();
    }
}
