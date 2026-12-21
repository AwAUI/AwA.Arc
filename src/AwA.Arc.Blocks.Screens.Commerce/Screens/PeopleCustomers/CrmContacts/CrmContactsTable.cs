using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Platform;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

public sealed partial class CrmContacts
{
    /// <summary>Top header bar with responsive menu button, breadcrumbs, record-sheet toggle, and New person CTA.</summary>
    private sealed partial class HeaderLeaf : Component
    {
        public CrmContacts Owner { get; set; } = null!;
        public State<int> Version { get; set; } = null!;

        protected override Node Build()
        {
            _ = Version.Value;
            var o = Owner;

            var menuBtn = new UIButton
            {
                Class = "arc-crm-btn inline-flex @[900px]:hidden! size-8 shrink-0 items-center justify-center rounded-[8px] border border-border bg-surface text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                OnClick = _ => o.ToggleNarrowSidebar(),
                Children = [BlockParts.Glyph(ArcIcons.Menu, "size-4")],
            };
            menuBtn.Attributes["type"] = "button";
            menuBtn.Attributes["aria-label"] = "Open navigation menu";
            menuBtn.Attributes["data-slot"] = "arc-crm-menu-btn";

            string pageTitle = o._activePage switch
            {
                "companies" => "Companies",
                "deals" => "Deals",
                "tasks" => "Tasks",
                _ => o.Title,
            };

            var wsCrumb = new UIButton
            {
                Class = "text-xs text-muted hover:text-foreground cursor-pointer bg-transparent border-0 p-0 whitespace-nowrap",
                OnClick = _ => o.SetPage("people"),
                Children = [new UIText(o.Workspace)],
            };
            wsCrumb.Attributes["type"] = "button";

            int headerCount = o._activePage switch
            {
                "companies" => o.BuildCompanySummaries().Count,
                "deals" => o.CountAllDeals(),
                "tasks" => o.CountOpenTasks(),
                _ => o.GetFilteredContacts().Count,
            };

            var titleRow = new Div
            {
                Class = "flex items-center gap-2 min-w-0",
                Children =
                [
                    new Span { Class = "text-[15px] font-semibold tracking-tight text-foreground truncate", Children = [new UIText(pageTitle)] },
                    new AnimatedCounter
                    {
                        Value = headerCount,
                        Format = "N0",
                        CultureName = o.Locale,
                        Class = "rounded-pill bg-surface-muted px-2 py-0.5 text-[11px] font-medium text-secondary tabular-nums",
                    },
                ],
            };

            var crumbs = new Div
            {
                Class = "hidden @[600px]:flex! items-center gap-1.5 text-[11px] text-muted min-w-0",
                Children =
                [
                    wsCrumb,
                    BlockParts.Glyph(ArcIcons.ChevronRight, "size-3 text-muted shrink-0"),
                    new Span { Class = "truncate text-secondary", Children = [new UIText(pageTitle)] },
                ],
            };

            var rightChildren = new NodeList();

            // Record sheet trigger on < 1080px
            var openRecordBtn = new UIButton
            {
                Class = "arc-crm-btn inline-flex @[1080px]:hidden! h-8 items-center gap-1.5 rounded-[8px] border border-border bg-surface px-2.5 text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring shrink-0",
                OnClick = _ => o.OpenRecordSheet(),
                Children =
                [
                    BlockParts.Glyph(ArcIcons.PanelRight, "size-3.5 shrink-0"),
                    new Span { Class = "hidden @[600px]:inline! whitespace-nowrap", Children = [new UIText("Record")] },
                ],
            };
            openRecordBtn.Attributes["type"] = "button";
            openRecordBtn.Attributes["aria-label"] = "Open selected contact record";
            openRecordBtn.Attributes["data-slot"] = "arc-crm-open-record-btn";
            rightChildren.Add(openRecordBtn);

            // New person CTA (icon-only below 600px)
            var newPersonBtn = new UIButton
            {
                Class = "arc-crm-btn inline-flex h-8 items-center justify-center gap-1.5 rounded-[8px] border border-foreground bg-foreground px-2 @[600px]:px-3! text-xs font-medium text-background hover:opacity-90 cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring shrink-0",
                OnClick = _ => o.OpenNewPersonModal(),
                Children =
                [
                    BlockParts.Glyph(ArcIcons.Plus, "size-3.5 shrink-0"),
                    new Span { Class = "hidden @[600px]:inline! whitespace-nowrap", Children = [new UIText("New person")] },
                ],
            };
            newPersonBtn.Attributes["type"] = "button";
            newPersonBtn.Attributes["aria-label"] = "New person";
            newPersonBtn.Attributes["data-slot"] = "arc-crm-new-person-btn";
            rightChildren.Add(newPersonBtn);

            var topBar = new Div
            {
                Class = "flex items-center justify-between gap-3 border-b border-border-subtle bg-surface px-3.5 py-2.5 shrink-0 min-w-0",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-2.5 min-w-0",
                        Children =
                        [
                            menuBtn,
                            new Div { Class = "flex flex-col min-w-0", Children = [crumbs, titleRow] },
                        ],
                    },
                    new Div { Class = "flex items-center gap-1.5 shrink-0", Children = rightChildren },
                ],
            };
            topBar.Attributes["data-slot"] = "arc-crm-header";

            var headerNodes = new NodeList { topBar };

            // Saved views bar with gliding morph underline on the People page
            if (o._activePage == "people")
            {
                var allContacts = o.EffectiveContacts;
                int allCount = allContacts.Count;
                int mineCount = 0;
                int starredCount = 0;
                int coldCount = 0;
                for (int i = 0; i < allContacts.Count; i++)
                {
                    var c = allContacts[i];
                    if (string.Equals(c.Owner, o.CurrentUser, StringComparison.OrdinalIgnoreCase)) mineCount++;
                    if (c.Starred) starredCount++;
                    if (CrmFormatting.IsGoingCold(c, o.Today)) coldCount++;
                }

                var viewTabs = new CrmGlidingTabs
                {
                    Items =
                    [
                        new("all", "All", allCount),
                        new("mine", "My contacts", mineCount),
                        new("starred", "Favorites", starredCount),
                        new("cold", "Going cold", coldCount),
                    ],
                    ActiveValue = o._activeView,
                    OnSelect = v => o.SetView(v),
                    GetMotionLevel = () => o.EffectiveMotionLevel,
                    SlotPrefix = "arc-crm-view",
                    AriaLabel = "Saved views",
                    Class = "w-full px-3.5 overflow-x-auto bg-surface",
                };
                headerNodes.Add(viewTabs);
            }

            return new Div { Class = "flex flex-col shrink-0 min-w-0", Children = headerNodes };
        }
    }

    /// <summary>
    /// Single-slot crossfading toolbar on the People page: switches smoothly between Filter bar
    /// and Bulk Action bar inside the exact same vertical height so checking rows never shifts the table.
    /// </summary>
    private sealed partial class ToolbarLeaf : Component
    {
        public CrmContacts Owner { get; set; } = null!;
        public State<int> Version { get; set; } = null!;

        protected override Node Build()
        {
            _ = Version.Value;
            var o = Owner;
            if (o._activePage != "people")
            {
                return new Div { Class = "hidden" };
            }

            int checkedCount = o._checkedIds.Count;
            bool hasSelection = checkedCount > 0;

            // --- Filter Bar ---
            var filterItems = new NodeList();

            string statusLabel = o._statusFilter == "all" ? "Status" : "Status: " + o._statusFilter;
            var statusBtn = BuildMenuTrigger(
                "arc-crm-filter-status",
                statusLabel,
                ArcIcons.Filter,
                active: o._statusFilter != "all",
                open: o._openMenu == "status",
                triggerRef: o._statusFilterTriggerRef,
                onClick: () => o.ToggleMenu("status"));
            filterItems.Add(statusBtn);

            string ownerLabel = o._ownerFilter == "all" ? "Owner" : "Owner: " + o._ownerFilter;
            var ownerBtn = BuildMenuTrigger(
                "arc-crm-filter-owner",
                ownerLabel,
                ArcIcons.User,
                active: o._ownerFilter != "all",
                open: o._openMenu == "owner",
                triggerRef: o._ownerFilterTriggerRef,
                onClick: () => o.ToggleMenu("owner"));
            filterItems.Add(ownerBtn);

            var propsBtn = BuildMenuTrigger(
                "arc-crm-filter-columns",
                "Properties",
                ArcIcons.SlidersHorizontal,
                active: o._hiddenColumns.Count > 0,
                open: o._openMenu == "columns",
                triggerRef: o._columnsTriggerRef,
                onClick: () => o.ToggleMenu("columns"));
            filterItems.Add(propsBtn);

            if (o.HasActiveFilters)
            {
                var clearBtn = new UIButton
                {
                    Class = "arc-crm-btn inline-flex h-7 shrink-0 items-center gap-1 rounded-[7px] px-2 text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
                    OnClick = _ => o.ClearFilters(),
                    Children = [BlockParts.Glyph(ArcIcons.X, "size-3"), new UIText("Reset")],
                };
                clearBtn.Attributes["type"] = "button";
                clearBtn.Attributes["data-slot"] = "arc-crm-filter-reset";
                filterItems.Add(clearBtn);
            }

            var filterBar = new Div
            {
                Role = Role.Toolbar,
                AriaLabel = "Table filters",
                Class = BlockParts.Cn(
                    "arc-crm-bar-slot absolute inset-0 flex items-center justify-between gap-2 px-3.5 overflow-x-auto",
                    hasSelection ? "opacity-0 pointer-events-none" : "opacity-100 pointer-events-auto"),
                Children =
                [
                    new Div { Class = "flex items-center gap-1.5 shrink-0", Children = filterItems },
                    new Span
                    {
                        Class = "hidden @[600px]:inline! text-[11px] text-muted tabular-nums whitespace-nowrap shrink-0",
                        Children = [new UIText(o.GetFilteredContacts().Count.ToString(CultureInfo.InvariantCulture) + " shown")],
                    },
                ],
            };
            filterBar.Attributes["data-slot"] = "arc-crm-filter-bar";
            filterBar.Attributes["aria-hidden"] = hasSelection ? "true" : "false";

            // --- Bulk Action Bar (occupies the exact same vertical slot) ---
            var bulkStatusBtn = BuildMenuTrigger(
                "arc-crm-bulk-status",
                "Set status",
                ArcIcons.Tag,
                active: false,
                open: o._openMenu == "bulk-status",
                triggerRef: o._bulkStatusTriggerRef,
                onClick: () => o.ToggleMenu("bulk-status"));

            var bulkOwnerBtn = BuildMenuTrigger(
                "arc-crm-bulk-owner",
                "Assign owner",
                ArcIcons.User,
                active: false,
                open: o._openMenu == "bulk-owner",
                triggerRef: o._bulkOwnerTriggerRef,
                onClick: () => o.ToggleMenu("bulk-owner"));

            var copyCsvBtn = new UIButton
            {
                Class = "arc-crm-btn inline-flex h-7 shrink-0 items-center gap-1.5 rounded-[7px] border border-border bg-surface px-2.5 text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
                OnClick = _ => o.CopyCheckedAsCsv(),
                Children = [BlockParts.Glyph(ArcIcons.Copy, "size-3.5"), new UIText("Copy CSV")],
            };
            copyCsvBtn.Attributes["type"] = "button";
            copyCsvBtn.Attributes["data-slot"] = "arc-crm-bulk-csv";

            var deleteBtn = new UIButton
            {
                Class = "arc-crm-btn inline-flex h-7 shrink-0 items-center gap-1.5 rounded-[7px] border border-danger/30 bg-danger-subtle px-2.5 text-xs font-medium text-danger hover:opacity-90 cursor-pointer",
                OnClick = _ => o.DeleteCheckedContacts(),
                Children = [BlockParts.Glyph(ArcIcons.Trash2, "size-3.5"), new UIText("Delete")],
            };
            deleteBtn.Attributes["type"] = "button";
            deleteBtn.Attributes["data-slot"] = "arc-crm-bulk-delete";

            var clearSelBtn = new UIButton
            {
                Class = "arc-crm-btn inline-flex size-7 shrink-0 items-center justify-center rounded-[7px] text-muted hover:bg-surface-muted hover:text-foreground cursor-pointer",
                OnClick = _ => o.ClearCheckedRows(),
                Children = [BlockParts.Glyph(ArcIcons.X, "size-3.5")],
            };
            clearSelBtn.Attributes["type"] = "button";
            clearSelBtn.Attributes["aria-label"] = "Clear selection";
            clearSelBtn.Attributes["data-slot"] = "arc-crm-bulk-clear";

            var bulkBar = new Div
            {
                Role = Role.Toolbar,
                AriaLabel = "Bulk actions",
                Class = BlockParts.Cn(
                    "arc-crm-bar-slot absolute inset-0 flex items-center justify-between gap-2 bg-surface-muted/40 px-3.5 overflow-x-auto",
                    hasSelection ? "opacity-100 pointer-events-auto" : "opacity-0 pointer-events-none"),
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-1.5 shrink-0",
                        Children =
                        [
                            new Span
                            {
                                Class = "mr-1 inline-flex h-6 items-center rounded-pill bg-foreground px-2 text-[11px] font-semibold text-background tabular-nums whitespace-nowrap",
                                Children = [new UIText(checkedCount.ToString(CultureInfo.InvariantCulture) + " selected")],
                            },
                            bulkStatusBtn,
                            bulkOwnerBtn,
                            copyCsvBtn,
                            deleteBtn,
                        ],
                    },
                    clearSelBtn,
                ],
            };
            bulkBar.Attributes["data-slot"] = "arc-crm-bulk-bar";
            bulkBar.Attributes["aria-hidden"] = hasSelection ? "false" : "true";

            var slot = new Div
            {
                Class = "relative h-11 shrink-0 border-b border-border-subtle bg-surface overflow-hidden",
                Children = [filterBar, bulkBar],
            };
            slot.Attributes["data-slot"] = "arc-crm-toolbar-slot";

            // Render active menu outside scrollers (layer right below toolbar)
            var wrapperChildren = new NodeList { slot };
            Node? menuPopover = BuildActiveToolbarMenu(o);
            if (menuPopover is not null)
            {
                wrapperChildren.Add(menuPopover);
            }

            return new Div { Class = "relative shrink-0 z-20", Children = wrapperChildren };
        }

        private static UIButton BuildMenuTrigger(string slot, string label, AwAUI.Svg.SvgDocument icon, bool active, bool open, Ref<Element> triggerRef, Action onClick)
        {
            var btn = new UIButton
            {
                Ref = triggerRef,
                Class = BlockParts.Cn(
                    "inline-flex h-7 shrink-0 items-center gap-1.5 rounded-[7px] border px-2.5 text-xs font-medium cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring transition-colors",
                    active || open
                        ? "border-border-strong bg-surface-muted text-foreground"
                        : "border-border bg-surface text-secondary hover:bg-surface-muted/60 hover:text-foreground"),
                OnClick = _ => onClick(),
                Children =
                [
                    BlockParts.Glyph(icon, "size-3.5 shrink-0"),
                    new Span { Class = "whitespace-nowrap", Children = [new UIText(label)] },
                    BlockParts.Glyph(ArcIcons.ChevronDown, "size-3 shrink-0 text-muted"),
                ],
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["data-slot"] = slot;
            btn.Attributes["aria-haspopup"] = "menu";
            btn.Attributes["aria-expanded"] = open ? "true" : "false";
            return btn;
        }

        private static Node? BuildActiveToolbarMenu(CrmContacts o)
        {
            string? menu = o._openMenu;
            if (string.IsNullOrEmpty(menu)) return null;

            var items = new NodeList();
            string title = "";

            if (menu == "status")
            {
                title = "Filter by status";
                items.Add(BuildRadioMenuItem("All statuses", o._statusFilter == "all", () => o.SetStatusFilter("all"), "arc-crm-menu-status-all"));
                for (int i = 0; i < CrmContactsSampleData.AllStatuses.Length; i++)
                {
                    string st = CrmContactsSampleData.AllStatuses[i];
                    items.Add(BuildRadioMenuItem(st, string.Equals(o._statusFilter, st, StringComparison.OrdinalIgnoreCase), () => o.SetStatusFilter(st), "arc-crm-menu-status-" + st.ToLowerInvariant().Replace(' ', '-')));
                }
            }
            else if (menu == "owner")
            {
                title = "Filter by owner";
                items.Add(BuildRadioMenuItem("All owners", o._ownerFilter == "all", () => o.SetOwnerFilter("all"), "arc-crm-menu-owner-all"));
                var owners = o.EffectiveOwners;
                for (int i = 0; i < owners.Count; i++)
                {
                    string name = owners[i].Name;
                    items.Add(BuildRadioMenuItem(name, string.Equals(o._ownerFilter, name, StringComparison.OrdinalIgnoreCase), () => o.SetOwnerFilter(name), "arc-crm-menu-owner-item", name));
                }
            }
            else if (menu == "columns")
            {
                title = "Visible properties";
                for (int i = 0; i < s_columns.Length; i++)
                {
                    var col = s_columns[i];
                    if (col.AlwaysVisible) continue;
                    string colId = col.Id;
                    bool visible = !o._hiddenColumns.Contains(colId);
                    items.Add(BuildCheckboxMenuItem(col.Label, visible, () => o.ToggleColumnVisibility(colId), "arc-crm-menu-col-" + colId));
                }
            }
            else if (menu == "bulk-status")
            {
                title = "Change status for selected";
                for (int i = 0; i < CrmContactsSampleData.AllStatuses.Length; i++)
                {
                    string st = CrmContactsSampleData.AllStatuses[i];
                    items.Add(BuildActionMenuItem(st, CrmContactsIcons.StatusIcon(st), () => o.BulkSetStatus(st), "arc-crm-bulk-status-" + st.ToLowerInvariant().Replace(' ', '-')));
                }
            }
            else if (menu == "bulk-owner")
            {
                title = "Assign owner for selected";
                var owners = o.EffectiveOwners;
                for (int i = 0; i < owners.Count; i++)
                {
                    string name = owners[i].Name;
                    items.Add(BuildActionMenuItem(name, ArcIcons.User, () => o.BulkSetOwner(name), "arc-crm-bulk-owner-item", name));
                }
            }
            else
            {
                return null;
            }

            var popover = new Div
            {
                Role = Role.Menu,
                AriaLabel = title,
                Class = "arc-crm-menu absolute top-12 left-3.5 z-30 flex min-w-[208px] flex-col gap-0.5 rounded-[10px] border border-border bg-surface-raised p-1.5 shadow-floating",
                Children =
                [
                    new Span { Class = "px-2 py-1 text-[11px] font-medium text-muted", Children = [new UIText(title)] },
                    new Div { Class = "flex flex-col gap-0.5", Children = items },
                ],
            };
            popover.Attributes["data-slot"] = "arc-crm-toolbar-menu";
            popover.Attributes["data-menu"] = menu;
            return popover;
        }

        private static UIButton BuildRadioMenuItem(string label, bool selected, Action onSelect, string slot, string? dataValue = null)
        {
            var btn = new UIButton
            {
                Class = "flex h-7 w-full items-center justify-between gap-2 rounded-[6px] px-2 text-xs text-foreground hover:bg-surface-muted cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                OnClick = _ => onSelect(),
                Children =
                [
                    new Span { Class = "truncate", Children = [new UIText(label)] },
                    selected ? BlockParts.Glyph(ArcIcons.Check, "size-3.5 text-foreground shrink-0") : new Span { Class = "size-3.5 shrink-0" },
                ],
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["role"] = "menuitemradio";
            btn.Attributes["aria-checked"] = selected ? "true" : "false";
            btn.Attributes["data-slot"] = slot;
            if (dataValue is not null) btn.Attributes["data-value"] = dataValue;
            return btn;
        }

        private static UIButton BuildCheckboxMenuItem(string label, bool isChecked, Action onToggle, string slot)
        {
            var btn = new UIButton
            {
                Class = "flex h-7 w-full items-center justify-between gap-2 rounded-[6px] px-2 text-xs text-foreground hover:bg-surface-muted cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                OnClick = _ => onToggle(),
                Children =
                [
                    new Span { Class = "truncate", Children = [new UIText(label)] },
                    isChecked ? BlockParts.Glyph(ArcIcons.Check, "size-3.5 text-foreground shrink-0") : new Span { Class = "size-3.5 shrink-0" },
                ],
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["role"] = "menuitemcheckbox";
            btn.Attributes["aria-checked"] = isChecked ? "true" : "false";
            btn.Attributes["data-slot"] = slot;
            return btn;
        }

        private static UIButton BuildActionMenuItem(string label, AwAUI.Svg.SvgDocument icon, Action onSelect, string slot, string? dataValue = null)
        {
            var btn = new UIButton
            {
                Role = Role.MenuItem,
                Class = "flex h-7 w-full items-center gap-2 rounded-[6px] px-2 text-xs text-foreground hover:bg-surface-muted cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                OnClick = _ => onSelect(),
                Children =
                [
                    BlockParts.Glyph(icon, "size-3.5 text-secondary shrink-0"),
                    new Span { Class = "truncate", Children = [new UIText(label)] },
                ],
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["data-slot"] = slot;
            if (dataValue is not null) btn.Attributes["data-value"] = dataValue;
            return btn;
        }
    }

    /// <summary>
    /// Dense interactive People table with sortable &amp; resizable columns, row checkboxes,
    /// favorites stars, inline status/owner pickers, keyboard grid navigation, and compact
    /// two-line mobile rows below 600px.
    /// </summary>
    private sealed partial class PeopleTableLeaf : Component
    {
        public CrmContacts Owner { get; set; } = null!;
        public State<int> Version { get; set; } = null!;

        protected override Node Build()
        {
            _ = Version.Value;
            var o = Owner;
            if (o._activePage != "people")
            {
                return new Div { Class = "hidden" };
            }

            var rows = o.GetFilteredContacts();
            string? selectedId = o.EffectiveSelectedId;
            string? focusedId = o._focusedContactId ?? selectedId;

            if (rows.Count == 0)
            {
                var resetBtn = new UIButton
                {
                    Class = "arc-crm-btn mt-2 inline-flex h-8 items-center justify-center rounded-[8px] border border-border bg-surface px-3 text-xs font-medium text-foreground hover:bg-surface-muted cursor-pointer",
                    OnClick = _ => o.ClearFilters(),
                    Children = [new UIText("Clear filters")],
                };
                resetBtn.Attributes["type"] = "button";
                resetBtn.Attributes["data-slot"] = "arc-crm-empty-reset";

                var empty = new Div
                {
                    Class = "flex flex-1 flex-col items-center justify-center gap-1.5 p-8 text-center",
                    Children =
                    [
                        BlockParts.Glyph(ArcIcons.Users, "size-5 text-muted"),
                        new Div { Class = "text-sm font-medium text-foreground", Children = [new UIText("No matching people")] },
                        new Div { Class = "max-w-[300px] text-xs text-muted", Children = [new UIText("Adjust the view, search query, or status and owner filters to see records.")] },
                        resetBtn,
                    ],
                };
                empty.Attributes["data-slot"] = "arc-crm-empty";
                return empty;
            }

            // Determine visible columns
            var visibleCols = new List<CrmColumnDef>(s_columns.Length);
            for (int i = 0; i < s_columns.Length; i++)
            {
                var col = s_columns[i];
                if (col.AlwaysVisible || !o._hiddenColumns.Contains(col.Id))
                {
                    visibleCols.Add(col);
                }
            }

            // Compute check-all state
            int checkedInView = 0;
            for (int i = 0; i < rows.Count; i++)
            {
                if (o._checkedIds.Contains(rows[i].Id)) checkedInView++;
            }
            bool allChecked = rows.Count > 0 && checkedInView == rows.Count;
            bool someChecked = checkedInView > 0 && !allChecked;

            // --- Table Header Row (>= 600px) ---
            var selectAllBtn = BuildCheckboxControl(
                checkedState: allChecked,
                indeterminate: someChecked,
                ariaLabel: "Select all people",
                slot: "arc-crm-select-all",
                contactId: null,
                onClick: () => o.ToggleSelectAllVisible(rows));

            var headerCells = new NodeList
            {
                new Div
                {
                    Class = "flex w-[34px] shrink-0 items-center justify-center",
                    Children = [selectAllBtn],
                },
                new Div { Class = "w-[26px] shrink-0" },
            };

            for (int c = 0; c < visibleCols.Count; c++)
            {
                var col = visibleCols[c];
                int width = o.GetColumnWidth(col.Id);
                bool isSorted = string.Equals(o._sortKey, col.SortKey, StringComparison.Ordinal);
                string ariaSort = !isSorted ? "none" : (o._sortDir > 0 ? "ascending" : "descending");

                var sortChildren = new NodeList
                {
                    new Span { Class = "truncate", Children = [new UIText(col.Label)] },
                };
                if (isSorted)
                {
                    sortChildren.Add(BlockParts.Glyph(o._sortDir > 0 ? ArcIcons.ArrowUp : ArcIcons.ArrowDown, "size-3 shrink-0 text-foreground"));
                }
                else if (col.SortKey is not null)
                {
                    sortChildren.Add(BlockParts.Glyph(ArcIcons.ArrowUpDown, "size-3 shrink-0 text-muted opacity-50"));
                }

                string colId = col.Id;
                string? sortKey = col.SortKey;
                var sortBtn = new UIButton
                {
                    Class = "flex flex-1 min-w-0 items-center gap-1 text-left text-[11px] font-medium text-muted hover:text-foreground cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring rounded-[4px] py-0.5",
                    OnClick = _ =>
                    {
                        if (sortKey is not null) o.ToggleSort(sortKey);
                    },
                    Children = sortChildren,
                };
                sortBtn.Attributes["type"] = "button";
                sortBtn.Attributes["data-slot"] = "arc-crm-sort-" + colId;

                var resizeHandle = new Div
                {
                    Role = Role.Separator,
                    TabIndex = 0,
                    AriaLabel = "Resize " + col.Label + " column",
                    Class = "flex h-5 w-2 shrink-0 items-center justify-center cursor-col-resize select-none group outline-none focus-visible:ring-1 focus-visible:ring-focus-ring",
                    OnPointerDown = e => o.BeginColumnResize(colId, e),
                    OnPointerMove = e => o.MoveColumnResize(e),
                    OnPointerUp = e => o.EndColumnResize(e),
                    OnKeyDown = e =>
                    {
                        if (e.Key == "ArrowLeft")
                        {
                            e.PreventDefault();
                            e.StopPropagation();
                            o.AdjustColumnWidth(colId, -16);
                        }
                        else if (e.Key == "ArrowRight")
                        {
                            e.PreventDefault();
                            e.StopPropagation();
                            o.AdjustColumnWidth(colId, 16);
                        }
                    },
                    Children = [new Span { Class = "h-3.5 w-px bg-border group-hover:bg-foreground transition-colors" }],
                };
                resizeHandle.Attributes["data-slot"] = "arc-crm-col-resize";
                resizeHandle.Attributes["data-col"] = colId;
                resizeHandle.Attributes["aria-orientation"] = "vertical";
                resizeHandle.Attributes["aria-valuenow"] = width.ToString(CultureInfo.InvariantCulture);
                resizeHandle.Attributes["aria-valuemin"] = col.MinWidth.ToString(CultureInfo.InvariantCulture);
                resizeHandle.Attributes["aria-valuemax"] = col.MaxWidth.ToString(CultureInfo.InvariantCulture);

                var th = new Div
                {
                    Class = BlockParts.Cn(
                        "flex shrink-0 items-center gap-1 px-2 min-w-0",
                        colId == "name" ? "sticky left-0 z-10 bg-surface-muted/95" : null),
                    Style = "width: " + width.ToString(CultureInfo.InvariantCulture) + "px;",
                    Children = [sortBtn, resizeHandle],
                };
                th.Attributes["role"] = "columnheader";
                th.Attributes["aria-sort"] = ariaSort;
                th.Attributes["data-col"] = colId;
                headerCells.Add(th);
            }

            var headerRow = new Div
            {
                Role = Role.Row,
                Class = "hidden @[600px]:flex! sticky top-0 z-10 h-9 min-w-max items-center border-b border-border-subtle bg-surface-muted/70 px-2",
                Children = headerCells,
            };
            headerRow.Attributes["data-slot"] = "arc-crm-table-header";

            // --- Data Rows ---
            var rowNodes = new NodeList(rows.Count + 1) { headerRow };
            int wonStageIdx = Math.Max(0, o.Stages.Count - 1);

            for (int r = 0; r < rows.Count; r++)
            {
                var contact = rows[r];
                string cId = contact.Id;
                bool isChecked = o._checkedIds.Contains(cId);
                bool isCurrent = string.Equals(selectedId, cId, StringComparison.Ordinal);
                bool isFocused = string.Equals(focusedId, cId, StringComparison.Ordinal);
                bool isCold = CrmFormatting.IsGoingCold(contact, o.Today);
                decimal pipeline = CrmFormatting.ContactPipelineTotal(contact);
                string relDate = CrmFormatting.FormatRelativeDay(contact.LastContactAt, o.Today, contact.LastContact);

                // Desktop/Tablet wide cells (>= 600px)
                var checkCell = new Div
                {
                    Class = "flex w-[34px] shrink-0 items-center justify-center",
                    Children = [BuildCheckboxControl(isChecked, false, "Select " + contact.Name, "arc-crm-row-check", cId, () => o.ToggleRowChecked(cId))],
                };
                checkCell.Attributes["role"] = "gridcell";

                var starCell = new Div
                {
                    Class = "flex w-[26px] shrink-0 items-center justify-center",
                    Children = [BuildStarButton(contact.Starred, contact.Name, cId, () => o.ToggleStarred(cId))],
                };
                starCell.Attributes["role"] = "gridcell";

                var desktopCells = new NodeList { checkCell, starCell };

                for (int c = 0; c < visibleCols.Count; c++)
                {
                    var col = visibleCols[c];
                    int width = o.GetColumnWidth(col.Id);
                    Node cellContent = col.Id switch
                    {
                        "name" => new Div
                        {
                            Class = "flex items-center gap-2 min-w-0",
                            Children =
                            [
                                new Avatar { Name = contact.Name, Src = contact.Avatar, Size = ControlSize.Small, Class = "size-6 text-[10px]" },
                                new Div
                                {
                                    Class = "flex flex-col min-w-0",
                                    Children =
                                    [
                                        new Span { Class = "text-xs font-medium text-foreground truncate leading-tight", Children = [new UIText(contact.Name)] },
                                        new Span { Class = "text-[11px] text-muted truncate leading-tight", Children = [new UIText(contact.Role)] },
                                    ],
                                },
                            ],
                        },
                        "company" => new Div
                        {
                            Class = "flex items-center gap-2 min-w-0",
                            Children =
                            [
                                CrmContactsIcons.CompanyMark(contact.Brand, contact.Company, "size-4"),
                                new Span
                                {
                                    Class = string.IsNullOrWhiteSpace(contact.Company)
                                        ? "text-xs text-muted italic truncate"
                                        : "text-xs text-foreground truncate",
                                    Children = [new UIText(CrmFormatting.DisplayCompany(contact.Company))],
                                },
                            ],
                        },
                        "status" => BuildStatusCellButton(contact.Tag, cId, () => o.CycleOrOpenRowStatus(cId)),
                        "owner" => new Div
                        {
                            Class = "flex items-center gap-1.5 min-w-0",
                            Children =
                            [
                                new Avatar { Name = contact.Owner, Src = o.ResolveOwnerAvatar(contact.Owner), Size = ControlSize.Small, Class = "size-5 text-[9px]" },
                                new Span { Class = "text-xs text-secondary truncate", Children = [new UIText(contact.Owner)] },
                            ],
                        },
                        "pipeline" => BuildPipelineCell(contact, pipeline, wonStageIdx, o.Currency, o.Locale),
                        "lastContact" => new Div
                        {
                            Class = "flex items-center gap-1.5 min-w-0",
                            Children = isCold
                                ?
                                [
                                    new Span { Class = "text-xs text-warning font-medium tabular-nums whitespace-nowrap", Children = [new UIText(relDate)] },
                                    new Span { Class = "inline-flex items-center gap-0.5 rounded-pill bg-warning-subtle px-1.5 py-0.5 text-[10px] font-medium text-warning whitespace-nowrap", Children = [new UIText("Going cold")] },
                                ]
                                :
                                [
                                    new Span { Class = "text-xs text-secondary tabular-nums whitespace-nowrap", Children = [new UIText(relDate)] },
                                ],
                        },
                        "source" => BuildSourceCell(contact.Source),
                        _ => new Span(),
                    };

                    var cellDiv = new Div
                    {
                        Class = BlockParts.Cn(
                            "flex shrink-0 items-center px-2 min-w-0 overflow-hidden",
                            col.Id == "name" ? (isCurrent ? "sticky left-0 z-[5] bg-surface-muted" : "sticky left-0 z-[5] bg-surface") : null),
                        Style = "width: " + width.ToString(CultureInfo.InvariantCulture) + "px;",
                        Children = [cellContent],
                    };
                    cellDiv.Attributes["role"] = "gridcell";
                    desktopCells.Add(cellDiv);
                }

                var desktopRowInner = new Div
                {
                    Class = "hidden @[600px]:flex! h-[46px] min-w-max items-center px-2",
                    Children = desktopCells,
                };

                // Compact two-line mobile row (< 600px)
                var mobileLine2 = new NodeList
                {
                    CrmContactsIcons.CompanyMark(contact.Brand, contact.Company, "size-3.5"),
                    new Span { Class = "text-[11px] text-secondary truncate", Children = [new UIText(CrmFormatting.DisplayCompany(contact.Company))] },
                    BuildStatusBadge(contact.Tag),
                };
                if (isCold)
                {
                    mobileLine2.Add(new Span
                    {
                        Class = "rounded-pill bg-warning-subtle px-1.5 py-0.5 text-[10px] font-medium text-warning whitespace-nowrap",
                        Children = [new UIText("Going cold")],
                    });
                }

                var mobileRowInner = new Div
                {
                    Class = "flex @[600px]:hidden! w-full items-start gap-2.5 px-3 py-2.5 min-w-0",
                    Children =
                    [
                        new Div { Class = "pt-0.5 shrink-0", Children = [BuildCheckboxControl(isChecked, false, "Select " + contact.Name, "arc-crm-row-check-mobile", cId, () => o.ToggleRowChecked(cId))] },
                        new Avatar { Name = contact.Name, Src = contact.Avatar, Size = ControlSize.Small, Class = "size-7 text-[10px] shrink-0" },
                        new Div
                        {
                            Class = "flex flex-1 flex-col gap-1 min-w-0",
                            Children =
                            [
                                new Div
                                {
                                    Class = "flex items-center justify-between gap-2 min-w-0",
                                    Children =
                                    [
                                        new Span { Class = "text-xs font-medium text-foreground truncate", Children = [new UIText(contact.Name)] },
                                        BuildStarButton(contact.Starred, contact.Name, cId, () => o.ToggleStarred(cId)),
                                    ],
                                },
                                new Div { Class = "flex items-center gap-1.5 flex-wrap min-w-0", Children = mobileLine2 },
                            ],
                        },
                    ],
                };
                mobileRowInner.Attributes["data-slot"] = "arc-crm-row-compact";

                var rowEl = new Div
                {
                    Key = cId,
                    Id = "crm-row-" + cId,
                    Role = Role.Row,
                    Class = BlockParts.Cn(
                        "border-b border-border-subtle cursor-pointer select-none",
                        isCurrent
                            ? "bg-surface-muted"
                            : isChecked
                                ? "bg-accent-subtle/35 hover:bg-surface-muted/70"
                                : "bg-surface hover:bg-surface-muted/50",
                        isFocused ? "ring-1 ring-inset ring-focus-ring/40" : null),
                    OnClick = _ =>
                    {
                        BlockFocusModality.MarkPointer();
                        o.SelectContact(cId, openSheetOnNarrow: true);
                    },
                    Children = [desktopRowInner, mobileRowInner],
                };
                rowEl.Attributes["data-slot"] = "arc-crm-row";
                rowEl.Attributes["data-contact-id"] = cId;
                rowEl.Attributes["aria-selected"] = isChecked ? "true" : "false";
                if (isCurrent) rowEl.Attributes["aria-current"] = "true";
                rowNodes.Add(rowEl);
            }

            var grid = new Div
            {
                Ref = o._gridRef,
                Role = Role.Grid,
                TabIndex = 0,
                AriaLabel = o.Title + " table",
                Class = "flex-1 min-w-0 min-h-0 overflow-auto bg-surface outline-none focus-visible:ring-2 focus-visible:ring-inset focus-visible:ring-focus-ring",
                OnKeyDown = e => o.HandleGridKeyDown(e),
                Children = rowNodes,
            };
            grid.Attributes["data-slot"] = "arc-crm-grid";
            if (!string.IsNullOrEmpty(focusedId))
            {
                grid.Attributes["aria-activedescendant"] = "crm-row-" + focusedId;
            }
            return grid;
        }

        private static UIButton BuildCheckboxControl(bool checkedState, bool indeterminate, string ariaLabel, string slot, string? contactId, Action onClick)
        {
            Node? glyph = checkedState
                ? BlockParts.Glyph(ArcIcons.Check, "size-2.5 text-background")
                : indeterminate
                    ? BlockParts.Glyph(ArcIcons.Minus, "size-2.5 text-background")
                    : null;

            var btn = new UIButton
            {
                Role = Role.CheckBox,
                Class = BlockParts.Cn(
                    "inline-flex size-4 items-center justify-center rounded-[4px] border cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    checkedState || indeterminate
                        ? "border-foreground bg-foreground"
                        : "border-border-strong bg-surface hover:border-foreground"),
                OnClick = e =>
                {
                    e.StopPropagation();
                    onClick();
                },
                Children = glyph is not null ? [glyph] : new NodeList(),
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["aria-label"] = ariaLabel;
            btn.Attributes["aria-checked"] = indeterminate ? "mixed" : (checkedState ? "true" : "false");
            btn.Attributes["data-slot"] = slot;
            if (contactId is not null) btn.Attributes["data-contact-id"] = contactId;
            return btn;
        }

        private static UIButton BuildStarButton(bool starred, string name, string contactId, Action onClick)
        {
            var btn = new UIButton
            {
                Class = BlockParts.Cn(
                    "arc-crm-btn inline-flex size-6 items-center justify-center rounded-[6px] cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    starred ? "text-warning" : "text-muted hover:text-foreground"),
                OnClick = e =>
                {
                    e.StopPropagation();
                    onClick();
                },
                Children = [BlockParts.Glyph(starred ? CrmContactsIcons.StarFilled : ArcIcons.Star, "size-3.5")],
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["aria-label"] = starred ? "Remove " + name + " from favorites" : "Add " + name + " to favorites";
            btn.Attributes["aria-pressed"] = starred ? "true" : "false";
            btn.Attributes["data-slot"] = "arc-crm-star";
            btn.Attributes["data-contact-id"] = contactId;
            return btn;
        }

        private static UIButton BuildStatusCellButton(string tag, string contactId, Action onClick)
        {
            var btn = new UIButton
            {
                Class = "inline-flex items-center cursor-pointer bg-transparent border-0 p-0 outline-none focus-visible:ring-2 focus-visible:ring-focus-ring rounded-pill",
                OnClick = e =>
                {
                    e.StopPropagation();
                    onClick();
                },
                Children = [BuildStatusBadge(tag)],
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["aria-label"] = "Status: " + tag;
            btn.Attributes["data-slot"] = "arc-crm-row-status";
            btn.Attributes["data-contact-id"] = contactId;
            return btn;
        }

        private static Node BuildPipelineCell(CrmContact contact, decimal total, int wonStageIdx, string currency, string locale)
        {
            if (contact.Deals.Count == 0)
            {
                return new Span { Class = "text-xs text-muted", Children = [new UIText("—")] };
            }

            var dots = new NodeList();
            for (int i = 0; i < contact.Deals.Count && i < 3; i++)
            {
                bool won = contact.Deals[i].Stage >= wonStageIdx;
                dots.Add(new Span { Class = won ? "size-1.5 rounded-pill bg-success" : "size-1.5 rounded-pill bg-accent" });
            }

            return new Div
            {
                Class = "flex items-center gap-2 min-w-0",
                Children =
                [
                    new Span
                    {
                        Class = "text-xs font-medium text-foreground tabular-nums whitespace-nowrap",
                        Children = [new UIText(CrmFormatting.FormatMoney(total, currency, locale))],
                    },
                    new Div { Class = "flex items-center gap-1 shrink-0", Children = dots },
                ],
            };
        }

        private static Node BuildSourceCell(string? source)
        {
            if (string.IsNullOrWhiteSpace(source))
            {
                return new Span { Class = "text-xs text-muted", Children = [new UIText("—")] };
            }
            var children = new NodeList();
            if (CrmContactsIcons.IsLinkedInSource(source))
            {
                children.Add(BlockParts.Glyph(CrmContactsIcons.BrandLinkedIn, "size-3.5 shrink-0"));
            }
            children.Add(new Span { Class = "text-xs text-secondary truncate", Children = [new UIText(source)] });
            return new Div { Class = "flex items-center gap-1.5 min-w-0", Children = children };
        }
    }

    internal static Span BuildStatusBadge(string tag)
    {
        string toneClass = (tag ?? "").Trim().ToLowerInvariant() switch
        {
            "customer" => "bg-success-subtle text-success border-success/20",
            "lead" => "bg-accent-subtle text-accent border-accent/20",
            "partner" => "bg-surface-muted text-foreground border-border",
            "at risk" => "bg-danger-subtle text-danger border-danger/20",
            _ => "bg-surface-muted text-secondary border-border",
        };

        var badge = new Span
        {
            Class = BlockParts.Cn("inline-flex items-center gap-1 rounded-pill border px-2 py-0.5 text-[11px] font-medium whitespace-nowrap leading-none", toneClass),
            Children =
            [
                BlockParts.Glyph(CrmContactsIcons.StatusIcon(tag), "size-3 shrink-0"),
                new UIText(tag ?? "Unknown"),
            ],
        };
        badge.Attributes["data-slot"] = "arc-crm-status-badge";
        badge.Attributes["data-status"] = tag ?? "";
        return badge;
    }
}
