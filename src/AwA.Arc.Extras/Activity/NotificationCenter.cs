using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI.Controls.Primitives;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>
/// Persistent, inbox-style notification center completely separate from transient <see cref="ToastStore"/> toasts.
/// Features customizable category tabs, unread badge count, optional bell popover trigger shell, pagination / load-more,
/// controlled read IDs, batch mark-read, clear-read, navigation callbacks, and empty/loading/error states.
/// 100% NativeAOT-safe.
/// </summary>
public sealed partial class NotificationCenter : Component
{
    private readonly State<HashSet<string>> _internalReadIds = new(() => new HashSet<string>(StringComparer.Ordinal));
    private readonly State<HashSet<string>> _clearedIds = new(() => new HashSet<string>(StringComparer.Ordinal));
    private readonly State<HashSet<string>> _selectedIds = new(() => new HashSet<string>(StringComparer.Ordinal));
    private readonly State<string> _activeCategory = new("all");
    private readonly State<bool> _unreadOnly = new(false);
    private readonly State<int> _visibleLimit = new(0);
    private readonly ControllableState<bool> _popoverOpen = new();

    // ---- Public Props ----

    /// <summary>Notification entries to display (newest first recommended).</summary>
    public IReadOnlyList<NotificationItem> Items { get; set; } = Array.Empty<NotificationItem>();

    /// <summary>Optional custom category tabs. Auto-derived from <see cref="Items"/> when null.</summary>
    public IReadOnlyList<NotificationCategory>? Categories { get; set; }

    /// <summary>Controlled set of read notification IDs. Leave null to manage read state internally.</summary>
    public IReadOnlyCollection<string>? ReadIds { get; set; }

    /// <summary>Invoked with the next read ID set whenever read state changes.</summary>
    public Action<IReadOnlySet<string>>? ReadIdsChanged { get; set; }

    /// <summary>Invoked when a single notification is marked read.</summary>
    public Action<string>? OnMarkRead { get; set; }

    /// <summary>Invoked when a batch of selected notifications is marked read.</summary>
    public Action<IReadOnlyList<string>>? OnMarkBatchRead { get; set; }

    /// <summary>Invoked when "Mark all read" is clicked.</summary>
    public Action? OnMarkAllRead { get; set; }

    /// <summary>Invoked when "Clear read" is clicked.</summary>
    public Action? OnClearRead { get; set; }

    /// <summary>Invoked when a notification item is clicked (navigate / open detail).</summary>
    public Action<NotificationItem>? OnItemClick { get; set; }

    /// <summary>Automatically marks an item as read when clicked (default true).</summary>
    public bool AutoMarkReadOnClick { get; set; } = true;

    /// <summary>Display mode: inline panel or bell trigger with floating <see cref="Popover"/>.</summary>
    public NotificationCenterMode Mode { get; set; } = NotificationCenterMode.Panel;

    /// <summary>Controlled open state when <see cref="Mode"/> is <see cref="NotificationCenterMode.Popover"/>.</summary>
    public bool? Open { get; set; }

    /// <summary>Initial uncontrolled popover open state.</summary>
    public bool DefaultOpen { get; set; }

    /// <summary>Invoked when the popover open state changes.</summary>
    public Action<bool>? OpenChanged { get; set; }

    /// <summary>Panel heading text (default <c>"Notifications"</c>).</summary>
    public string Title { get; set; } = "Notifications";

    /// <summary>Maximum unread badge count before capping to <c>"N+"</c> (default 99).</summary>
    public int MaxBadgeCount { get; set; } = 99;

    /// <summary>Optional page size for client-side load-more slicing (0 shows all items unless <see cref="HasMore"/> is set).</summary>
    public int PageSize { get; set; }

    /// <summary>Controlled flag indicating more server-side notifications are available.</summary>
    public bool HasMore { get; set; }

    /// <summary>True while loading additional pages via <see cref="OnLoadMore"/>.</summary>
    public bool LoadingMore { get; set; }

    /// <summary>Invoked when the user clicks "Load more".</summary>
    public Action? OnLoadMore { get; set; }

    /// <summary>Enables multi-select checkboxes for batch mark-read actions (default true).</summary>
    public bool AllowBatchSelection { get; set; } = true;

    /// <summary>Displays the initial loading state.</summary>
    public bool IsLoading { get; set; }

    /// <summary>Optional error message shown as an error state with retry hook.</summary>
    public string? ErrorMessage { get; set; }

    /// <summary>Invoked when clicking Retry in the error state.</summary>
    public Action? OnRetry { get; set; }

    /// <summary>Empty state message when no notifications match.</summary>
    public string EmptyText { get; set; } = "You're all caught up.";

    /// <summary>Popover placement side when <see cref="Mode"/> is <see cref="NotificationCenterMode.Popover"/>.</summary>
    public Side PopoverSide { get; set; } = Side.Bottom;

    /// <summary>Popover alignment when <see cref="Mode"/> is <see cref="NotificationCenterMode.Popover"/>.</summary>
    public PopperAlign PopoverAlign { get; set; } = PopperAlign.End;

    /// <summary>Additional Tailwind classes merged onto the root container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // ---- Build ----

    protected override Node Build()
    {
        var items = Items ?? Array.Empty<NotificationItem>();
        var effectiveRead = ResolveEffectiveReadSet(items);
        var cleared = _clearedIds.Value;
        var selected = _selectedIds.Value;
        string activeCat = _activeCategory.Value;
        bool unreadOnly = _unreadOnly.Value;

        // Visible universe (excluding cleared items only in uncontrolled mode)
        var liveItems = new List<NotificationItem>(items.Count);
        int unreadTotal = 0;
        int readTotal = 0;
        for (int i = 0; i < items.Count; i++)
        {
            var item = items[i];
            if (ReadIds is null && OnClearRead is null && cleared.Contains(item.Id))
            {
                continue;
            }
            liveItems.Add(item);
            if (effectiveRead.Contains(item.Id)) readTotal++;
            else unreadTotal++;
        }

        var panel = BuildPanel(liveItems, effectiveRead, selected, activeCat, unreadOnly, unreadTotal, readTotal);

        if (Mode == NotificationCenterMode.Popover)
        {
            bool isOpen = _popoverOpen.Sync(Open, DefaultOpen, OpenChanged);
            string badgeText = FormatBadge(unreadTotal);

            var triggerChildren = new NodeList(2)
            {
                ArcParts.Glyph(ArcIcons.Bell, "size-4 pointer-events-none"),
            };
            if (unreadTotal > 0)
            {
                var bellBadge = new UIText(badgeText)
                {
                    Class = "absolute -right-1 -top-1 inline-flex min-w-[1.1rem] items-center justify-center rounded-pill bg-danger px-1 text-[10px] font-semibold leading-4 tabular-nums text-white shadow-resting",
                };
                bellBadge.Attributes["data-slot"] = "arc-notification-badge";
                bellBadge.Attributes["aria-live"] = "polite";
                triggerChildren.Add(bellBadge);
            }

            var triggerBtn = new UIButton
            {
                Class = "relative inline-flex size-9 items-center justify-center rounded-control border border-border bg-surface text-foreground hover:bg-surface-muted transition-colors outline-none focus-visible:ring-2 focus-visible:ring-focus-ring cursor-pointer",
                Children = triggerChildren,
            };
            triggerBtn.Attributes["type"] = "button";
            triggerBtn.Attributes["aria-label"] = unreadTotal > 0
                ? string.Format(CultureInfo.InvariantCulture, "Notifications ({0} unread)", unreadTotal)
                : "Notifications";
            triggerBtn.Attributes["data-slot"] = "arc-notification-trigger";
            triggerBtn.Attributes["data-unread"] = unreadTotal.ToString(CultureInfo.InvariantCulture);

            var root = ArcParts.Style(
                new Div
                {
                    Children =
                    [
                        new Popover
                        {
                            Open = Open,
                            DefaultOpen = DefaultOpen,
                            OpenChanged = next => _popoverOpen.Set(next),
                            Children =
                            [
                                new PopoverTrigger { AsChild = true, Children = [triggerBtn] },
                                new PopoverContent
                                {
                                    Side = PopoverSide,
                                    Align = PopoverAlign,
                                    Class = "w-[min(24rem,calc(100vw-24px))] p-0 overflow-hidden",
                                    Children = [panel],
                                },
                            ],
                        },
                    ],
                },
                "arc-notification-center",
                "inline-flex",
                Class,
                Rest);
            root.Attributes["data-mode"] = "popover";
            root.Attributes["data-open"] = isOpen ? "true" : "false";
            root.Attributes["data-unread"] = unreadTotal.ToString(CultureInfo.InvariantCulture);
            return root;
        }

        var inlineRoot = ArcParts.Style(panel, "arc-notification-center", "flex w-full flex-col overflow-hidden rounded-panel border border-border bg-surface shadow-resting", Class, Rest);
        inlineRoot.Attributes["data-mode"] = "panel";
        inlineRoot.Attributes["data-unread"] = unreadTotal.ToString(CultureInfo.InvariantCulture);
        return inlineRoot;
    }

    private Div BuildPanel(
        List<NotificationItem> liveItems,
        HashSet<string> effectiveRead,
        HashSet<string> selected,
        string activeCat,
        bool unreadOnly,
        int unreadTotal,
        int readTotal)
    {
        var categories = BuildCategories(liveItems);

        // Filter by category & unread toggle
        var filtered = new List<NotificationItem>(liveItems.Count);
        for (int i = 0; i < liveItems.Count; i++)
        {
            var item = liveItems[i];
            if (!string.Equals(activeCat, "all", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(item.Category, activeCat, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }
            if (unreadOnly && effectiveRead.Contains(item.Id))
            {
                continue;
            }
            filtered.Add(item);
        }

        // Client-side pagination when PageSize > 0
        int limit = _visibleLimit.Value;
        int effectiveLimit = PageSize > 0 ? Math.Max(PageSize, limit) : filtered.Count;
        bool hasClientMore = PageSize > 0 && filtered.Count > effectiveLimit;
        int renderCount = hasClientMore ? effectiveLimit : filtered.Count;

        var panelChildren = new NodeList(5);

        // ---- Header ----
        var titleChildren = new NodeList(2)
        {
            new UIText(Title) { Class = "text-sm font-semibold text-foreground" },
        };
        if (unreadTotal > 0)
        {
            var badge = new UIText(FormatBadge(unreadTotal))
            {
                Class = "inline-flex min-w-[1.25rem] items-center justify-center rounded-pill bg-accent px-1.5 py-0.5 text-[11px] font-semibold leading-none tabular-nums text-accent-foreground",
            };
            badge.Attributes["data-slot"] = "arc-notification-badge";
            badge.Attributes["aria-live"] = "polite";
            titleChildren.Add(badge);
        }

        var headerActions = new NodeList(3);
        var unreadFilterBtn = new UIButton(unreadOnly ? "Unread" : "All status")
        {
            Class = ArcParts.Cn(
                "inline-flex h-6 items-center rounded-control border px-2 text-[11px] font-medium transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                unreadOnly
                    ? "border-accent bg-accent-subtle text-accent"
                    : "border-border bg-surface text-secondary hover:bg-surface-muted hover:text-foreground"),
            OnClick = _ => _unreadOnly.Value = !unreadOnly,
        };
        unreadFilterBtn.Attributes["type"] = "button";
        unreadFilterBtn.Attributes["aria-pressed"] = unreadOnly ? "true" : "false";
        unreadFilterBtn.Attributes["data-slot"] = "arc-notification-unread-toggle";
        headerActions.Add(unreadFilterBtn);

        var markAllBtn = new UIButton
        {
            Disabled = unreadTotal == 0,
            Class = "inline-flex h-6 items-center gap-1 rounded-control px-2 text-[11px] font-medium text-secondary hover:bg-surface-muted hover:text-foreground disabled:opacity-40 transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = _ => MarkAllRead(liveItems, effectiveRead),
            Children =
            [
                ArcParts.Glyph(ArcIcons.CheckCheck, "size-3.5 pointer-events-none"),
                new UIText("Mark all read"),
            ],
        };
        markAllBtn.Attributes["type"] = "button";
        markAllBtn.Attributes["data-slot"] = "arc-notification-mark-all";
        headerActions.Add(markAllBtn);

        var clearReadBtn = new UIButton("Clear read")
        {
            Disabled = readTotal == 0,
            Class = "inline-flex h-6 items-center rounded-control px-2 text-[11px] font-medium text-secondary hover:bg-surface-muted hover:text-danger disabled:opacity-40 transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = _ => ClearRead(liveItems, effectiveRead),
        };
        clearReadBtn.Attributes["type"] = "button";
        clearReadBtn.Attributes["data-slot"] = "arc-notification-clear-read";
        headerActions.Add(clearReadBtn);

        panelChildren.Add(new Div
        {
            Class = "flex flex-wrap items-center justify-between gap-2 border-b border-border px-4 py-3",
            Children =
            [
                new Div { Class = "flex items-center gap-2", Children = titleChildren },
                new Div { Class = "flex items-center gap-1", Children = headerActions },
            ],
        });

        // ---- Category Tabs ----
        if (categories.Count > 1)
        {
            var tabs = new NodeList(categories.Count + 1)
            {
                BuildCategoryTab("all", "All", unreadTotal, activeCat),
            };
            for (int i = 0; i < categories.Count; i++)
            {
                var cat = categories[i];
                int catUnread = 0;
                for (int j = 0; j < liveItems.Count; j++)
                {
                    if (string.Equals(liveItems[j].Category, cat.Id, StringComparison.OrdinalIgnoreCase)
                        && !effectiveRead.Contains(liveItems[j].Id))
                    {
                        catUnread++;
                    }
                }
                tabs.Add(BuildCategoryTab(cat.Id, cat.Label, catUnread, activeCat));
            }
            var tabList = new Div
            {
                Role = Role.TabList,
                AriaLabel = "Notification categories",
                Class = "flex items-center gap-1 overflow-x-auto border-b border-border-subtle px-3 py-1.5",
                Children = tabs,
            };
            tabList.Attributes["data-slot"] = "arc-notification-categories";
            panelChildren.Add(tabList);
        }

        // ---- Batch Selection Bar ----
        int selectedUnreadCount = 0;
        if (AllowBatchSelection && selected.Count > 0)
        {
            foreach (string id in selected)
            {
                if (!effectiveRead.Contains(id)) selectedUnreadCount++;
            }
            var batchBar = new Div
            {
                Class = "flex items-center justify-between gap-2 border-b border-border-subtle bg-accent-subtle/60 px-4 py-1.5",
                Children =
                [
                    new UIText(string.Format(CultureInfo.InvariantCulture, "{0} selected", selected.Count))
                    {
                        Class = "text-xs font-medium text-foreground tabular-nums",
                    },
                    new Div
                    {
                        Class = "flex items-center gap-1.5",
                        Children =
                        [
                            BuildBatchMarkButton(selected, effectiveRead, selectedUnreadCount),
                            BuildClearSelectionButton(),
                        ],
                    },
                ],
            };
            batchBar.Attributes["data-slot"] = "arc-notification-batch-bar";
            panelChildren.Add(batchBar);
        }

        // ---- Body (Loading / Error / Empty / List) ----
        if (IsLoading)
        {
            var loading = new Div
            {
                Role = Role.Status,
                Class = "flex flex-col items-center justify-center gap-2 px-4 py-10 text-center",
                Children =
                [
                    ArcParts.Glyph(ArcIcons.LoaderCircle, "size-5 text-accent animate-spin pointer-events-none"),
                    new UIText("Loading notifications...") { Class = "text-xs text-muted" },
                ],
            };
            loading.Attributes["aria-busy"] = "true";
            loading.Attributes["data-slot"] = "arc-notification-loading";
            panelChildren.Add(loading);
        }
        else if (!string.IsNullOrWhiteSpace(ErrorMessage))
        {
            var errChildren = new NodeList(3)
            {
                ArcParts.Glyph(ArcIcons.TriangleAlert, "size-5 text-danger pointer-events-none"),
                new UIText(ErrorMessage!) { Class = "text-xs font-medium text-danger" },
            };
            if (OnRetry is not null)
            {
                var retryBtn = new UIButton("Retry")
                {
                    Class = "mt-1 inline-flex h-7 items-center rounded-control border border-border bg-surface px-3 text-xs font-medium text-foreground hover:bg-surface-muted transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    OnClick = _ => OnRetry?.Invoke(),
                };
                retryBtn.Attributes["type"] = "button";
                retryBtn.Attributes["data-slot"] = "arc-notification-retry";
                errChildren.Add(retryBtn);
            }
            var errorBox = new Div
            {
                Role = Role.Alert,
                Class = "flex flex-col items-center justify-center gap-1.5 px-4 py-8 text-center",
                Children = errChildren,
            };
            errorBox.Attributes["data-slot"] = "arc-notification-error";
            panelChildren.Add(errorBox);
        }
        else if (renderCount == 0)
        {
            var empty = new Div
            {
                Class = "flex flex-col items-center justify-center gap-1.5 px-4 py-10 text-center",
                Children =
                [
                    ArcParts.Glyph(ArcIcons.BellOff, "size-6 text-muted pointer-events-none"),
                    new UIText(unreadOnly ? "No unread notifications." : EmptyText)
                    {
                        Class = "text-xs font-medium text-muted",
                    },
                ],
            };
            empty.Attributes["data-slot"] = "arc-notification-empty";
            panelChildren.Add(empty);
        }
        else
        {
            var rows = new NodeList(renderCount);
            for (int i = 0; i < renderCount; i++)
            {
                var item = filtered[i];
                bool isRead = effectiveRead.Contains(item.Id);
                bool isSelected = selected.Contains(item.Id);
                rows.Add(BuildNotificationRow(item, isRead, isSelected, effectiveRead));
            }
            var list = new Div
            {
                Role = Role.List,
                AriaLabel = Title,
                Class = "flex flex-col divide-y divide-border-subtle",
                Children = rows,
            };
            list.Attributes["data-slot"] = "arc-notification-list";
            panelChildren.Add(list);
        }

        // ---- Footer Pagination / Load More ----
        if ((HasMore || hasClientMore) && !IsLoading && string.IsNullOrWhiteSpace(ErrorMessage))
        {
            var loadMoreBtn = new UIButton(LoadingMore ? "Loading..." : "Load more")
            {
                Disabled = LoadingMore,
                Class = "inline-flex h-8 w-full items-center justify-center rounded-control border border-border bg-surface text-xs font-medium text-foreground hover:bg-surface-muted disabled:opacity-50 transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                OnClick = _ =>
                {
                    if (hasClientMore && PageSize > 0)
                    {
                        _visibleLimit.Value = effectiveLimit + PageSize;
                    }
                    OnLoadMore?.Invoke();
                },
            };
            loadMoreBtn.Attributes["type"] = "button";
            loadMoreBtn.Attributes["data-slot"] = "arc-notification-load-more";
            panelChildren.Add(new Div
            {
                Class = "border-t border-border-subtle px-3 py-2",
                Children = [loadMoreBtn],
            });
        }

        return new Div
        {
            Role = Role.Region,
            AriaLabel = Title,
            Class = "flex w-full flex-col",
            Children = panelChildren,
        };
    }

    private UIButton BuildCategoryTab(string id, string label, int unreadCount, string activeCat)
    {
        bool active = string.Equals(id, activeCat, StringComparison.OrdinalIgnoreCase);
        var children = new NodeList(2) { new UIText(label) };
        if (unreadCount > 0)
        {
            children.Add(new UIText(unreadCount.ToString(CultureInfo.InvariantCulture))
            {
                Class = ArcParts.Cn(
                    "inline-flex min-w-[1rem] items-center justify-center rounded-pill px-1 text-[10px] tabular-nums",
                    active ? "bg-accent text-accent-foreground" : "bg-surface-muted text-muted"),
            });
        }
        var tab = new UIButton
        {
            Role = Role.Tab,
            Class = ArcParts.Cn(
                "inline-flex h-7 shrink-0 items-center gap-1.5 rounded-control px-2.5 text-xs font-medium transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                active ? "bg-surface-muted text-foreground" : "text-secondary hover:bg-surface-muted/60 hover:text-foreground"),
            OnClick = _ => _activeCategory.Value = id,
            Children = children,
        };
        tab.Attributes["type"] = "button";
        tab.Attributes["aria-selected"] = active ? "true" : "false";
        tab.Attributes["data-slot"] = "arc-notification-category-tab";
        tab.Attributes["data-category"] = id;
        return tab;
    }

    private UIButton BuildBatchMarkButton(HashSet<string> selected, HashSet<string> effectiveRead, int selectedUnreadCount)
    {
        var btn = new UIButton("Mark read")
        {
            Disabled = selectedUnreadCount == 0,
            Class = "inline-flex h-6 items-center rounded-control bg-accent px-2 text-[11px] font-medium text-accent-foreground hover:bg-accent-strong disabled:opacity-45 transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = _ => MarkBatchRead(selected, effectiveRead),
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["data-slot"] = "arc-notification-batch-mark-read";
        return btn;
    }

    private UIButton BuildClearSelectionButton()
    {
        var btn = new UIButton("Cancel")
        {
            Class = "inline-flex h-6 items-center rounded-control px-2 text-[11px] font-medium text-secondary hover:bg-surface hover:text-foreground transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = _ => _selectedIds.Value = new HashSet<string>(StringComparer.Ordinal),
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["data-slot"] = "arc-notification-batch-cancel";
        return btn;
    }

    private Node BuildNotificationRow(NotificationItem item, bool isRead, bool isSelected, HashSet<string> effectiveRead)
    {
        string iconClass = item.Severity switch
        {
            NotificationSeverity.Success => "bg-success-subtle text-success",
            NotificationSeverity.Warning => "bg-warning-subtle text-warning",
            NotificationSeverity.Danger => "bg-danger-subtle text-danger",
            _ => "bg-accent-subtle text-accent",
        };
        var iconDoc = item.Icon ?? item.Severity switch
        {
            NotificationSeverity.Success => ArcIcons.CircleCheck,
            NotificationSeverity.Warning => ArcIcons.TriangleAlert,
            NotificationSeverity.Danger => ArcIcons.CircleX,
            _ => ArcIcons.Info,
        };

        var rowChildren = new NodeList(4);

        if (AllowBatchSelection)
        {
            var cb = new UIButton
            {
                Role = Role.CheckBox,
                Class = ArcParts.Cn(
                    "mt-0.5 inline-flex size-4 shrink-0 items-center justify-center rounded-[4px] border transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    isSelected ? "border-accent bg-accent text-accent-foreground" : "border-border-strong bg-surface hover:border-accent"),
                OnClick = e =>
                {
                    e.StopPropagation();
                    ToggleSelected(item.Id);
                },
                Children = isSelected ? [ArcParts.Glyph(ArcIcons.Check, "size-3 pointer-events-none")] : [],
            };
            cb.Attributes["type"] = "button";
            cb.Attributes["aria-checked"] = isSelected ? "true" : "false";
            cb.Attributes["aria-label"] = "Select " + item.Title;
            cb.Attributes["data-slot"] = "arc-notification-select";
            rowChildren.Add(cb);
        }

        rowChildren.Add(new Div
        {
            Class = ArcParts.Cn("flex size-8 shrink-0 items-center justify-center rounded-pill", iconClass),
            Children = [ArcParts.Glyph(iconDoc, "size-4 pointer-events-none")],
        });

        var titleRowChildren = new NodeList(2)
        {
            new UIText(item.Title)
            {
                Class = ArcParts.Cn("min-w-0 flex-1 truncate text-xs", isRead ? "font-medium text-secondary" : "font-semibold text-foreground"),
            },
        };
        if (!isRead)
        {
            var dot = new Div { Class = "size-2 shrink-0 rounded-full bg-accent" };
            dot.Attributes["aria-label"] = "Unread";
            dot.Attributes["data-slot"] = "arc-notification-unread-dot";
            titleRowChildren.Add(dot);
        }

        var contentChildren = new NodeList(3)
        {
            new Div { Class = "flex items-center gap-2", Children = titleRowChildren },
        };
        if (!string.IsNullOrWhiteSpace(item.Body))
        {
            contentChildren.Add(new UIText(item.Body!) { Class = "text-xs leading-snug text-secondary" });
        }
        var metaParts = new NodeList(3);
        if (!string.IsNullOrWhiteSpace(item.Actor))
        {
            metaParts.Add(new UIText(item.Actor!) { Class = "text-[11px] font-medium text-muted" });
        }
        if (!string.IsNullOrWhiteSpace(item.Timestamp))
        {
            metaParts.Add(new UIText(item.Timestamp!) { Class = "text-[11px] text-muted tabular-nums" });
        }
        if (!string.IsNullOrWhiteSpace(item.ActionLabel))
        {
            metaParts.Add(new UIText(item.ActionLabel!) { Class = "text-[11px] font-medium text-accent" });
        }
        if (metaParts.Count > 0)
        {
            contentChildren.Add(new Div { Class = "flex flex-wrap items-center gap-2 pt-0.5", Children = metaParts });
        }

        rowChildren.Add(new Div { Class = "flex min-w-0 flex-1 flex-col gap-0.5", Children = contentChildren });

        if (!isRead)
        {
            var markBtn = ArcParts.IconButton(
                ArcIcons.Check,
                "Mark read: " + item.Title,
                e =>
                {
                    e.StopPropagation();
                    MarkSingleRead(item.Id, effectiveRead);
                },
                "size-6 shrink-0");
            markBtn.Attributes["data-slot"] = "arc-notification-mark-read";
            rowChildren.Add(markBtn);
        }

        var row = new Div
        {
            Key = item.Id,
            Role = Role.ListItem,
            TabIndex = 0,
            Class = ArcParts.Cn(
                "flex items-start gap-2.5 px-4 py-3 transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-inset focus-visible:ring-focus-ring",
                isRead ? "bg-surface hover:bg-surface-muted/60" : "bg-accent-subtle/25 hover:bg-accent-subtle/45"),
            OnClick = _ => HandleItemClick(item, isRead, effectiveRead),
            OnKeyDown = e =>
            {
                if (e.Key is "Enter" or " ")
                {
                    e.PreventDefault();
                    HandleItemClick(item, isRead, effectiveRead);
                }
            },
            Children = rowChildren,
        };
        row.Attributes["data-slot"] = "arc-notification-item";
        row.Attributes["data-id"] = item.Id;
        row.Attributes["data-read"] = isRead ? "true" : "false";
        row.Attributes["data-category"] = item.Category;
        return row;
    }

    // ---- State Helpers ----

    private HashSet<string> ResolveEffectiveReadSet(IReadOnlyList<NotificationItem> items)
    {
        var set = new HashSet<string>(StringComparer.Ordinal);
        if (ReadIds is not null)
        {
            foreach (string id in ReadIds)
            {
                set.Add(id);
            }
            return set;
        }

        for (int i = 0; i < items.Count; i++)
        {
            if (items[i].IsRead) set.Add(items[i].Id);
        }
        var internalSet = _internalReadIds.Value;
        foreach (string id in internalSet)
        {
            set.Add(id);
        }
        return set;
    }

    private List<NotificationCategory> BuildCategories(List<NotificationItem> liveItems)
    {
        if (Categories is { Count: > 0 })
        {
            return new List<NotificationCategory>(Categories);
        }
        var list = new List<NotificationCategory>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < liveItems.Count; i++)
        {
            string cat = string.IsNullOrWhiteSpace(liveItems[i].Category) ? "general" : liveItems[i].Category;
            if (seen.Add(cat))
            {
                string label = char.ToUpperInvariant(cat[0]) + cat[1..];
                list.Add(new NotificationCategory(cat, label));
            }
        }
        return list;
    }

    private void ToggleSelected(string id)
    {
        var next = new HashSet<string>(_selectedIds.Peek(), StringComparer.Ordinal);
        if (!next.Add(id)) next.Remove(id);
        _selectedIds.Value = next;
    }

    private void HandleItemClick(NotificationItem item, bool isRead, HashSet<string> effectiveRead)
    {
        if (AutoMarkReadOnClick && !isRead)
        {
            MarkSingleRead(item.Id, effectiveRead);
        }
        OnItemClick?.Invoke(item);
    }

    private void MarkSingleRead(string id, HashSet<string> effectiveRead)
    {
        if (effectiveRead.Contains(id)) return;
        var next = new HashSet<string>(effectiveRead, StringComparer.Ordinal) { id };
        if (ReadIds is null)
        {
            var internalNext = new HashSet<string>(_internalReadIds.Peek(), StringComparer.Ordinal) { id };
            _internalReadIds.Value = internalNext;
        }
        ReadIdsChanged?.Invoke(next);
        OnMarkRead?.Invoke(id);
    }

    private void MarkBatchRead(HashSet<string> selected, HashSet<string> effectiveRead)
    {
        var newlyRead = new List<string>(selected.Count);
        var next = new HashSet<string>(effectiveRead, StringComparer.Ordinal);
        foreach (string id in selected)
        {
            if (next.Add(id))
            {
                newlyRead.Add(id);
            }
        }
        _selectedIds.Value = new HashSet<string>(StringComparer.Ordinal);
        if (newlyRead.Count == 0) return;

        if (ReadIds is null)
        {
            var internalNext = new HashSet<string>(_internalReadIds.Peek(), StringComparer.Ordinal);
            for (int i = 0; i < newlyRead.Count; i++) internalNext.Add(newlyRead[i]);
            _internalReadIds.Value = internalNext;
        }
        ReadIdsChanged?.Invoke(next);
        OnMarkBatchRead?.Invoke(newlyRead);
    }

    private void MarkAllRead(List<NotificationItem> liveItems, HashSet<string> effectiveRead)
    {
        var next = new HashSet<string>(effectiveRead, StringComparer.Ordinal);
        for (int i = 0; i < liveItems.Count; i++)
        {
            next.Add(liveItems[i].Id);
        }
        _selectedIds.Value = new HashSet<string>(StringComparer.Ordinal);
        if (ReadIds is null)
        {
            _internalReadIds.Value = next;
        }
        ReadIdsChanged?.Invoke(next);
        OnMarkAllRead?.Invoke();
    }

    private void ClearRead(List<NotificationItem> liveItems, HashSet<string> effectiveRead)
    {
        if (ReadIds is null && OnClearRead is null)
        {
            var nextCleared = new HashSet<string>(_clearedIds.Peek(), StringComparer.Ordinal);
            for (int i = 0; i < liveItems.Count; i++)
            {
                if (effectiveRead.Contains(liveItems[i].Id))
                {
                    nextCleared.Add(liveItems[i].Id);
                }
            }
            _clearedIds.Value = nextCleared;
        }
        _selectedIds.Value = new HashSet<string>(StringComparer.Ordinal);
        OnClearRead?.Invoke();
    }

    private string FormatBadge(int unreadCount)
    {
        int cap = Math.Max(1, MaxBadgeCount);
        return unreadCount > cap
            ? cap.ToString(CultureInfo.InvariantCulture) + "+"
            : unreadCount.ToString(CultureInfo.InvariantCulture);
    }
}
