using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Project page header with breadcrumb, title, actions, compact/expanded toggle, and section tabs with live counts.</summary>
public sealed partial class PageHeader : Component
{
    public sealed record HeaderTab(string Id, string Label, int Count);

    private readonly State<string> _activeTab = new("overview");
    private readonly State<bool> _compact = new(false);
    private readonly State<int> _issueCount = new(18);
    private readonly State<bool> _starred = new(true);
    private readonly State<string?> _notice = new((string?)null);
    private IDisposable? _noticeTimer;

    public IReadOnlyList<string> Breadcrumbs { get; set; } = ["Workspace", "Core Platform", "Arc Design System"];
    public string Title { get; set; } = "Arc Design System";
    public string Subtitle { get; set; } = "Cross-platform UI primitives, tokens, and application blocks for AwAUI.";
    public IReadOnlyList<HeaderTab> SectionTabs { get; set; } = DefaultTabs();
    public Action<string>? TabChanged { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    private static IReadOnlyList<HeaderTab> DefaultTabs() =>
    [
        new("overview", "Overview", 0),
        new("issues", "Issues", 18),
        new("releases", "Releases", 6),
        new("team", "Contributors", 12),
        new("settings", "Settings", 0),
    ];

    protected override void OnUnmount()
    {
        _noticeTimer?.Dispose();
        _noticeTimer = null;
    }

    /// <summary>Shows a result in place of the contributors, then gives them their place back.</summary>
    private void ShowNotice(string text)
    {
        _notice.Value = text;
        _noticeTimer?.Dispose();
        _noticeTimer = Root?.Clock?.Schedule(TimeSpan.FromMilliseconds(2400), () =>
        {
            _noticeTimer = null;
            if (IsMounted) _notice.Value = null;
        });
    }

    protected override Node Build()
    {
        bool compact = _compact.Value;
        string activeTab = _activeTab.Value;
        bool starred = _starred.Value;
        int issues = _issueCount.Value;

        var body = new NodeList();

        // Breadcrumb bar
        if (!compact && Breadcrumbs is { Count: > 0 })
        {
            var crumbs = new NodeList();
            for (int i = 0; i < Breadcrumbs.Count; i++)
            {
                if (i > 0)
                {
                    crumbs.Add(BlockParts.Glyph(ArcIcons.ChevronRight, "size-3 text-muted"));
                }
                bool last = i == Breadcrumbs.Count - 1;
                crumbs.Add(new Span
                {
                    Class = last ? "text-xs font-medium text-foreground" : "text-xs text-muted",
                    Children = [new UIText(Breadcrumbs[i])],
                });
            }
            body.Add(new Div { Class = "flex items-center gap-1.5 px-5 pt-4 pb-1 flex-wrap", Children = crumbs });
        }

        // Title & Actions row
        var titleBlock = new NodeList
        {
            new Div
            {
                Class = "flex items-center gap-2.5 flex-wrap",
                Children =
                [
                    new Div
                    {
                        Class = BlockParts.Cn("font-semibold tracking-tight text-foreground", compact ? "text-base" : "text-xl"),
                        Children = [new UIText(Title)],
                    },
                    new Badge { Variant = BadgeVariant.Success, ShowDot = true, Children = [new UIText("v2.4 Live")] },
                ],
            },
        };
        if (!compact)
        {
            titleBlock.Add(new Div { Class = "text-xs text-secondary leading-relaxed max-w-xl", Children = [new UIText(Subtitle)] });
        }

        var actions = new Div
        {
            Class = "flex items-center gap-2 flex-wrap",
            Children =
            [
                new ArcButton
                {
                    Variant = ButtonVariant.Ghost,
                    Size = ControlSize.Small,
                    OnClick = _ => _compact.Value = !compact,
                    Children =
                    [
                        BlockParts.Glyph(compact ? ArcIcons.Maximize2 : ArcIcons.Minimize2, "size-3.5"),
                        new UIText(compact ? "Expand" : "Compact"),
                    ],
                },
                new ArcButton
                {
                    Variant = ButtonVariant.Secondary,
                    Size = ControlSize.Small,
                    OnClick = _ =>
                    {
                        _starred.Value = !starred;
                        ShowNotice(!starred ? "Starred project" : "Removed star");
                    },
                    Children =
                    [
                        BlockParts.Glyph(ArcIcons.Star, BlockParts.Cn("size-3.5", starred ? "text-warning" : "text-muted")),
                        new UIText(starred ? "Starred" : "Star"),
                    ],
                },
                new ArcButton
                {
                    Variant = ButtonVariant.Primary,
                    Size = ControlSize.Small,
                    OnClick = _ =>
                    {
                        _issueCount.Value = issues + 1;
                        _activeTab.Value = "issues";
                        ShowNotice("Created issue #" + (issues + 1).ToString(CultureInfo.InvariantCulture));
                    },
                    Children = [BlockParts.Glyph(ArcIcons.Plus, "size-3.5"), new UIText("New issue")],
                },
            ],
        };

        body.Add(new Div
        {
            Class = BlockParts.Cn("flex items-start justify-between gap-4 px-5 flex-wrap", compact ? "py-3 items-center" : "py-3.5"),
            Children =
            [
                new Div { Class = "flex flex-col gap-1 min-w-0", Children = titleBlock },
                actions,
            ],
        });

        // Section tabs with live rolling counts
        var tabRow = new NodeList();
        foreach (var t in SectionTabs ?? Array.Empty<HeaderTab>())
        {
            bool isSelected = string.Equals(t.Id, activeTab, StringComparison.Ordinal);
            int count = string.Equals(t.Id, "issues", StringComparison.Ordinal) ? issues : t.Count;
            string tid = t.Id;

            var tabChildren = new NodeList { new UIText(t.Label) };
            if (count > 0)
            {
                tabChildren.Add(new Span
                {
                    Class = BlockParts.Cn(
                        "rounded-pill px-1.5 py-0.5 text-[11px] font-semibold tabular-nums",
                        isSelected ? "bg-accent-subtle text-accent" : "bg-surface-muted text-muted"),
                    Children = [new AnimatedCounter { Key = "cnt-" + tid, Value = count, UseRollingDigits = true }],
                });
            }

            var btn = new UIButton
            {
                Class = BlockParts.Cn(
                    "inline-flex items-center gap-1.5 border-b-2 px-3 py-2.5 text-xs font-medium cursor-pointer transition-colors outline-none",
                    isSelected ? "border-accent text-foreground" : "border-transparent text-secondary hover:text-foreground"),
                OnClick = _ =>
                {
                    _activeTab.Value = tid;
                    TabChanged?.Invoke(tid);
                },
                Children = tabChildren,
            };
            btn.Attributes["type"] = "button";
            tabRow.Add(btn);
        }

        body.Add(new Div
        {
            Class = "flex items-center justify-between gap-3 border-t border-border-subtle px-3 flex-wrap",
            Children =
            [
                new Div { Class = "flex items-center gap-1 flex-wrap", Children = tabRow },
                !string.IsNullOrEmpty(_notice.Value)
                    ? new Span { Class = "px-2 text-xs font-medium text-success", Children = [new UIText(_notice.Value)] }
                    : new AvatarGroup
                    {
                        Size = ControlSize.Small,
                        Max = 3,
                        Items = [("Maya Lin", null), ("Devon Brooks", null), ("Priya Nair", null), ("Alex Rivera", null)],
                    },
            ],
        });

        body.Add(new BlockAnnouncer { Message = _notice.Value });

        return BlockParts.Shell("arc-block-page-header", Class, Rest, body);
    }
}
