using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI.Svg;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using Side = AwAUI.Controls.Primitives.Side;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>
/// Mail sidebar with Compose action, folders with unread counts, colored labels and a storage meter. It springs to a 64px
/// icon rail from the toggle or the <c>[</c> key, where counts become dots and rows get tooltips.
/// </summary>
public sealed partial class InboxSidebar : Component
{
    public sealed record MailFolder(string Id, string Label, SvgDocument Icon, int UnreadCount);
    public sealed record MailLabel(string Id, string Name, string DotClass, int Count);

    private readonly State<string> _selectedId = new("inbox");
    private readonly SidebarFold _fold = new();
    private readonly State<int> _draftCount = new(3);
    private readonly State<string?> _status = new((string?)null);

    public IReadOnlyList<MailFolder> Folders { get; set; } = DefaultFolders();
    public IReadOnlyList<MailLabel> Labels { get; set; } = DefaultLabels();
    public double StorageUsedGb { get; set; } = 11.4;
    public double StorageTotalGb { get; set; } = 15.0;
    /// <summary>Whether the <c>[</c> key folds and unfolds the sidebar. Turn it off when the app uses that key itself.</summary>
    public bool IsShortcutEnabled { get; set; } = true;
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
        var root = Root;
        _fold.IsShortcutEnabled = IsShortcutEnabled;
        UseEffect(() => _fold.Attach(root), root);

        bool collapsed = _fold.Collapsed.Value;
        string selected = _selectedId.Value;
        int drafts = _draftCount.Value;

        // Compose slides under the toggle on the rail; both are placed so they end on the rail's center line.
        var topBar = new Div
        {
            Class = BlockParts.Cn("arc-app-fold-size relative shrink-0 border-b border-border-subtle", collapsed ? "h-[105px]" : "h-[61px]"),
            Children =
            [
                new Div
                {
                    Class = BlockParts.Cn("arc-app-fold-size absolute left-2.5 flex", collapsed ? "right-2.5 top-14" : "right-[60px] top-3"),
                    Children =
                    [
                        new ArcButton
                        {
                            Variant = ButtonVariant.Primary,
                            Size = ControlSize.Small,
                            Class = "min-w-0 flex-1 overflow-hidden px-0",
                            OnClick = _ => HandleCompose(),
                            Children =
                            [
                                BlockParts.Glyph(ArcIcons.SquarePen, "size-4 shrink-0"),
                                new Span
                                {
                                    Class = BlockParts.Cn(
                                        "arc-app-fold-label overflow-hidden whitespace-nowrap",
                                        collapsed ? "-ml-1.5 max-w-0 opacity-0" : "ml-0 max-w-[80px] opacity-100"),
                                    Children = [new UIText("Compose")],
                                },
                            ],
                            Rest = new AttributeDictionary { ["aria-label"] = "Compose" },
                        },
                    ],
                },
                new Div { Class = "absolute right-2.5 top-3 flex", Children = [SidebarParts.Toggle(_fold, collapsed)] },
            ],
        };

        var folderNodes = new NodeList();
        foreach (var folder in Folders ?? Array.Empty<MailFolder>())
        {
            bool active = string.Equals(folder.Id, selected, StringComparison.Ordinal);
            int count = string.Equals(folder.Id, "drafts", StringComparison.Ordinal) ? drafts : folder.UnreadCount;
            folderNodes.Add(SidebarParts.Row(
                SidebarParts.Icon(folder.Icon, active),
                folder.Label,
                count > 0 ? count.ToString(CultureInfo.InvariantCulture) : null,
                active,
                active ? "page" : "false",
                collapsed,
                () => Select(folder.Id, "Opened " + folder.Label)));
        }

        var labelNodes = new NodeList { SidebarParts.Heading("Labels", collapsed, first: true) };
        foreach (var label in Labels ?? Array.Empty<MailLabel>())
        {
            labelNodes.Add(RenderLabel(label, string.Equals(label.Id, selected, StringComparison.Ordinal), collapsed));
        }

        string? status = _status.Value;
        var shell = BlockParts.Shell(
            "arc-block-inbox-sidebar",
            Class,
            Rest,
            [
                topBar,
                new Div { Class = "flex flex-col gap-0.5 p-2", Children = folderNodes },
                new Div { Class = "flex flex-col gap-0.5 border-t border-border-subtle p-2", Children = labelNodes },
                new ArcSpringDisclosure
                {
                    IsOpen = !collapsed,
                    Spring = ArcSpring.Quick,
                    Children =
                    [
                        new Div
                        {
                            Class = "min-w-[254px] border-t border-border-subtle p-3.5 bg-surface-muted/30",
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
                        },
                    ],
                },
                new ArcSpringDisclosure
                {
                    IsOpen = !collapsed && !string.IsNullOrEmpty(status),
                    Spring = ArcSpring.Quick,
                    Children =
                    [
                        new Div
                        {
                            Class = "border-t border-border-subtle px-3.5 py-2 text-[11px] text-muted whitespace-nowrap",
                            Children = [new UIText(status ?? "")],
                        },
                    ],
                },
                new BlockAnnouncer { Message = status },
            ],
            "w-64");
        shell.Ref = _fold.RootRef;
        shell.Style = _fold.RootStyle;
        shell.Attributes["data-state"] = collapsed ? "collapsed" : "expanded";
        return shell;
    }

    private Node RenderLabel(MailLabel label, bool active, bool collapsed)
    {
        string fade = collapsed ? "opacity-0" : "opacity-100";
        string count = label.Count.ToString(CultureInfo.InvariantCulture);
        var button = SidebarParts.RowButton(
            [
                new Span
                {
                    Class = "flex size-4 shrink-0 items-center justify-center",
                    Children = [new Div { Class = BlockParts.Cn("size-2.5 rounded-pill", label.DotClass) }],
                },
                new Span
                {
                    Class = BlockParts.Cn("arc-app-fold-fade min-w-0 flex-1 truncate text-left", fade),
                    Children = [new UIText(label.Name)],
                },
                new Span
                {
                    Class = BlockParts.Cn("arc-app-fold-fade shrink-0 text-[11px] text-muted tabular-nums", fade),
                    Children = [new UIText(count)],
                },
            ],
            highlighted: false,
            active ? "page" : "false",
            () => Select(label.Id, "Filtered by " + label.Name),
            active
                ? "px-[15px] py-1.5 bg-surface-muted font-semibold text-foreground"
                : "px-[15px] py-1.5 font-normal text-secondary hover:text-foreground");
        return new Tooltip
        {
            Content = collapsed ? label.Name + " · " + count : null,
            Side = Side.Right,
            Children = [button],
        };
    }

    private void Select(string id, string status)
    {
        _selectedId.Value = id;
        _status.Value = status;
        FolderSelected?.Invoke(id);
    }

    private void HandleCompose()
    {
        _draftCount.Value++;
        _status.Value = "New draft created";
        OnCompose?.Invoke();
    }
}
