using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Platform;
using AwAUI.UI;
using ArcTextarea = AwA.Arc.Textarea;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

public sealed partial class CrmContacts
{
    /// <summary>
    /// Right-side person record panel: docked and edge-resizable at &gt;= 1080px,
    /// slide-over sheet below 1080px. Includes quick actions, editable Status &amp; Owner,
    /// gliding section tabs (Overview / Timeline / Deals / Notes), interactive deal stage
    /// tracks, day-grouped activity timeline, and note composer with <c>⌘Enter</c>.
    /// </summary>
    private sealed partial class RecordPanelLeaf : Component
    {
        public CrmContacts Owner { get; set; } = null!;
        public State<int> Version { get; set; } = null!;
        public bool SheetOnly { get; set; }

        protected override Node Build()
        {
            _ = Version.Value;
            var o = Owner;
            if (SheetOnly && !o._recordSheetOpen)
            {
                return new Div { Class = "hidden" };
            }

            var contact = o.GetSelectedContact();
            Node body = contact is null ? BuildEmptyRecord() : BuildRecordContent(o, contact, SheetOnly);

            if (!SheetOnly)
            {
                int panelWidth = o._recordWidth;

                var resizeEdge = new Div
                {
                    Role = Role.Separator,
                    TabIndex = 0,
                    AriaLabel = "Resize record panel",
                    Class = "group flex w-1.5 shrink-0 items-center justify-center cursor-col-resize select-none border-l border-border-subtle bg-transparent hover:bg-surface-muted/80 outline-none focus-visible:ring-1 focus-visible:ring-focus-ring",
                    OnPointerDown = e => o.BeginRecordResize(e),
                    OnPointerMove = e => o.MoveRecordResize(e),
                    OnPointerUp = e => o.EndRecordResize(e),
                    OnKeyDown = e =>
                    {
                        if (e.Key == "ArrowLeft")
                        {
                            e.PreventDefault();
                            e.StopPropagation();
                            o.AdjustRecordWidth(20);
                        }
                        else if (e.Key == "ArrowRight")
                        {
                            e.PreventDefault();
                            e.StopPropagation();
                            o.AdjustRecordWidth(-20);
                        }
                    },
                    Children = [new Span { Class = "h-8 w-px rounded-pill bg-border group-hover:bg-foreground transition-colors" }],
                };
                resizeEdge.Attributes["data-slot"] = "arc-crm-record-resize";
                resizeEdge.Attributes["aria-orientation"] = "vertical";
                resizeEdge.Attributes["aria-valuenow"] = panelWidth.ToString(CultureInfo.InvariantCulture);
                resizeEdge.Attributes["aria-valuemin"] = RecordMinWidth.ToString(CultureInfo.InvariantCulture);
                resizeEdge.Attributes["aria-valuemax"] = RecordMaxWidth.ToString(CultureInfo.InvariantCulture);

                var panel = new Div
                {
                    AriaLabel = contact is not null ? contact.Name + " record" : "Contact record",
                    Class = "hidden @[1080px]:flex! shrink-0 flex-row bg-surface min-h-0 overflow-hidden",
                    Style = "width: " + panelWidth.ToString(CultureInfo.InvariantCulture) + "px;",
                    Children =
                    [
                        resizeEdge,
                        new Div { Class = "flex flex-1 flex-col min-w-0 min-h-0 overflow-hidden", Children = [body] },
                    ],
                };
                panel.Attributes["role"] = "complementary";
                panel.Attributes["data-slot"] = "arc-crm-record-panel";
                if (contact is not null) panel.Attributes["data-contact-id"] = contact.Id;
                return panel;
            }

            // Slide-over sheet below 1080px
            var sheet = new Div
            {
                Role = Role.Dialog,
                AriaLabel = contact is not null ? contact.Name + " record" : "Contact record",
                Class = "arc-screen-drawer absolute top-0 right-0 bottom-0 flex w-[388px] max-w-[calc(100%-32px)] flex-col border-l border-border bg-surface shadow-floating overflow-hidden",
                OnPointerDown = e => e.StopPropagation(),
                Children = [body],
            };
            sheet.Attributes["data-slot"] = "arc-crm-record-sheet";
            if (contact is not null) sheet.Attributes["data-contact-id"] = contact.Id;

            var scrim = new Div
            {
                Class = "@[1080px]:hidden! absolute inset-0 z-40 bg-scrim",
                OnPointerDown = _ => o.CloseRecordSheet(),
                Children = [sheet],
            };
            scrim.Attributes["data-slot"] = "arc-crm-record-scrim";
            return scrim;
        }

        private static Node BuildEmptyRecord() => new Div
        {
            Class = "flex flex-1 flex-col items-center justify-center gap-2 p-6 text-center",
            Children =
            [
                BlockParts.Glyph(ArcIcons.User, "size-5 text-muted"),
                new Div { Class = "text-xs font-medium text-foreground", Children = [new UIText("Select a person")] },
                new Div { Class = "text-[11px] text-muted", Children = [new UIText("Choose any row to inspect details, deals, notes, and timeline.")] },
            ],
        };

        private static Node BuildRecordContent(CrmContacts o, CrmContact contact, bool isSheet)
        {
            string cId = contact.Id;
            bool isCold = CrmFormatting.IsGoingCold(contact, o.Today);

            // --- Identity Header ---
            var headerActions = new NodeList();
            var starBtn = new UIButton
            {
                Class = BlockParts.Cn(
                    "arc-crm-btn inline-flex size-7 items-center justify-center rounded-[7px] hover:bg-surface-muted cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    contact.Starred ? "text-warning" : "text-muted hover:text-foreground"),
                OnClick = _ => o.ToggleStarred(cId),
                Children = [BlockParts.Glyph(contact.Starred ? CrmContactsIcons.StarFilled : ArcIcons.Star, "size-3.5")],
            };
            starBtn.Attributes["type"] = "button";
            starBtn.Attributes["aria-label"] = contact.Starred ? "Remove from favorites" : "Add to favorites";
            starBtn.Attributes["aria-pressed"] = contact.Starred ? "true" : "false";
            starBtn.Attributes["data-slot"] = "arc-crm-record-star";
            headerActions.Add(starBtn);

            if (isSheet)
            {
                var closeBtn = new UIButton
                {
                    Class = "arc-crm-btn inline-flex size-7 items-center justify-center rounded-[7px] text-muted hover:bg-surface-muted hover:text-foreground cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    OnClick = _ => o.CloseRecordSheet(),
                    Children = [BlockParts.Glyph(ArcIcons.X, "size-3.5")],
                };
                closeBtn.Attributes["type"] = "button";
                closeBtn.Attributes["aria-label"] = "Close record panel";
                closeBtn.Attributes["data-slot"] = "arc-crm-record-close";
                headerActions.Add(closeBtn);
            }

            var companyRow = new Div
            {
                Class = "flex items-center gap-1.5 min-w-0",
                Children =
                [
                    CrmContactsIcons.CompanyMark(contact.Brand, contact.Company, "size-3.5"),
                    new Span { Class = "text-xs text-secondary truncate", Children = [new UIText(CrmFormatting.DisplayCompany(contact.Company))] },
                ],
            };

            var identityHeader = new Div
            {
                Class = "flex items-start justify-between gap-2.5 border-b border-border-subtle px-4 pt-3.5 pb-3 shrink-0",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-start gap-2.5 min-w-0",
                        Children =
                        [
                            new Avatar { Name = contact.Name, Src = contact.Avatar, Size = ControlSize.Medium, Class = "size-9 text-xs shrink-0" },
                            new Div
                            {
                                Class = "flex flex-col gap-0.5 min-w-0",
                                Children =
                                [
                                    new Span { Class = "text-sm font-semibold tracking-tight text-foreground truncate", Children = [new UIText(contact.Name)] },
                                    new Span { Class = "text-[11px] text-muted truncate", Children = [new UIText(contact.Role)] },
                                    companyRow,
                                ],
                            },
                        ],
                    },
                    new Div { Class = "flex items-center gap-1 shrink-0", Children = headerActions },
                ],
            };

            // --- Quick Actions ---
            bool emailCopied = string.Equals(o._copiedEmailContactId, cId, StringComparison.Ordinal);
            var copyEmailBtn = BuildQuickAction(
                emailCopied ? "Copied" : "Copy email",
                emailCopied ? ArcIcons.CopyCheck : ArcIcons.Copy,
                "arc-crm-action-copy-email",
                () => o.CopyContactEmail(cId));

            var logCallBtn = BuildQuickAction(
                "Log call",
                ArcIcons.Phone,
                "arc-crm-action-log-call",
                () => o.LogCall(cId));

            var addNoteBtn = BuildQuickAction(
                "Add note",
                ArcIcons.SquarePen,
                "arc-crm-action-add-note",
                () => o.StartAddNote(cId));

            var quickActions = new Div
            {
                Class = "flex items-center gap-1.5 border-b border-border-subtle px-4 py-2.5 shrink-0",
                Children = [copyEmailBtn, logCallBtn, addNoteBtn],
            };

            // --- Editable Status & Owner Bar ---
            var statusTrigger = new UIButton
            {
                Ref = isSheet ? null : o._recordStatusTriggerRef,
                Class = "inline-flex h-7 items-center gap-1.5 rounded-[7px] border border-border bg-surface px-2 text-xs hover:bg-surface-muted cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring transition-colors",
                OnClick = _ => o.ToggleRecordMenu("record-status"),
                Children =
                [
                    BuildStatusBadge(contact.Tag),
                    BlockParts.Glyph(ArcIcons.ChevronDown, "size-3 text-muted"),
                ],
            };
            statusTrigger.Attributes["type"] = "button";
            statusTrigger.Attributes["aria-haspopup"] = "menu";
            statusTrigger.Attributes["aria-expanded"] = o._openRecordMenu == "record-status" ? "true" : "false";
            statusTrigger.Attributes["data-slot"] = "arc-crm-record-status";

            var ownerTrigger = new UIButton
            {
                Ref = isSheet ? null : o._recordOwnerTriggerRef,
                Class = "inline-flex h-7 items-center gap-1.5 rounded-[7px] border border-border bg-surface px-2 text-xs text-foreground hover:bg-surface-muted cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring transition-colors min-w-0",
                OnClick = _ => o.ToggleRecordMenu("record-owner"),
                Children =
                [
                    new Avatar { Name = contact.Owner, Src = o.ResolveOwnerAvatar(contact.Owner), Size = ControlSize.Small, Class = "size-4 text-[8px]" },
                    new Span { Class = "truncate max-w-[110px]", Children = [new UIText(contact.Owner)] },
                    BlockParts.Glyph(ArcIcons.ChevronDown, "size-3 text-muted shrink-0"),
                ],
            };
            ownerTrigger.Attributes["type"] = "button";
            ownerTrigger.Attributes["aria-haspopup"] = "menu";
            ownerTrigger.Attributes["aria-expanded"] = o._openRecordMenu == "record-owner" ? "true" : "false";
            ownerTrigger.Attributes["data-slot"] = "arc-crm-record-owner";

            var metaBarChildren = new NodeList
            {
                new Div
                {
                    Class = "flex items-center justify-between gap-2",
                    Children = [statusTrigger, ownerTrigger],
                },
            };

            Node? inlineMenu = BuildRecordInlineMenu(o, contact);
            if (inlineMenu is not null)
            {
                metaBarChildren.Add(inlineMenu);
            }

            var editableMetaBar = new Div
            {
                Class = "relative flex flex-col border-b border-border-subtle px-4 py-2 shrink-0",
                Children = metaBarChildren,
            };

            // --- Gliding Section Tabs (Overview / Timeline / Deals / Notes) ---
            int notesCount = 0;
            for (int i = 0; i < contact.Activity.Count; i++)
            {
                if (string.Equals(contact.Activity[i].Kind, "note", StringComparison.OrdinalIgnoreCase)) notesCount++;
            }

            var sectionTabs = new CrmGlidingTabs
            {
                Items =
                [
                    new("overview", "Overview"),
                    new("timeline", "Timeline", contact.Activity.Count),
                    new("deals", "Deals", contact.Deals.Count),
                    new("notes", "Notes", notesCount),
                ],
                ActiveValue = o._recordTab,
                OnSelect = tab => o.SetRecordTab(tab),
                GetMotionLevel = () => o.EffectiveMotionLevel,
                SlotPrefix = "arc-crm-record-tab",
                AriaLabel = "Record sections",
                Class = "w-full px-3 shrink-0 bg-surface overflow-x-auto",
            };

            // --- Active Section Body ---
            Node tabBody = o._recordTab switch
            {
                "timeline" => BuildTimelineSection(o, contact),
                "deals" => BuildDealsSection(o, contact),
                "notes" => BuildNotesSection(o, contact),
                _ => BuildOverviewSection(o, contact, isCold),
            };

            var scrollBody = new Div
            {
                Key = "rec-body-" + contact.Id + "-" + o._recordTab,
                Class = "arc-crm-record-fade flex-1 min-h-0 overflow-y-auto px-4 py-3.5",
                Children = [tabBody],
            };
            scrollBody.Attributes["data-slot"] = "arc-crm-record-body";
            scrollBody.Attributes["data-section"] = o._recordTab;

            return new Div
            {
                Key = "rec-" + contact.Id,
                Class = "flex flex-1 flex-col min-h-0 overflow-hidden",
                Children = [identityHeader, quickActions, editableMetaBar, sectionTabs, scrollBody],
            };
        }

        private static UIButton BuildQuickAction(string label, AwAUI.Svg.SvgDocument icon, string slot, Action onClick)
        {
            var btn = new UIButton
            {
                Class = "arc-crm-btn inline-flex h-7 flex-1 items-center justify-center gap-1.5 rounded-[7px] border border-border bg-surface px-2 text-[11px] font-medium text-foreground hover:bg-surface-muted cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring whitespace-nowrap",
                OnClick = _ => onClick(),
                Children =
                [
                    BlockParts.Glyph(icon, "size-3 text-secondary shrink-0"),
                    new UIText(label),
                ],
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["data-slot"] = slot;
            return btn;
        }

        private static Node? BuildRecordInlineMenu(CrmContacts o, CrmContact contact)
        {
            if (string.IsNullOrEmpty(o._openRecordMenu)) return null;

            var items = new NodeList();
            string label = "";

            if (o._openRecordMenu == "record-status")
            {
                label = "Set status";
                for (int i = 0; i < CrmContactsSampleData.AllStatuses.Length; i++)
                {
                    string st = CrmContactsSampleData.AllStatuses[i];
                    bool active = string.Equals(contact.Tag, st, StringComparison.OrdinalIgnoreCase);
                    var item = new UIButton
                    {
                        Class = "flex h-7 w-full items-center justify-between gap-2 rounded-[6px] px-2 text-xs text-foreground hover:bg-surface-muted cursor-pointer",
                        OnClick = _ => o.UpdateContactStatus(contact.Id, st),
                        Children =
                        [
                            BuildStatusBadge(st),
                            active ? BlockParts.Glyph(ArcIcons.Check, "size-3.5 text-foreground") : new Span { Class = "size-3.5" },
                        ],
                    };
                    item.Attributes["type"] = "button";
                    item.Attributes["role"] = "menuitemradio";
                    item.Attributes["aria-checked"] = active ? "true" : "false";
                    item.Attributes["data-slot"] = "arc-crm-record-status-opt";
                    item.Attributes["data-value"] = st;
                    items.Add(item);
                }
            }
            else if (o._openRecordMenu == "record-owner")
            {
                label = "Assign owner";
                var owners = o.EffectiveOwners;
                for (int i = 0; i < owners.Count; i++)
                {
                    string ownerName = owners[i].Name;
                    bool active = string.Equals(contact.Owner, ownerName, StringComparison.OrdinalIgnoreCase);
                    var item = new UIButton
                    {
                        Class = "flex h-7 w-full items-center justify-between gap-2 rounded-[6px] px-2 text-xs text-foreground hover:bg-surface-muted cursor-pointer",
                        OnClick = _ => o.UpdateContactOwner(contact.Id, ownerName),
                        Children =
                        [
                            new Span
                            {
                                Class = "inline-flex items-center gap-2 min-w-0",
                                Children =
                                [
                                    new Avatar { Name = ownerName, Src = owners[i].Avatar, Size = ControlSize.Small, Class = "size-4 text-[8px]" },
                                    new Span { Class = "truncate", Children = [new UIText(ownerName)] },
                                ],
                            },
                            active ? BlockParts.Glyph(ArcIcons.Check, "size-3.5 text-foreground shrink-0") : new Span { Class = "size-3.5 shrink-0" },
                        ],
                    };
                    item.Attributes["type"] = "button";
                    item.Attributes["role"] = "menuitemradio";
                    item.Attributes["aria-checked"] = active ? "true" : "false";
                    item.Attributes["data-slot"] = "arc-crm-record-owner-opt";
                    item.Attributes["data-value"] = ownerName;
                    items.Add(item);
                }
            }
            else
            {
                return null;
            }

            var menu = new Div
            {
                Role = Role.Menu,
                AriaLabel = label,
                Class = "arc-crm-menu mt-1.5 flex flex-col gap-0.5 rounded-[9px] border border-border bg-surface-raised p-1.5 shadow-floating",
                Children = items,
            };
            menu.Attributes["data-slot"] = "arc-crm-record-menu";
            return menu;
        }

        private static Node BuildOverviewSection(CrmContacts o, CrmContact contact, bool isCold)
        {
            string relLast = CrmFormatting.FormatRelativeDay(contact.LastContactAt, o.Today, contact.LastContact);
            decimal pipelineTotal = CrmFormatting.ContactPipelineTotal(contact);

            var propsList = new NodeList
            {
                BuildPropRow("Email", contact.Email, ArcIcons.Mail),
                BuildPropRow("Phone", contact.Phone, ArcIcons.Phone),
                BuildPropRow("Location", contact.Location, ArcIcons.Globe),
                BuildPropRow("Company", CrmFormatting.DisplayCompany(contact.Company) + (string.IsNullOrWhiteSpace(contact.Domain) ? "" : " · " + contact.Domain), CrmContactsIcons.Building),
                BuildSourcePropRow(contact.Source),
                BuildLastContactPropRow(relLast, isCold),
            };

            var sections = new NodeList
            {
                new Div
                {
                    Class = "flex flex-col gap-2 rounded-[10px] border border-border-subtle bg-surface-raised/50 p-3",
                    Children =
                    [
                        new Span { Class = "text-[11px] font-medium text-muted", Children = [new UIText("Properties")] },
                        new Div { Class = "flex flex-col gap-2", Children = propsList },
                    ],
                },
            };

            // Pipeline summary card
            var openDealsBtn = new UIButton
            {
                Class = "text-[11px] font-medium text-accent hover:underline cursor-pointer",
                OnClick = _ => o.SetRecordTab("deals"),
                Children = [new UIText("Manage deals")],
            };
            openDealsBtn.Attributes["type"] = "button";

            sections.Add(new Div
            {
                Class = "flex flex-col gap-2 rounded-[10px] border border-border-subtle bg-surface-raised/50 p-3",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between",
                        Children =
                        [
                            new Span { Class = "text-[11px] font-medium text-muted", Children = [new UIText("Deals (" + contact.Deals.Count.ToString(CultureInfo.InvariantCulture) + ")")] },
                            openDealsBtn,
                        ],
                    },
                    new Div
                    {
                        Class = "text-base font-semibold tracking-tight text-foreground tabular-nums",
                        Children = [new UIText(CrmFormatting.FormatMoney(pipelineTotal, o.Currency, o.Locale))],
                    },
                ],
            });

            // Latest activity preview
            if (contact.Activity.Count > 0)
            {
                var latest = contact.Activity[0];
                var viewAllBtn = new UIButton
                {
                    Class = "text-[11px] font-medium text-accent hover:underline cursor-pointer",
                    OnClick = _ => o.SetRecordTab("timeline"),
                    Children = [new UIText("Full timeline")],
                };
                viewAllBtn.Attributes["type"] = "button";

                sections.Add(new Div
                {
                    Class = "flex flex-col gap-1.5 rounded-[10px] border border-border-subtle bg-surface-raised/50 p-3",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center justify-between",
                            Children =
                            [
                                new Span { Class = "text-[11px] font-medium text-muted", Children = [new UIText("Latest activity")] },
                                viewAllBtn,
                            ],
                        },
                        new Div
                        {
                            Class = "flex items-center gap-2",
                            Children =
                            [
                                BlockParts.Glyph(CrmContactsIcons.ActivityKindIcon(latest.Kind), "size-3.5 text-secondary shrink-0"),
                                new Span { Class = "text-xs font-medium text-foreground truncate", Children = [new UIText(latest.Title)] },
                            ],
                        },
                        new Span { Class = "text-[11px] text-muted", Children = [new UIText((latest.Author ?? o.CurrentUser) + " · " + latest.At)] },
                    ],
                });
            }

            return new Div { Class = "flex flex-col gap-3", Children = sections };
        }

        private static Node BuildPropRow(string label, string value, AwAUI.Svg.SvgDocument icon) => new Div
        {
            Class = "flex items-center justify-between gap-3 text-xs min-w-0",
            Children =
            [
                new Span
                {
                    Class = "inline-flex items-center gap-1.5 text-muted shrink-0",
                    Children = [BlockParts.Glyph(icon, "size-3.5"), new UIText(label)],
                },
                new Span { Class = "text-foreground truncate text-right", Children = [new UIText(string.IsNullOrWhiteSpace(value) ? "—" : value)] },
            ],
        };

        private static Node BuildSourcePropRow(string? source)
        {
            var right = new NodeList();
            if (CrmContactsIcons.IsLinkedInSource(source))
            {
                right.Add(BlockParts.Glyph(CrmContactsIcons.BrandLinkedIn, "size-3.5 shrink-0"));
            }
            right.Add(new Span { Class = "text-foreground truncate", Children = [new UIText(string.IsNullOrWhiteSpace(source) ? "—" : source)] });

            return new Div
            {
                Class = "flex items-center justify-between gap-3 text-xs min-w-0",
                Children =
                [
                    new Span
                    {
                        Class = "inline-flex items-center gap-1.5 text-muted shrink-0",
                        Children = [BlockParts.Glyph(ArcIcons.Link, "size-3.5"), new UIText("Source")],
                    },
                    new Div { Class = "inline-flex items-center gap-1.5 min-w-0", Children = right },
                ],
            };
        }

        private static Node BuildLastContactPropRow(string relLast, bool isCold)
        {
            var right = new NodeList
            {
                new Span { Class = isCold ? "text-warning font-medium tabular-nums" : "text-foreground tabular-nums", Children = [new UIText(relLast)] },
            };
            if (isCold)
            {
                right.Add(new Span { Class = "rounded-pill bg-warning-subtle px-1.5 py-0.5 text-[10px] font-medium text-warning", Children = [new UIText("Going cold")] });
            }

            return new Div
            {
                Class = "flex items-center justify-between gap-3 text-xs min-w-0",
                Children =
                [
                    new Span
                    {
                        Class = "inline-flex items-center gap-1.5 text-muted shrink-0",
                        Children = [BlockParts.Glyph(ArcIcons.Clock, "size-3.5"), new UIText("Last touch")],
                    },
                    new Div { Class = "inline-flex items-center gap-1.5 min-w-0", Children = right },
                ],
            };
        }

        private static Node BuildTimelineSection(CrmContacts o, CrmContact contact)
        {
            if (contact.Activity.Count == 0)
            {
                return new Div
                {
                    Class = "flex flex-col items-center justify-center gap-1 py-8 text-center text-xs text-muted",
                    Children = [new UIText("No activity recorded yet.")],
                };
            }

            // Group activity entries by day (preserving newest-first order)
            var groups = new List<(string Heading, List<CrmActivity> Items)>();
            var groupIndex = new Dictionary<string, int>(StringComparer.Ordinal);
            for (int i = 0; i < contact.Activity.Count; i++)
            {
                var act = contact.Activity[i];
                string heading = CrmFormatting.FormatTimelineGroupHeading(act.Date, o.Today);
                if (!groupIndex.TryGetValue(heading, out int idx))
                {
                    idx = groups.Count;
                    groupIndex[heading] = idx;
                    groups.Add((heading, new List<CrmActivity>()));
                }
                groups[idx].Items.Add(act);
            }

            var groupNodes = new NodeList(groups.Count);
            for (int g = 0; g < groups.Count; g++)
            {
                var (heading, items) = groups[g];
                var itemNodes = new NodeList(items.Count);
                for (int i = 0; i < items.Count; i++)
                {
                    itemNodes.Add(BuildActivityCard(items[i], string.Equals(o._lastAddedActivityId, items[i].Id, StringComparison.Ordinal)));
                }

                var groupEl = new Div
                {
                    Class = "flex flex-col gap-2",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center gap-2",
                            Children =
                            [
                                new Span { Class = "text-[11px] font-semibold text-secondary", Children = [new UIText(heading)] },
                                new Span { Class = "h-px flex-1 bg-border-subtle" },
                            ],
                        },
                        new Div { Class = "flex flex-col gap-2 pl-1", Children = itemNodes },
                    ],
                };
                groupEl.Attributes["data-slot"] = "arc-crm-timeline-group";
                groupEl.Attributes["data-day-group"] = heading;
                groupNodes.Add(groupEl);
            }

            var list = new Div { Class = "flex flex-col gap-4", Children = groupNodes };
            list.Attributes["data-slot"] = "arc-crm-timeline";
            return list;
        }

        private static Node BuildActivityCard(CrmActivity act, bool isFresh)
        {
            var metaParts = new NodeList();
            if (!string.IsNullOrWhiteSpace(act.Author))
            {
                metaParts.Add(new Span { Class = "text-[11px] text-muted", Children = [new UIText(act.Author)] });
            }
            metaParts.Add(new Span { Class = "text-[11px] text-muted tabular-nums", Children = [new UIText(act.At)] });
            if (!string.IsNullOrWhiteSpace(act.Via))
            {
                metaParts.Add(new Span
                {
                    Class = "rounded-pill border border-border-subtle bg-surface-muted px-1.5 py-0.5 text-[10px] font-medium text-secondary",
                    Children = [new UIText(act.Via)],
                });
            }

            var content = new NodeList
            {
                new Span { Class = "text-xs font-medium text-foreground leading-snug", Children = [new UIText(act.Title)] },
            };
            if (!string.IsNullOrWhiteSpace(act.Body))
            {
                content.Add(new Span { Class = "text-xs text-secondary leading-relaxed", Children = [new UIText(act.Body)] });
            }
            content.Add(new Div { Class = "flex items-center gap-2 flex-wrap pt-0.5", Children = metaParts });

            var card = new Div
            {
                Key = act.Id,
                Class = BlockParts.Cn(
                    "flex items-start gap-2.5 rounded-[9px] border border-border-subtle bg-surface-raised/50 p-2.5",
                    isFresh ? "arc-crm-reveal" : null),
                Children =
                [
                    new Div
                    {
                        Class = "mt-0.5 flex size-6 shrink-0 items-center justify-center rounded-pill border border-border bg-surface text-secondary",
                        Children = [BlockParts.Glyph(CrmContactsIcons.ActivityKindIcon(act.Kind), "size-3")],
                    },
                    new Div { Class = "flex flex-1 flex-col gap-0.5 min-w-0", Children = content },
                ],
            };
            card.Attributes["data-slot"] = "arc-crm-activity-item";
            card.Attributes["data-kind"] = act.Kind;
            card.Attributes["data-activity-id"] = act.Id;
            return card;
        }

        private static Node BuildDealsSection(CrmContacts o, CrmContact contact)
        {
            if (contact.Deals.Count == 0)
            {
                return new Div
                {
                    Class = "flex flex-col items-center justify-center gap-1 py-8 text-center text-xs text-muted",
                    Children = [new UIText("No deals attached to this person yet.")],
                };
            }

            var stages = o.Stages;
            int lastStage = Math.Max(0, stages.Count - 1);
            var cards = new NodeList(contact.Deals.Count);

            for (int d = 0; d < contact.Deals.Count; d++)
            {
                var deal = contact.Deals[d];
                int stageIdx = Math.Clamp(deal.Stage, 0, lastStage);
                bool isWon = stageIdx == lastStage;
                string stageName = stages.Count > 0 ? stages[stageIdx] : "Stage";
                string dealId = deal.Id;

                var trackSegments = new NodeList(stages.Count);
                for (int s = 0; s < stages.Count; s++)
                {
                    int targetStage = s;
                    bool filled = s <= stageIdx;
                    string sLabel = stages[s];
                    string fillClass = !filled
                        ? "bg-surface-muted hover:bg-border-strong"
                        : isWon
                            ? "bg-success"
                            : "bg-accent";

                    var segBtn = new UIButton
                    {
                        Class = BlockParts.Cn(
                            "arc-crm-stage-seg flex-1 h-2 rounded-pill cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                            fillClass),
                        OnClick = _ => o.MoveDealStage(contact.Id, dealId, targetStage),
                        Children = new NodeList(),
                    };
                    segBtn.Attributes["type"] = "button";
                    segBtn.Attributes["aria-label"] = "Move " + deal.Name + " to " + sLabel;
                    segBtn.Attributes["aria-pressed"] = filled ? "true" : "false";
                    segBtn.Attributes["data-slot"] = "arc-crm-deal-stage-seg";
                    segBtn.Attributes["data-deal-id"] = dealId;
                    segBtn.Attributes["data-stage-index"] = s.ToString(CultureInfo.InvariantCulture);
                    segBtn.Attributes["data-stage-name"] = sLabel;
                    trackSegments.Add(segBtn);
                }

                var stageLabels = new NodeList(stages.Count);
                for (int s = 0; s < stages.Count; s++)
                {
                    bool current = s == stageIdx;
                    stageLabels.Add(new Span
                    {
                        Class = BlockParts.Cn(
                            "flex-1 truncate text-[10px]",
                            current
                                ? (isWon ? "font-semibold text-success" : "font-semibold text-foreground")
                                : "text-muted"),
                        Children = [new UIText(stages[s])],
                    });
                }

                var card = new Div
                {
                    Key = dealId,
                    Class = "flex flex-col gap-2 rounded-[10px] border border-border-subtle bg-surface-raised/50 p-3",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-start justify-between gap-2",
                            Children =
                            [
                                new Div
                                {
                                    Class = "flex flex-col gap-0.5 min-w-0",
                                    Children =
                                    [
                                        new Span { Class = "text-xs font-semibold text-foreground truncate", Children = [new UIText(deal.Name)] },
                                        new Span
                                        {
                                            Class = "text-[11px] text-muted tabular-nums",
                                            Children = [new UIText(string.IsNullOrWhiteSpace(deal.CloseDate) ? stageName : "Close " + deal.CloseDate)],
                                        },
                                    ],
                                },
                                new Span
                                {
                                    Class = isWon
                                        ? "shrink-0 text-xs font-semibold text-success tabular-nums"
                                        : "shrink-0 text-xs font-semibold text-foreground tabular-nums",
                                    Children = [new UIText(CrmFormatting.FormatMoney(deal.Amount, o.Currency, o.Locale))],
                                },
                            ],
                        },
                        new Div
                        {
                            Role = Role.Group,
                            AriaLabel = deal.Name + " stages",
                            Class = "flex items-center gap-1 pt-0.5",
                            Children = trackSegments,
                        },
                        new Div { Class = "flex items-center gap-1", Children = stageLabels },
                    ],
                };
                card.Attributes["data-slot"] = "arc-crm-deal-card";
                card.Attributes["data-deal-id"] = dealId;
                card.Attributes["data-stage"] = stageIdx.ToString(CultureInfo.InvariantCulture);
                cards.Add(card);
            }

            return new Div { Class = "flex flex-col gap-2.5", Children = cards };
        }

        private static Node BuildNotesSection(CrmContacts o, CrmContact contact)
        {
            var noteRest = new AttributeDictionary();
            noteRest["data-crm-note"] = "true";
            noteRest["aria-label"] = "Write a note for " + contact.Name;

            var textarea = new ArcTextarea
            {
                Id = "arc-crm-note-input",
                Value = o._noteDraft,
                ValueChanged = val => o.SetNoteDraft(val),
                Placeholder = "Add a note about " + contact.Name + "... (⌘Enter to save)",
                Rows = 3,
                Ref = o._noteTextareaRef,
                Class = "text-xs rounded-[8px] p-2.5",
                Rest = noteRest,
            };

            var composerWrap = new Div
            {
                Class = "flex flex-col gap-2 rounded-[10px] border border-border-subtle bg-surface-raised/50 p-3",
                OnKeyDown = e =>
                {
                    bool mod = (e.Modifiers & (KeyModifiers.Meta | KeyModifiers.Control)) != 0;
                    if (mod && e.Key == "Enter")
                    {
                        e.PreventDefault();
                        e.StopPropagation();
                        o.SaveNote(contact.Id);
                    }
                },
                Children =
                [
                    textarea,
                    new Div
                    {
                        Class = "flex items-center justify-between gap-2",
                        Children =
                        [
                            new Span { Class = "text-[11px] text-muted", Children = [new UIText("⌘Enter to save")] },
                            BuildSaveNoteButton(o, contact.Id),
                        ],
                    },
                ],
            };
            composerWrap.Attributes["data-slot"] = "arc-crm-note-composer";

            var notesNodes = new NodeList { composerWrap };
            int found = 0;
            for (int i = 0; i < contact.Activity.Count; i++)
            {
                var act = contact.Activity[i];
                if (!string.Equals(act.Kind, "note", StringComparison.OrdinalIgnoreCase)) continue;
                found++;
                notesNodes.Add(BuildActivityCard(act, string.Equals(o._lastAddedActivityId, act.Id, StringComparison.Ordinal)));
            }

            if (found == 0)
            {
                notesNodes.Add(new Div
                {
                    Class = "py-4 text-center text-xs text-muted",
                    Children = [new UIText("No notes yet. Add the first note above.")],
                });
            }

            return new Div { Class = "flex flex-col gap-2.5", Children = notesNodes };
        }

        private static UIButton BuildSaveNoteButton(CrmContacts o, string contactId)
        {
            bool disabled = string.IsNullOrWhiteSpace(o._noteDraft);
            var btn = new UIButton
            {
                Disabled = disabled,
                Class = "arc-crm-btn inline-flex h-7 items-center gap-1.5 rounded-[7px] bg-foreground px-2.5 text-xs font-medium text-background hover:opacity-90 disabled:opacity-40 cursor-pointer disabled:cursor-default",
                OnClick = _ => o.SaveNote(contactId),
                Children = [new UIText("Save note")],
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["data-slot"] = "arc-crm-save-note";
            return btn;
        }
    }
}
