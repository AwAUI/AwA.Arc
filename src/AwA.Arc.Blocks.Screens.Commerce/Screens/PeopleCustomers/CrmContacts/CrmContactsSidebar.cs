using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI.Svg;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

public sealed partial class CrmContacts
{
    /// <summary>
    /// Workspace sidebar with Vela brand header, <c>⌘K</c> search input, primary navigation
    /// (People / Companies / Deals / Tasks), live Follow ups widget (overdue first), and signed-in user footer.
    /// Docked at &gt;= 900px and rendered as a slide-over sheet below 900px.
    /// </summary>
    private sealed partial class SidebarLeaf : Component
    {
        public CrmContacts Owner { get; set; } = null!;
        public State<int> Version { get; set; } = null!;
        public bool OverlayOnly { get; set; }

        protected override Node Build()
        {
            _ = Version.Value;
            var o = Owner;
            if (OverlayOnly && !o._sidebarOpenNarrow)
            {
                return new Div { Class = "hidden" };
            }

            var contacts = o.EffectiveContacts;
            int peopleCount = contacts.Count;
            int companyCount = o.BuildCompanySummaries().Count;
            int dealCount = o.CountAllDeals();
            int openTasksCount = o.CountOpenTasks();

            // Workspace header
            var headerChildren = new NodeList
            {
                new Div
                {
                    Class = "flex size-7 shrink-0 items-center justify-center rounded-[8px] bg-foreground text-background",
                    Children = [BlockParts.Glyph(CrmContactsIcons.VelaMark, "size-4")],
                },
                new Div
                {
                    Class = "flex flex-1 flex-col min-w-0",
                    Children =
                    [
                        new Span { Class = "text-[13px] font-semibold tracking-tight text-foreground truncate", Children = [new UIText(o.Workspace)] },
                        new Span { Class = "text-[11px] text-muted truncate", Children = [new UIText("Revenue CRM")] },
                    ],
                },
            };

            if (OverlayOnly)
            {
                var closeSheetBtn = new UIButton
                {
                    Class = "arc-crm-btn inline-flex size-7 shrink-0 items-center justify-center rounded-[7px] text-muted hover:bg-surface-muted hover:text-foreground cursor-pointer",
                    OnClick = _ => o.CloseNarrowSidebar(),
                    Children = [BlockParts.Glyph(ArcIcons.X, "size-3.5")],
                };
                closeSheetBtn.Attributes["type"] = "button";
                closeSheetBtn.Attributes["aria-label"] = "Close navigation";
                closeSheetBtn.Attributes["data-slot"] = "arc-crm-sidebar-close";
                headerChildren.Add(closeSheetBtn);
            }

            var wsHeader = new Div
            {
                Class = "flex items-center gap-2.5 border-b border-border-subtle px-3 py-2.5 shrink-0",
                Children = headerChildren,
            };

            // Search box with ⌘K hint (only bind primary search Ref on desktop sidebar unless overlay is active)
            Node trailing;
            if (o._searchQuery.Length > 0)
            {
                var clearBtn = new UIButton
                {
                    Class = "inline-flex size-5 items-center justify-center rounded-pill text-muted hover:bg-surface-muted hover:text-foreground cursor-pointer",
                    OnClick = _ => o.SetSearchQuery(""),
                    Children = [BlockParts.Glyph(ArcIcons.X, "size-3")],
                };
                clearBtn.Attributes["type"] = "button";
                clearBtn.Attributes["aria-label"] = "Clear search";
                clearBtn.Attributes["data-slot"] = "arc-crm-search-clear";
                trailing = clearBtn;
            }
            else
            {
                trailing = new Kbd { Text = "⌘K" };
            }

            var searchAttrs = new AttributeDictionary();
            searchAttrs["data-slot"] = OverlayOnly ? "arc-crm-search-overlay" : "arc-crm-search";
            searchAttrs["aria-label"] = "Search contacts";

            var searchInput = new Input
            {
                Value = o._searchQuery,
                ValueChanged = val => o.SetSearchQuery(val),
                Placeholder = "Search...",
                InputType = "search",
                Size = ControlSize.Small,
                Ref = OverlayOnly ? null : o._searchInputRef,
                Leading = BlockParts.Glyph(ArcIcons.Search, "size-3.5 shrink-0 text-muted pointer-events-none"),
                Trailing = trailing,
                Class = "h-8 text-xs rounded-[8px]",
                Rest = searchAttrs,
            };

            var searchWrap = new Div
            {
                Class = "px-2.5 pt-2.5 pb-1 shrink-0",
                Children = [searchInput],
            };

            // Navigation links
            var navRows = new NodeList
            {
                BuildNavButton("people", o.Title, ArcIcons.Users, peopleCount, o._activePage == "people", () => o.SetPage("people")),
                BuildNavButton("companies", "Companies", CrmContactsIcons.Building, companyCount, o._activePage == "companies", () => o.SetPage("companies")),
                BuildNavButton("deals", "Deals", ArcIcons.DollarSign, dealCount, o._activePage == "deals", () => o.SetPage("deals")),
                BuildNavButton("tasks", "Tasks", ArcIcons.ListTodo, openTasksCount, o._activePage == "tasks", () => o.SetPage("tasks")),
            };

            // Follow ups widget (open tasks ordered overdue first, clicking opens the linked person)
            var upcoming = o.GetUpcomingOpenTasks(maxCount: 5);
            var followUpNodes = new NodeList();
            if (upcoming.Count == 0)
            {
                followUpNodes.Add(new Div
                {
                    Class = "px-2 py-2 text-[11px] text-muted",
                    Children = [new UIText("All caught up.")],
                });
            }
            else
            {
                for (int i = 0; i < upcoming.Count; i++)
                {
                    var task = upcoming[i];
                    var person = o.FindContact(task.ContactId);
                    bool overdue = CrmFormatting.IsTaskOverdue(task, o.Today);
                    bool dueToday = CrmFormatting.IsTaskDueToday(task, o.Today);
                    string dueLabel = CrmFormatting.FormatDueLabel(task.Due, o.Today);
                    string personName = person?.Name ?? "Contact";

                    var itemBtn = new UIButton
                    {
                        Class = "group flex w-full flex-col gap-0.5 rounded-[8px] px-2 py-1.5 text-left hover:bg-surface-muted/80 cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                        OnClick = _ =>
                        {
                            o.OpenContactFromFollowUp(task.ContactId);
                            if (OverlayOnly) o.CloseNarrowSidebar();
                        },
                        Children =
                        [
                            new Div
                            {
                                Class = "flex w-full items-center justify-between gap-1.5 min-w-0",
                                Children =
                                [
                                    new Span { Class = "text-[11px] font-medium text-foreground truncate", Children = [new UIText(personName)] },
                                    new Span
                                    {
                                        Class = overdue
                                            ? "shrink-0 rounded-pill bg-danger-subtle px-1.5 py-0.5 text-[10px] font-medium text-danger tabular-nums"
                                            : dueToday
                                                ? "shrink-0 rounded-pill bg-warning-subtle px-1.5 py-0.5 text-[10px] font-medium text-warning tabular-nums"
                                                : "shrink-0 text-[10px] text-muted tabular-nums",
                                        Children = [new UIText(dueLabel)],
                                    },
                                ],
                            },
                            new Span { Class = "text-[11px] text-secondary truncate", Children = [new UIText(task.Title)] },
                        ],
                    };
                    itemBtn.Attributes["type"] = "button";
                    itemBtn.Attributes["data-slot"] = "arc-crm-followup-item";
                    itemBtn.Attributes["data-task-id"] = task.Id;
                    itemBtn.Attributes["data-contact-id"] = task.ContactId;
                    followUpNodes.Add(itemBtn);
                }
            }

            var viewAllTasksBtn = new UIButton
            {
                Class = "text-[11px] font-medium text-muted hover:text-foreground cursor-pointer",
                OnClick = _ => o.SetPage("tasks"),
                Children = [new UIText("View all")],
            };
            viewAllTasksBtn.Attributes["type"] = "button";

            var navBody = new Div
            {
                Class = "flex flex-1 flex-col gap-4 overflow-y-auto px-2.5 py-2.5 min-h-0",
                Children =
                [
                    new Div { Class = "flex flex-col gap-0.5", Children = navRows },
                    new Div
                    {
                        Class = "flex flex-col gap-1 border-t border-border-subtle pt-3",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex items-center justify-between px-2 pb-0.5",
                                Children =
                                [
                                    new Span { Class = "text-[11px] font-medium text-muted", Children = [new UIText("Follow ups")] },
                                    viewAllTasksBtn,
                                ],
                            },
                            new Div { Class = "flex flex-col gap-0.5", Children = followUpNodes },
                        ],
                    },
                ],
            };

            // Signed-in user footer
            string? userAvatar = o.ResolveOwnerAvatar(o.CurrentUser);
            var accountFooter = new Div
            {
                Class = "flex items-center gap-2.5 border-t border-border-subtle px-3 py-2.5 shrink-0",
                Children =
                [
                    new Avatar { Name = o.CurrentUser, Src = userAvatar, Size = ControlSize.Small, Class = "size-7 text-[11px]" },
                    new Div
                    {
                        Class = "flex flex-1 flex-col min-w-0",
                        Children =
                        [
                            new Span { Class = "text-xs font-medium text-foreground truncate", Children = [new UIText(o.CurrentUser)] },
                            new Span { Class = "text-[11px] text-muted truncate", Children = [new UIText(o.CurrentUserEmail)] },
                        ],
                    },
                ],
            };
            accountFooter.Attributes["data-slot"] = "arc-crm-account-footer";

            if (!OverlayOnly)
            {
                var aside = new Div
                {
                    Role = Role.Navigation,
                    AriaLabel = o.Workspace + " navigation",
                    Class = "hidden @[900px]:flex! w-[236px] shrink-0 flex-col border-r border-border-subtle bg-surface-muted/30 min-h-0 overflow-hidden",
                    Children = [wsHeader, searchWrap, navBody, accountFooter],
                };
                aside.Attributes["data-slot"] = "arc-crm-sidebar";
                return aside;
            }

            var drawer = new Div
            {
                Role = Role.Dialog,
                AriaLabel = o.Workspace + " navigation",
                Class = "arc-screen-drawer absolute top-0 left-0 bottom-0 flex w-[256px] max-w-[calc(100%-48px)] flex-col border-r border-border bg-surface-raised shadow-floating overflow-hidden",
                OnPointerDown = e => e.StopPropagation(),
                Children = [wsHeader, searchWrap, navBody, accountFooter],
            };
            drawer.Attributes["data-slot"] = "arc-crm-sidebar-overlay";

            var scrim = new Div
            {
                Class = "@[900px]:hidden! absolute inset-0 z-40 bg-scrim",
                OnPointerDown = _ => o.CloseNarrowSidebar(),
                Children = [drawer],
            };
            scrim.Attributes["data-slot"] = "arc-crm-sidebar-scrim";
            return scrim;
        }

        private static UIButton BuildNavButton(string pageId, string label, SvgDocument icon, int count, bool active, Action onClick)
        {
            var children = new NodeList
            {
                BlockParts.Glyph(icon, active ? "size-3.5 shrink-0 text-foreground" : "size-3.5 shrink-0 text-muted"),
                new Span { Class = "flex-1 truncate text-left", Children = [new UIText(label)] },
                new Span
                {
                    Class = active ? "text-[11px] font-medium text-foreground tabular-nums" : "text-[11px] text-muted tabular-nums",
                    Children = [new UIText(count.ToString(CultureInfo.InvariantCulture))],
                },
            };

            var btn = new UIButton
            {
                Class = BlockParts.Cn(
                    "arc-crm-btn flex h-8 w-full items-center gap-2 rounded-[8px] px-2.5 text-xs cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    active
                        ? "bg-surface text-foreground font-medium border border-border-subtle shadow-resting"
                        : "text-secondary hover:bg-surface-muted/80 hover:text-foreground border border-transparent"),
                OnClick = _ => onClick(),
                Children = children,
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["data-slot"] = "arc-crm-nav-item";
            btn.Attributes["data-page"] = pageId;
            btn.Attributes["aria-current"] = active ? "page" : null;
            return btn;
        }
    }
}
