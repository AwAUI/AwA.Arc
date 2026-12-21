using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

public sealed partial class CrmContacts
{
    /// <summary>
    /// Live Companies, Deals, and Tasks pages all derived from the exact same contact and task records.
    /// </summary>
    private sealed partial class SecondaryPagesLeaf : Component
    {
        public CrmContacts Owner { get; set; } = null!;
        public State<int> Version { get; set; } = null!;

        protected override Node Build()
        {
            _ = Version.Value;
            var o = Owner;
            return o._activePage switch
            {
                "companies" => BuildCompaniesPage(o),
                "deals" => BuildDealsPage(o),
                "tasks" => BuildTasksPage(o),
                _ => new Div { Class = "hidden" },
            };
        }

        // ----------------------------------------------------------------- Companies Page

        private static Node BuildCompaniesPage(CrmContacts o)
        {
            var companies = o.BuildCompanySummaries();
            string sym = CrmFormatting.CurrencySymbol(o.Currency);
            decimal totalPipeline = 0m;
            decimal totalWon = 0m;
            for (int i = 0; i < companies.Count; i++)
            {
                totalPipeline += companies[i].PipelineTotal;
                totalWon += companies[i].WonTotal;
            }

            var summaryStrip = new Div
            {
                Class = "grid grid-cols-1 @[520px]:grid-cols-3! gap-2.5",
                Children =
                [
                    BuildMetricCard("Companies", companies.Count, "", o.Locale, "arc-crm-companies-count"),
                    BuildMetricCard("Total pipeline", (double)totalPipeline, sym, o.Locale, "arc-crm-companies-pipeline"),
                    BuildMetricCard("Closed won", (double)totalWon, sym, o.Locale, "arc-crm-companies-won", isSuccess: true),
                ],
            };

            var cards = new NodeList(companies.Count);
            for (int i = 0; i < companies.Count; i++)
            {
                var comp = companies[i];
                var memberButtons = new NodeList(comp.Members.Count);
                for (int m = 0; m < comp.Members.Count; m++)
                {
                    var person = comp.Members[m];
                    string personId = person.Id;
                    var personBtn = new UIButton
                    {
                        Class = "arc-crm-btn inline-flex items-center gap-1.5 rounded-pill border border-border bg-surface px-2 py-1 text-[11px] font-medium text-foreground hover:bg-surface-muted cursor-pointer",
                        OnClick = _ => o.SelectContact(personId, openSheetOnNarrow: true),
                        Children =
                        [
                            new Avatar { Name = person.Name, Src = person.Avatar, Size = ControlSize.Small, Class = "size-4 text-[8px]" },
                            new Span { Class = "truncate max-w-[130px]", Children = [new UIText(person.Name)] },
                        ],
                    };
                    personBtn.Attributes["type"] = "button";
                    personBtn.Attributes["data-slot"] = "arc-crm-company-member";
                    personBtn.Attributes["data-contact-id"] = personId;
                    memberButtons.Add(personBtn);
                }

                var ownerAvatars = new NodeList();
                for (int ow = 0; ow < comp.Owners.Count && ow < 3; ow++)
                {
                    ownerAvatars.Add(new Avatar
                    {
                        Name = comp.Owners[ow],
                        Src = o.ResolveOwnerAvatar(comp.Owners[ow]),
                        Size = ControlSize.Small,
                        Class = "size-5 text-[9px] ring-1 ring-surface",
                    });
                }

                string firstContactId = comp.Members[0].Id;
                var card = new Div
                {
                    Key = "comp-" + comp.Name,
                    Class = "arc-screen-tile flex flex-col gap-2.5 rounded-[12px] border border-border-subtle bg-surface-raised/60 p-3.5 hover:border-border-strong cursor-pointer",
                    OnClick = _ => o.SelectContact(firstContactId, openSheetOnNarrow: true),
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-start justify-between gap-2",
                            Children =
                            [
                                new Div
                                {
                                    Class = "flex items-center gap-2.5 min-w-0",
                                    Children =
                                    [
                                        CrmContactsIcons.CompanyMark(comp.Brand, comp.Name, "size-7"),
                                        new Div
                                        {
                                            Class = "flex flex-col min-w-0",
                                            Children =
                                            [
                                                new Span { Class = "text-xs font-semibold text-foreground truncate", Children = [new UIText(comp.Name)] },
                                                new Span { Class = "text-[11px] text-muted truncate", Children = [new UIText(string.IsNullOrWhiteSpace(comp.Domain) ? comp.Members.Count.ToString(CultureInfo.InvariantCulture) + " contacts" : comp.Domain)] },
                                            ],
                                        },
                                    ],
                                },
                                new Div
                                {
                                    Class = "flex flex-col items-end shrink-0",
                                    Children =
                                    [
                                        new Span { Class = "text-xs font-semibold text-foreground tabular-nums", Children = [new UIText(CrmFormatting.FormatMoney(comp.PipelineTotal, o.Currency, o.Locale))] },
                                        new Span { Class = "text-[10px] text-muted tabular-nums", Children = [new UIText(comp.DealCount.ToString(CultureInfo.InvariantCulture) + (comp.DealCount == 1 ? " deal" : " deals"))] },
                                    ],
                                },
                            ],
                        },
                        new Div
                        {
                            Class = "flex items-center justify-between gap-2 pt-1 border-t border-border-subtle",
                            Children =
                            [
                                new Div { Class = "flex items-center gap-1 flex-wrap min-w-0", Children = memberButtons },
                                new Div { Class = "flex items-center gap-1 shrink-0", Children = ownerAvatars },
                            ],
                        },
                    ],
                };
                card.Attributes["data-slot"] = "arc-crm-company-card";
                card.Attributes["data-company"] = comp.Name;
                cards.Add(card);
            }

            var page = new Div
            {
                Class = "flex flex-1 flex-col gap-4 overflow-y-auto p-4 bg-surface min-h-0",
                Children =
                [
                    summaryStrip,
                    new Div { Class = "grid grid-cols-1 @[640px]:grid-cols-2! gap-3", Children = cards },
                ],
            };
            page.Attributes["data-slot"] = "arc-crm-page-companies";
            return page;
        }

        // ----------------------------------------------------------------- Deals Page

        private static Node BuildDealsPage(CrmContacts o)
        {
            var stages = o.Stages;
            int lastStage = Math.Max(0, stages.Count - 1);
            var allDeals = o.GetAllDealRows();
            string sym = CrmFormatting.CurrencySymbol(o.Currency);

            decimal totalPipeline = 0m;
            decimal wonTotal = 0m;
            decimal openTotal = 0m;
            for (int i = 0; i < allDeals.Count; i++)
            {
                decimal amt = allDeals[i].Deal.Amount;
                totalPipeline += amt;
                if (allDeals[i].Deal.Stage >= lastStage) wonTotal += amt;
                else openTotal += amt;
            }

            double targetRatio = o.MonthlyTarget > 0m ? Math.Clamp((double)(wonTotal / o.MonthlyTarget), 0.0, 1.0) : 0.0;
            int targetPct = (int)Math.Round(targetRatio * 100.0);

            // Monthly closed-won target progress card
            var targetCard = new Div
            {
                Class = "flex flex-col gap-2 rounded-[12px] border border-border-subtle bg-surface-raised/60 p-3.5",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between gap-2 flex-wrap",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex items-center gap-2",
                                Children =
                                [
                                    BlockParts.Glyph(ArcIcons.Trophy, "size-4 text-success shrink-0"),
                                    new Span { Class = "text-xs font-semibold text-foreground", Children = [new UIText("Monthly closed-won target")] },
                                ],
                            },
                            new Div
                            {
                                Class = "flex items-baseline gap-1.5 text-xs tabular-nums",
                                Children =
                                [
                                    new AnimatedCounter
                                    {
                                        Value = (double)wonTotal,
                                        Prefix = sym,
                                        Format = "N0",
                                        CultureName = o.Locale,
                                        Class = "font-semibold text-success",
                                    },
                                    new Span { Class = "text-muted", Children = [new UIText("of " + CrmFormatting.FormatMoney(o.MonthlyTarget, o.Currency, o.Locale) + " (" + targetPct.ToString(CultureInfo.InvariantCulture) + "%)")] },
                                ],
                            },
                        ],
                    },
                    BlockParts.ProgressBar(targetRatio, "bg-success", "h-2"),
                ],
            };
            targetCard.Attributes["data-slot"] = "arc-crm-monthly-target";

            var kpiStrip = new Div
            {
                Class = "grid grid-cols-1 @[520px]:grid-cols-3! gap-2.5",
                Children =
                [
                    BuildMetricCard("Open pipeline", (double)openTotal, sym, o.Locale, "arc-crm-deals-open"),
                    BuildMetricCard("Closed won", (double)wonTotal, sym, o.Locale, "arc-crm-deals-won", isSuccess: true),
                    BuildMetricCard("Total pipeline", (double)totalPipeline, sym, o.Locale, "arc-crm-deals-total"),
                ],
            };

            // Stage columns / groups
            var stageColumns = new NodeList(stages.Count);
            for (int s = 0; s < stages.Count; s++)
            {
                int stageIdx = s;
                bool isWonStage = stageIdx == lastStage;
                string stageName = stages[s];

                var stageDeals = new List<CrmDealRow>();
                decimal stageSum = 0m;
                for (int i = 0; i < allDeals.Count; i++)
                {
                    int clamped = Math.Clamp(allDeals[i].Deal.Stage, 0, lastStage);
                    if (clamped == stageIdx)
                    {
                        stageDeals.Add(allDeals[i]);
                        stageSum += allDeals[i].Deal.Amount;
                    }
                }

                var dealCards = new NodeList(stageDeals.Count);
                for (int d = 0; d < stageDeals.Count; d++)
                {
                    var row = stageDeals[d];
                    var c = row.Contact;
                    var deal = row.Deal;
                    string cId = c.Id;
                    string dId = deal.Id;

                    var footerChildren = new NodeList
                    {
                        new UIButton
                        {
                            Class = "inline-flex items-center gap-1.5 text-[11px] text-secondary hover:text-foreground cursor-pointer bg-transparent border-0 p-0 min-w-0",
                            OnClick = _ => o.SelectContact(cId, openSheetOnNarrow: true),
                            Children =
                            [
                                new Avatar { Name = c.Name, Src = c.Avatar, Size = ControlSize.Small, Class = "size-4 text-[8px] shrink-0" },
                                new Span { Class = "truncate", Children = [new UIText(c.Name)] },
                            ],
                        },
                    };

                    if (!isWonStage)
                    {
                        int nextStage = stageIdx + 1;
                        string nextLabel = stages[nextStage];
                        var advanceBtn = new UIButton
                        {
                            Class = "arc-crm-btn inline-flex h-6 shrink-0 items-center gap-1 rounded-[6px] border border-border bg-surface px-2 text-[10px] font-medium text-foreground hover:bg-surface-muted cursor-pointer",
                            OnClick = e =>
                            {
                                e.StopPropagation();
                                o.MoveDealStage(cId, dId, nextStage);
                            },
                            Children =
                            [
                                new UIText("→ " + nextLabel),
                            ],
                        };
                        advanceBtn.Attributes["type"] = "button";
                        advanceBtn.Attributes["data-slot"] = "arc-crm-deal-advance";
                        advanceBtn.Attributes["data-deal-id"] = dId;
                        footerChildren.Add(advanceBtn);
                    }
                    else
                    {
                        footerChildren.Add(new Span
                        {
                            Class = "inline-flex items-center gap-1 rounded-pill bg-success-subtle px-2 py-0.5 text-[10px] font-medium text-success",
                            Children = [BlockParts.Glyph(ArcIcons.CircleCheck, "size-3"), new UIText(stageName)],
                        });
                    }

                    // Mini segmented progress track inside deal card
                    var miniSegs = new NodeList(stages.Count);
                    for (int k = 0; k < stages.Count; k++)
                    {
                        bool filled = k <= stageIdx;
                        miniSegs.Add(new Span
                        {
                            Class = BlockParts.Cn(
                                "h-1 flex-1 rounded-pill",
                                !filled ? "bg-surface-muted" : isWonStage ? "bg-success" : "bg-accent"),
                        });
                    }

                    var dealCard = new Div
                    {
                        Key = "board-deal-" + dId,
                        Class = "arc-screen-tile flex flex-col gap-2 rounded-[10px] border border-border-subtle bg-surface p-3 hover:border-border-strong",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex items-start justify-between gap-2",
                                Children =
                                [
                                    new Div
                                    {
                                        Class = "flex items-center gap-1.5 min-w-0",
                                        Children =
                                        [
                                            CrmContactsIcons.CompanyMark(c.Brand, c.Company, "size-4"),
                                            new Span { Class = "text-[11px] text-muted truncate", Children = [new UIText(CrmFormatting.DisplayCompany(c.Company))] },
                                        ],
                                    },
                                    new Span
                                    {
                                        Class = isWonStage ? "text-xs font-semibold text-success tabular-nums shrink-0" : "text-xs font-semibold text-foreground tabular-nums shrink-0",
                                        Children = [new UIText(CrmFormatting.FormatMoney(deal.Amount, o.Currency, o.Locale))],
                                    },
                                ],
                            },
                            new Span { Class = "text-xs font-medium text-foreground leading-snug", Children = [new UIText(deal.Name)] },
                            new Div { Class = "flex items-center gap-1", Children = miniSegs },
                            new Div { Class = "flex items-center justify-between gap-2 pt-0.5", Children = footerChildren },
                        ],
                    };
                    dealCard.Attributes["data-slot"] = "arc-crm-deals-board-card";
                    dealCard.Attributes["data-deal-id"] = dId;
                    dealCards.Add(dealCard);
                }

                if (stageDeals.Count == 0)
                {
                    dealCards.Add(new Div
                    {
                        Class = "rounded-[8px] border border-dashed border-border-subtle py-4 text-center text-[11px] text-muted",
                        Children = [new UIText("No deals in " + stageName)],
                    });
                }

                var colNode = new Div
                {
                    Class = "flex flex-col gap-2 rounded-[12px] border border-border-subtle bg-surface-muted/35 p-2.5 min-w-0",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center justify-between gap-2 px-1",
                            Children =
                            [
                                new Div
                                {
                                    Class = "flex items-center gap-1.5 min-w-0",
                                    Children =
                                    [
                                        new Span { Class = isWonStage ? "size-2 rounded-pill bg-success shrink-0" : "size-2 rounded-pill bg-accent shrink-0" },
                                        new Span { Class = "text-xs font-semibold text-foreground truncate", Children = [new UIText(stageName)] },
                                        new Span { Class = "text-[11px] text-muted tabular-nums", Children = [new UIText(stageDeals.Count.ToString(CultureInfo.InvariantCulture))] },
                                    ],
                                },
                                new AnimatedCounter
                                {
                                    Value = (double)stageSum,
                                    Prefix = sym,
                                    Format = "N0",
                                    CultureName = o.Locale,
                                    Class = isWonStage ? "text-[11px] font-semibold text-success tabular-nums" : "text-[11px] font-medium text-secondary tabular-nums",
                                },
                            ],
                        },
                        new Div { Class = "flex flex-col gap-2", Children = dealCards },
                    ],
                };
                colNode.Attributes["data-slot"] = "arc-crm-deals-stage-col";
                colNode.Attributes["data-stage-index"] = stageIdx.ToString(CultureInfo.InvariantCulture);
                stageColumns.Add(colNode);
            }

            var page = new Div
            {
                Class = "flex flex-1 flex-col gap-4 overflow-y-auto p-4 bg-surface min-h-0",
                Children =
                [
                    targetCard,
                    kpiStrip,
                    new Div { Class = "grid grid-cols-1 @[680px]:grid-cols-2! @[1120px]:grid-cols-4! gap-3", Children = stageColumns },
                ],
            };
            page.Attributes["data-slot"] = "arc-crm-page-deals";
            return page;
        }

        // ----------------------------------------------------------------- Tasks Page

        private static Node BuildTasksPage(CrmContacts o)
        {
            var contacts = o.EffectiveContacts;
            string selectedContactId = !string.IsNullOrEmpty(o._newTaskContactId) && o.FindContact(o._newTaskContactId) is not null
                ? o._newTaskContactId
                : (o.EffectiveSelectedId ?? (contacts.Count > 0 ? contacts[0].Id : ""));
            var selectedContact = o.FindContact(selectedContactId);

            var titleAttrs = new AttributeDictionary();
            titleAttrs["data-slot"] = "arc-crm-task-title-input";
            titleAttrs["aria-label"] = "New follow-up task title";

            var titleInput = new Input
            {
                Value = o._newTaskTitle,
                ValueChanged = val => o.SetNewTaskTitle(val),
                OnSubmit = _ => o.AddNewTask(),
                Placeholder = "Add a follow-up task...",
                Size = ControlSize.Small,
                Class = "flex-1 min-w-[160px] h-8 text-xs rounded-[8px]",
                Rest = titleAttrs,
            };

            var cycleContactBtn = new UIButton
            {
                Class = "arc-crm-btn inline-flex h-8 shrink-0 items-center gap-1.5 rounded-[8px] border border-border bg-surface px-2.5 text-xs text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
                OnClick = _ => o.CycleNewTaskContact(),
                Children =
                [
                    BlockParts.Glyph(ArcIcons.User, "size-3.5 shrink-0"),
                    new Span { Class = "max-w-[120px] truncate", Children = [new UIText(selectedContact?.Name ?? "Person")] },
                ],
            };
            cycleContactBtn.Attributes["type"] = "button";
            cycleContactBtn.Attributes["data-slot"] = "arc-crm-task-contact-btn";

            var addTaskBtn = new UIButton
            {
                Disabled = string.IsNullOrWhiteSpace(o._newTaskTitle),
                Class = "arc-crm-btn inline-flex h-8 shrink-0 items-center gap-1.5 rounded-[8px] bg-foreground px-3 text-xs font-medium text-background hover:opacity-90 disabled:opacity-40 cursor-pointer disabled:cursor-default",
                OnClick = _ => o.AddNewTask(),
                Children = [BlockParts.Glyph(ArcIcons.Plus, "size-3.5"), new UIText("Add task")],
            };
            addTaskBtn.Attributes["type"] = "button";
            addTaskBtn.Attributes["data-slot"] = "arc-crm-task-add-btn";

            var addBar = new Div
            {
                Class = "flex flex-wrap items-center gap-2 rounded-[12px] border border-border-subtle bg-surface-raised/60 p-3",
                Children = [titleInput, cycleContactBtn, addTaskBtn],
            };

            var overdue = new List<CrmTask>();
            var dueToday = new List<CrmTask>();
            var upcoming = new List<CrmTask>();
            var completed = new List<CrmTask>();

            for (int i = 0; i < o._tasks.Count; i++)
            {
                var t = o._tasks[i];
                if (t.Done) completed.Add(t);
                else if (CrmFormatting.IsTaskOverdue(t, o.Today)) overdue.Add(t);
                else if (CrmFormatting.IsTaskDueToday(t, o.Today)) dueToday.Add(t);
                else upcoming.Add(t);
            }

            var sections = new NodeList { addBar };
            if (overdue.Count > 0) sections.Add(BuildTaskGroup(o, "Overdue", overdue, isOverdue: true));
            if (dueToday.Count > 0) sections.Add(BuildTaskGroup(o, "Today", dueToday, isOverdue: false));
            if (upcoming.Count > 0) sections.Add(BuildTaskGroup(o, "Upcoming", upcoming, isOverdue: false));
            if (completed.Count > 0) sections.Add(BuildTaskGroup(o, "Completed", completed, isOverdue: false));

            var page = new Div
            {
                Class = "flex flex-1 flex-col gap-4 overflow-y-auto p-4 bg-surface min-h-0",
                Children = sections,
            };
            page.Attributes["data-slot"] = "arc-crm-page-tasks";
            return page;
        }

        private static Node BuildTaskGroup(CrmContacts o, string heading, List<CrmTask> tasks, bool isOverdue)
        {
            var rows = new NodeList(tasks.Count);
            for (int i = 0; i < tasks.Count; i++)
            {
                var task = tasks[i];
                string tId = task.Id;
                var person = o.FindContact(task.ContactId);
                string dueText = CrmFormatting.FormatDueLabel(task.Due, o.Today);

                var checkBtn = new UIButton
                {
                    Role = Role.CheckBox,
                    Class = BlockParts.Cn(
                        "arc-crm-btn inline-flex size-4 shrink-0 items-center justify-center rounded-[4px] border cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                        task.Done ? "border-success bg-success" : "border-border-strong bg-surface hover:border-foreground"),
                    OnClick = _ => o.ToggleTaskDone(tId),
                    Children = task.Done ? [BlockParts.Glyph(ArcIcons.Check, "size-2.5 text-background")] : new NodeList(),
                };
                checkBtn.Attributes["type"] = "button";
                checkBtn.Attributes["aria-checked"] = task.Done ? "true" : "false";
                checkBtn.Attributes["aria-label"] = (task.Done ? "Mark incomplete: " : "Complete task: ") + task.Title;
                checkBtn.Attributes["data-slot"] = "arc-crm-task-check";
                checkBtn.Attributes["data-task-id"] = tId;

                var personBtn = new UIButton
                {
                    Class = "inline-flex items-center gap-1.5 rounded-pill border border-border-subtle bg-surface-muted/60 px-2 py-0.5 text-[11px] font-medium text-secondary hover:text-foreground hover:border-border cursor-pointer shrink-0",
                    OnClick = _ => o.SelectContact(task.ContactId, openSheetOnNarrow: true),
                    Children =
                    [
                        new Avatar { Name = person?.Name ?? "Contact", Src = person?.Avatar, Size = ControlSize.Small, Class = "size-4 text-[8px]" },
                        new Span { Class = "max-w-[120px] truncate", Children = [new UIText(person?.Name ?? "Contact")] },
                    ],
                };
                personBtn.Attributes["type"] = "button";
                personBtn.Attributes["data-slot"] = "arc-crm-task-person";
                personBtn.Attributes["data-contact-id"] = task.ContactId;

                var row = new Div
                {
                    Key = tId,
                    Class = BlockParts.Cn(
                        "arc-crm-reveal flex items-center justify-between gap-2.5 rounded-[10px] border border-border-subtle bg-surface-raised/40 px-3 py-2.5",
                        task.Done ? "opacity-60" : null),
                    Children =
                    [
                        new Div
                        {
                            Class = "flex flex-1 items-center gap-2.5 min-w-0",
                            Children =
                            [
                                checkBtn,
                                new Span
                                {
                                    Class = task.Done
                                        ? "text-xs text-muted line-through truncate"
                                        : "text-xs font-medium text-foreground truncate",
                                    Children = [new UIText(task.Title)],
                                },
                            ],
                        },
                        new Div
                        {
                            Class = "flex items-center gap-2 shrink-0",
                            Children =
                            [
                                personBtn,
                                new Span
                                {
                                    Class = isOverdue && !task.Done
                                        ? "rounded-pill bg-danger-subtle px-2 py-0.5 text-[10px] font-medium text-danger tabular-nums whitespace-nowrap"
                                        : "text-[11px] text-muted tabular-nums whitespace-nowrap",
                                    Children = [new UIText(dueText)],
                                },
                            ],
                        },
                    ],
                };
                row.Attributes["data-slot"] = "arc-crm-task-row";
                row.Attributes["data-task-id"] = tId;
                row.Attributes["data-done"] = task.Done ? "true" : "false";
                rows.Add(row);
            }

            return new Div
            {
                Class = "flex flex-col gap-2",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-2 px-0.5",
                        Children =
                        [
                            new Span
                            {
                                Class = isOverdue ? "text-xs font-semibold text-danger" : "text-xs font-semibold text-foreground",
                                Children = [new UIText(heading)],
                            },
                            new Span { Class = "text-[11px] text-muted tabular-nums", Children = [new UIText(tasks.Count.ToString(CultureInfo.InvariantCulture))] },
                        ],
                    },
                    new Div { Class = "flex flex-col gap-1.5", Children = rows },
                ],
            };
        }

        private static Node BuildMetricCard(string label, double value, string prefix, string locale, string slot, bool isSuccess = false)
        {
            var card = new Div
            {
                Class = "flex flex-col gap-1 rounded-[12px] border border-border-subtle bg-surface-raised/60 p-3.5",
                Children =
                [
                    new Span { Class = "text-[11px] font-medium text-muted", Children = [new UIText(label)] },
                    new AnimatedCounter
                    {
                        Value = value,
                        Prefix = string.IsNullOrEmpty(prefix) ? null : prefix,
                        Format = "N0",
                        CultureName = locale,
                        Class = isSuccess
                            ? "text-lg font-semibold tracking-tight text-success tabular-nums"
                            : "text-lg font-semibold tracking-tight text-foreground tabular-nums",
                    },
                ],
            };
            card.Attributes["data-slot"] = slot;
            return card;
        }
    }
}
