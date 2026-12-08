using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
using AwA.Arc.Gallery.Catalog;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

/// <summary>
/// Dedicated 1:1 ArcGallery showcase for <see cref="SwipeActions"/>, reproducing the three official demos
/// (<c>Inbox</c>, <c>OwnActions</c>, <c>RestingOpen</c>) plus an interactive playground.
/// Registered via <see cref="ComponentDemoRegistry.RegisterComponent"/> to take precedence over the batch fallback.
/// </summary>
public static partial class SwipeActionsDemo
{
    #pragma warning disable CA2255
    [ModuleInitializer]
    #pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("swipe-actions", BuildSpec);
    }

    public static ComponentPageSpec BuildSpec() => new(
        [
            new ComponentDemoSection(
                "Inbox",
                "Touch-first mail triage: swipe right to toggle Unread (keeps the row), swipe left to Archive or Delete (full swipe commits the outermost action, collapses the row, and offers Undo), or open any row's More actions menu.",
                _ => new InboxDemo(),
                """
                new SwipeActions
                {
                    Label = "Inbox",
                    MoreButtonOpensMenu = true,
                    DeferInvokeUntilCollapsed = true,
                    HideWhenEmpty = true,
                    LeadingActions =
                    [
                        new("unread", "Unread", ArcIcons.Mail, SwipeActionTone.Accent) { KeepsRow = true },
                    ],
                    TrailingActions =
                    [
                        new("archive", "Archive", ArcIcons.Archive, SwipeActionTone.Neutral),
                        new("delete", "Delete", ArcIcons.Trash2, SwipeActionTone.Danger),
                    ],
                    Items = inboxItems,
                    OnActionInvoked = (id, action) => HandleMessageAction(id, action),
                };
                """,
                IsHero: true,
                Playground: BuildPlayground()),
            new ComponentDemoSection(
                "Rows with their own actions",
                "Individual SwipeActionsRow elements can declare their own leading and trailing actions and override IsFullSwipeEnabled (for example disabling full swipe on a review row so destructive actions require a deliberate tap).",
                _ => new OwnActionsDemo(),
                """
                new SwipeActions
                {
                    Label = "Tasks",
                    MoreButtonOpensMenu = true,
                    DeferInvokeUntilCollapsed = true,
                    Children =
                    [
                        new SwipeActionsRow
                        {
                            Label = "Review pull request #418",
                            IsFullSwipeEnabled = false,
                            LeadingActions = [new("done", "Done", ArcIcons.Check, SwipeActionTone.Accent)],
                            TrailingActions =
                            [
                                new("flag", "Flag", ArcIcons.Flag) { KeepsRow = true },
                                new("delete", "Delete", ArcIcons.Trash2, SwipeActionTone.Danger),
                            ],
                            Content = taskContent,
                        },
                    ],
                };
                """),
            new ComponentDemoSection(
                "Resting open",
                "Set DefaultOpenSide = SwipeActionSide.Trailing (or call row.Open(SwipeActionSide.Trailing)) to reveal a row's actions immediately at 76 px per action. Tapping outside, pressing Escape, or swiping a sibling row smoothly puts it away.",
                _ => new RestingOpenDemo(),
                """
                new SwipeActions
                {
                    Label = "Notifications",
                    MoreButtonOpensMenu = true,
                    DeferInvokeUntilCollapsed = true,
                    Children =
                    [
                        new SwipeActionsRow
                        {
                            Label = "Your export is ready",
                            DefaultOpenSide = SwipeActionSide.Trailing,
                            TrailingActions =
                            [
                                new("mute", "Mute", ArcIcons.BellOff) { KeepsRow = true },
                                new("dismiss", "Dismiss", ArcIcons.X, SwipeActionTone.Danger),
                            ],
                            Content = exportNotification,
                        },
                    ],
                };
                """),
        ],
        [
            new("Label", "string", "\"Swipe actions list\"", "Accessible name of the list (e.g. \"Inbox\", \"Tasks\", \"Notifications\")."),
            new("Items", "IReadOnlyList<SwipeActionsItem>", "[]", "Data-driven rows coordinated so at most one row stays open at a time."),
            new("Children", "NodeList?", "null", "Inline SwipeActionsRow children inheriting the list's SwipeActionsGroup and default actions."),
            new("LeadingActions / TrailingActions", "IReadOnlyList<SwipeAction>", "[]", "Shared actions revealed under the left (swipe right) or right (swipe left) edges; outermost commits on full swipe."),
            new("IsFullSwipeEnabled", "bool / bool?", "true / null", "Allows a long swipe past max(openWidth + 48 px, 56% width) to commit the outermost action."),
            new("MoreButtonOpensMenu", "bool / bool?", "false / null", "When true, clicking the 32 px ellipsis button opens the Arc floating More actions menu (176 px min-width, 6 px gap)."),
            new("DeferInvokeUntilCollapsed", "bool / bool?", "false / null", "When true, removing actions wait for the slide-away + 120 ms height collapse + 340 ms fade before invoking callbacks."),
            new("SeparatorInset", "double", "16", "Left inset in px of each row's 1 px bottom hairline separator."),
            new("ActionExtent", "double", "76", "Resting width in px of each revealed action column."),
            new("DefaultOpenSide / OpenSide", "SwipeActionSide", "None", "Initial or controlled resting-open side on a SwipeActionsRow."),
            new("HideWhenEmpty", "bool", "false", "Hides the outer surface frame when all rows have been removed."),
            new("Group", "SwipeActionsGroup?", "null", "Optional external coordinator synchronizing single-open behavior across rows or lists."),
            new("OnActionInvoked / ActionInvoked", "Action<...>", "null", "Invoked when any leading or trailing action is committed by full swipe, tap, or menu."),
        ],
        Guidance: "Use SwipeActions for short, touch-first triage lists such as mail, notifications, or tasks. Place destructive actions outermost with Tone = Danger, keep at most two actions per side, mark state toggles with KeepsRow = true, and offer an Undo path for removing actions.");

    private static ComponentPlaygroundSpec BuildPlayground() => new(
        "SwipeActions",
        [
            new PlaygroundKnob("IsFullSwipeEnabled", PlaygroundKnobKind.Switch, true, Group: "Behavior"),
            new PlaygroundKnob("MoreButtonOpensMenu", PlaygroundKnobKind.Switch, true, Group: "Behavior"),
            new PlaygroundKnob("ActionExtent", PlaygroundKnobKind.Number, 76.0, Group: "Geometry", Min: 60, Max: 96, Step: 4, IsInteger: true),
            new PlaygroundKnob("SeparatorInset", PlaygroundKnobKind.Number, 16.0, Group: "Geometry", Min: 0, Max: 68, Step: 4, IsInteger: true),
        ],
        (knobs, _) =>
        {
            bool fullSwipe = !knobs.TryGetValue("IsFullSwipeEnabled", out var fs) || Convert.ToBoolean(fs, CultureInfo.InvariantCulture);
            bool moreMenu = !knobs.TryGetValue("MoreButtonOpensMenu", out var mm) || Convert.ToBoolean(mm, CultureInfo.InvariantCulture);
            double extent = knobs.TryGetValue("ActionExtent", out var ex) ? Convert.ToDouble(ex, CultureInfo.InvariantCulture) : 76.0;
            double inset = knobs.TryGetValue("SeparatorInset", out var si) ? Convert.ToDouble(si, CultureInfo.InvariantCulture) : 16.0;

            return new InboxDemo
            {
                FullSwipeEnabled = fullSwipe,
                MoreOpensMenu = moreMenu,
                ActionExtent = extent,
                SeparatorInset = inset,
            };
        },
        knobs =>
        {
            bool fullSwipe = !knobs.TryGetValue("IsFullSwipeEnabled", out var fs) || Convert.ToBoolean(fs, CultureInfo.InvariantCulture);
            bool moreMenu = !knobs.TryGetValue("MoreButtonOpensMenu", out var mm) || Convert.ToBoolean(mm, CultureInfo.InvariantCulture);
            return string.Create(
                CultureInfo.InvariantCulture,
                $"<SwipeActions Label=\"Inbox\" IsFullSwipeEnabled=\"{(fullSwipe ? "true" : "false")}\" MoreButtonOpensMenu=\"{(moreMenu ? "true" : "false")}\" />");
        },
        knobs =>
        {
            bool fullSwipe = !knobs.TryGetValue("IsFullSwipeEnabled", out var fs) || Convert.ToBoolean(fs, CultureInfo.InvariantCulture);
            bool moreMenu = !knobs.TryGetValue("MoreButtonOpensMenu", out var mm) || Convert.ToBoolean(mm, CultureInfo.InvariantCulture);
            double extent = knobs.TryGetValue("ActionExtent", out var ex) ? Convert.ToDouble(ex, CultureInfo.InvariantCulture) : 76.0;
            double inset = knobs.TryGetValue("SeparatorInset", out var si) ? Convert.ToDouble(si, CultureInfo.InvariantCulture) : 16.0;
            return string.Create(
                CultureInfo.InvariantCulture,
                $$"""
                new SwipeActions
                {
                    Label = "Inbox",
                    IsFullSwipeEnabled = {{(fullSwipe ? "true" : "false")}},
                    MoreButtonOpensMenu = {{(moreMenu ? "true" : "false")}},
                    DeferInvokeUntilCollapsed = true,
                    LeadingActions = [new("unread", "Unread", ArcIcons.Mail, SwipeActionTone.Accent) { KeepsRow = true }],
                    TrailingActions =
                    [
                        new("archive", "Archive", ArcIcons.Archive, SwipeActionTone.Neutral),
                        new("delete", "Delete", ArcIcons.Trash2, SwipeActionTone.Danger),
                    ],
                    // ActionExtent = {{extent:0}}, SeparatorInset = {{inset:0}}
                };
                """);
        });

    /// <summary>Official ArcGallery <c>Inbox.axaml</c> demo: 4 mail threads with Avatar, unread state, Undo &amp; Reset.</summary>
    public sealed partial class InboxDemo : Component
    {
        public sealed record Message(
            string Id,
            string Sender,
            string Subject,
            string Preview,
            string Time,
            bool IsUnread);

        private static readonly Message[] s_initial =
        [
            new("m1", "Maya Chen", "Design review moved to Thursday", "The room is booked from 2pm. Bring the latest flows.", "9:41", true),
            new("m2", "Daniel Ortiz", "Contract draft for Fernhill", "Two clauses changed since Monday. Legal wants a reply today.", "8:15", true),
            new("m3", "Priya Nair", "Survey results are in", "Response rate was 38%. The summary deck is in the shared folder.", "Yesterday", false),
            new("m4", "Jonas Weber", "Invoice #2041", "Attached is the invoice for October. Thanks again!", "Mon", false),
        ];

        private static readonly SwipeAction[] s_leading =
        [
            new("unread", "Unread", ArcIcons.Mail, SwipeActionTone.Accent) { KeepsRow = true },
        ];

        private static readonly SwipeAction[] s_trailing =
        [
            new("archive", "Archive", ArcIcons.Archive, SwipeActionTone.Neutral),
            new("delete", "Delete", ArcIcons.Trash2, SwipeActionTone.Danger),
        ];

        private readonly State<IReadOnlyList<Message>> _messages = new(s_initial);
        private readonly State<string> _status = new("Swipe a message, or use its menu.");
        private readonly State<Message?> _lastRemoved = new((Message?)null);
        private readonly State<int> _lastRemovedIndex = new(0);
        private readonly State<bool> _showRecovery = new(false);

        public bool FullSwipeEnabled { get; set; } = true;
        public bool MoreOpensMenu { get; set; } = true;
        public double ActionExtent { get; set; } = SwipeActionsMath.DefaultActionExtent;
        public double SeparatorInset { get; set; } = SwipeActionsMath.DefaultSeparatorInset;

        protected override Node Build()
        {
            var messages = _messages.Value;
            string remainingText = messages.Count == 0
                ? "All caught up"
                : string.Create(CultureInfo.InvariantCulture, $"{messages.Count} left to triage");

            var rows = new NodeList(messages.Count);
            for (int i = 0; i < messages.Count; i++)
            {
                var msg = messages[i];
                rows.Add(new SwipeActionsRow
                {
                    Key = msg.Id,
                    RowId = msg.Id,
                    Label = msg.Subject,
                    ActionExtent = ActionExtent,
                    SeparatorInset = SeparatorInset,
                    Content = BuildMessageContent(msg),
                });
            }

            var children = new NodeList(4)
            {
                new Div
                {
                    Class = "flex w-full items-center justify-between px-0.5",
                    Children =
                    [
                        new UIText("Inbox") { Class = "text-[15px] font-semibold text-foreground" },
                        new UIText(remainingText) { Class = "text-[13px] text-muted" },
                    ],
                },
                new SwipeActions
                {
                    Label = "Inbox",
                    IsFullSwipeEnabled = FullSwipeEnabled,
                    MoreButtonOpensMenu = MoreOpensMenu,
                    DeferInvokeUntilCollapsed = true,
                    HideWhenEmpty = true,
                    LeadingActions = s_leading,
                    TrailingActions = s_trailing,
                    ActionInvoked = OnActionInvoked,
                    Children = rows,
                },
                new UIText(_status.Value)
                {
                    Class = "px-0.5 text-[13px] text-secondary",
                },
            };

            if (_showRecovery.Value)
            {
                var recoveryChildren = new NodeList(2);
                if (_lastRemoved.Value is not null)
                {
                    recoveryChildren.Add(new ArcButton
                    {
                        Variant = ButtonVariant.Ghost,
                        Size = ControlSize.Small,
                        OnClick = _ => UndoLast(),
                        Children = [new UIText("Undo")],
                    });
                }
                recoveryChildren.Add(new ArcButton
                {
                    Variant = ButtonVariant.Secondary,
                    Size = ControlSize.Small,
                    OnClick = _ => ResetInbox(),
                    Children = [new UIText("Reset inbox")],
                });
                children.Add(new Div
                {
                    Class = "flex flex-wrap items-center gap-2",
                    Children = recoveryChildren,
                });
            }

            return new Div
            {
                Class = "flex w-full max-w-[400px] flex-col gap-3",
                Children = children,
            };
        }

        private static Node BuildMessageContent(Message msg) => new Div
        {
            Class = "flex w-full items-center gap-3",
            Children =
            [
                new Avatar
                {
                    Name = msg.Sender,
                    Size = ControlSize.Medium,
                },
                new Div
                {
                    Class = "flex min-w-0 flex-1 flex-col gap-0.5",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center justify-between gap-2",
                            Children =
                            [
                                new UIText(msg.Sender)
                                {
                                    Class = msg.IsUnread
                                        ? "truncate text-[13px] font-semibold text-foreground"
                                        : "truncate text-[13px] font-normal text-foreground",
                                },
                                new UIText(msg.Time)
                                {
                                    Class = "shrink-0 text-[12px] text-muted",
                                },
                            ],
                        },
                        new UIText(msg.Subject)
                        {
                            Class = "truncate text-[13px] text-foreground",
                        },
                        new UIText(msg.Preview)
                        {
                            Class = "truncate text-[12px] text-muted",
                        },
                    ],
                },
            ],
        };

        private void OnActionInvoked(SwipeActionInvokedEventArgs e)
        {
            var list = _messages.Peek();
            int idx = -1;
            for (int i = 0; i < list.Count; i++)
            {
                if (string.Equals(list[i].Id, e.RowId, StringComparison.Ordinal))
                {
                    idx = i;
                    break;
                }
            }
            if (idx < 0)
            {
                return;
            }

            var message = list[idx];
            if (e.Action.KeepsRow)
            {
                bool nextUnread = !message.IsUnread;
                _messages.Value = list.Select(m => m.Id == message.Id ? m with { IsUnread = nextUnread } : m).ToArray();
                _status.Value = $"Marked “{message.Subject}” as {(nextUnread ? "unread" : "read")}.";
                return;
            }

            _lastRemovedIndex.Value = idx;
            _lastRemoved.Value = message;
            _messages.Value = list.Where(m => m.Id != message.Id).ToArray();
            _showRecovery.Value = true;
            _status.Value = $"{(e.Action.Tone == SwipeActionTone.Danger ? "Deleted" : "Archived")} “{message.Subject}”.";
        }

        private void UndoLast()
        {
            if (_lastRemoved.Peek() is not { } removed)
            {
                return;
            }
            var next = _messages.Peek().ToList();
            int insertAt = Math.Clamp(_lastRemovedIndex.Peek(), 0, next.Count);
            next.Insert(insertAt, removed);
            _messages.Value = next;
            _lastRemoved.Value = null;
            _status.Value = "Restored.";
        }

        private void ResetInbox()
        {
            _messages.Value = s_initial;
            _lastRemoved.Value = null;
            _showRecovery.Value = false;
            _status.Value = "Swipe a message, or use its menu.";
        }
    }

    /// <summary>Official ArcGallery <c>OwnActions.axaml</c> demo: per-row actions and full-swipe disabled on PR review.</summary>
    public sealed partial class OwnActionsDemo : Component
    {
        private sealed record TaskItem(string Id, string Title, string? Subtitle, bool? FullSwipe, bool Flagged);

        private static readonly TaskItem[] s_initial =
        [
            new("t1", "Write the release notes", null, null, false),
            new("t2", "Review pull request #418", "Full swipe off: tap the revealed action", false, false),
            new("t3", "Book flights for the offsite", null, null, false),
        ];

        private static readonly SwipeAction[] s_taskLeading =
        [
            new("done", "Done", ArcIcons.Check, SwipeActionTone.Accent),
        ];

        private static readonly SwipeAction[] s_taskTrailing =
        [
            new("flag", "Flag", ArcIcons.Flag, SwipeActionTone.Neutral) { KeepsRow = true },
            new("delete", "Delete", ArcIcons.Trash2, SwipeActionTone.Danger),
        ];

        private readonly State<IReadOnlyList<TaskItem>> _tasks = new(s_initial);

        protected override Node Build()
        {
            var tasks = _tasks.Value;
            var rows = new NodeList(tasks.Count);
            for (int i = 0; i < tasks.Count; i++)
            {
                var task = tasks[i];
                Node content = task.Subtitle is not null
                    ? new Div
                    {
                        Class = "flex flex-col gap-0.5",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex items-center gap-2",
                                Children =
                                [
                                    new UIText(task.Title) { Class = "text-[14px] text-foreground" },
                                    task.Flagged ? new Badge { Variant = BadgeVariant.Warning, Children = [new UIText("Flagged")] } : new Fragment([]),
                                ],
                            },
                            new UIText(task.Subtitle) { Class = "text-[13px] text-secondary" },
                        ],
                    }
                    : new Div
                    {
                        Class = "flex items-center gap-2",
                        Children =
                        [
                            new UIText(task.Title) { Class = "text-[14px] text-foreground" },
                            task.Flagged ? new Badge { Variant = BadgeVariant.Warning, Children = [new UIText("Flagged")] } : new Fragment([]),
                        ],
                    };

                rows.Add(new SwipeActionsRow
                {
                    Key = task.Id,
                    RowId = task.Id,
                    Label = task.Title,
                    IsFullSwipeEnabled = task.FullSwipe,
                    LeadingActions = s_taskLeading,
                    TrailingActions = s_taskTrailing,
                    Content = content,
                });
            }

            var containerChildren = new NodeList(2)
            {
                new SwipeActions
                {
                    Label = "Tasks",
                    MoreButtonOpensMenu = true,
                    DeferInvokeUntilCollapsed = true,
                    HideWhenEmpty = true,
                    ActionInvoked = e =>
                    {
                        if (e.Action.KeepsRow)
                        {
                            _tasks.Value = _tasks.Peek().Select(t => t.Id == e.RowId ? t with { Flagged = !t.Flagged } : t).ToArray();
                        }
                        else
                        {
                            _tasks.Value = _tasks.Peek().Where(t => t.Id != e.RowId).ToArray();
                        }
                    },
                    Children = rows,
                },
            };

            if (tasks.Count < s_initial.Length)
            {
                containerChildren.Add(new Div
                {
                    Class = "flex items-center gap-2",
                    Children =
                    [
                        new ArcButton
                        {
                            Variant = ButtonVariant.Secondary,
                            Size = ControlSize.Small,
                            OnClick = _ => _tasks.Value = s_initial,
                            Children = [new UIText("Reset tasks")],
                        },
                    ],
                });
            }

            return new Div
            {
                Class = "flex w-full max-w-[440px] flex-col gap-3",
                Children = containerChildren,
            };
        }
    }

    /// <summary>Official ArcGallery <c>RestingOpen.axaml</c> demo: notifications with Export resting open on Trailing.</summary>
    public sealed partial class RestingOpenDemo : Component
    {
        private sealed record NotificationItem(string Id, string Title, string Subtitle, bool HasMute, bool DefaultOpen, bool Muted);

        private static readonly NotificationItem[] s_initial =
        [
            new("n1", "Your export is ready", "orders-2024.csv · 2.4 MB", HasMute: true, DefaultOpen: true, Muted: false),
            new("n2", "New sign-in from Safari", "Berlin, Germany · just now", HasMute: false, DefaultOpen: false, Muted: false),
        ];

        private static readonly SwipeAction[] s_exportTrailing =
        [
            new("mute", "Mute", ArcIcons.BellOff, SwipeActionTone.Neutral) { KeepsRow = true },
            new("dismiss", "Dismiss", ArcIcons.X, SwipeActionTone.Danger),
        ];

        private static readonly SwipeAction[] s_signInTrailing =
        [
            new("dismiss", "Dismiss", ArcIcons.X, SwipeActionTone.Danger),
        ];

        private readonly State<IReadOnlyList<NotificationItem>> _items = new(s_initial);

        protected override Node Build()
        {
            var items = _items.Value;
            var rows = new NodeList(items.Count);
            for (int i = 0; i < items.Count; i++)
            {
                var item = items[i];
                rows.Add(new SwipeActionsRow
                {
                    Key = item.Id,
                    RowId = item.Id,
                    Label = item.Title,
                    DefaultOpenSide = item.DefaultOpen ? SwipeActionSide.Trailing : SwipeActionSide.None,
                    TrailingActions = item.HasMute ? s_exportTrailing : s_signInTrailing,
                    Content = new Div
                    {
                        Class = "flex flex-col gap-0.5",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex items-center gap-2",
                                Children =
                                [
                                    new UIText(item.Title) { Class = "text-[14px] text-foreground" },
                                    item.Muted ? new Badge { Variant = BadgeVariant.Default, Children = [new UIText("Muted")] } : new Fragment([]),
                                ],
                            },
                            new UIText(item.Subtitle) { Class = "text-[13px] text-secondary" },
                        ],
                    },
                });
            }

            var containerChildren = new NodeList(2)
            {
                new SwipeActions
                {
                    Label = "Notifications",
                    MoreButtonOpensMenu = true,
                    DeferInvokeUntilCollapsed = true,
                    HideWhenEmpty = true,
                    ActionInvoked = e =>
                    {
                        if (e.Action.KeepsRow)
                        {
                            _items.Value = _items.Peek().Select(n => n.Id == e.RowId ? n with { Muted = !n.Muted } : n).ToArray();
                        }
                        else
                        {
                            _items.Value = _items.Peek().Where(n => n.Id != e.RowId).ToArray();
                        }
                    },
                    Children = rows,
                },
            };

            if (items.Count < s_initial.Length)
            {
                containerChildren.Add(new Div
                {
                    Class = "flex items-center gap-2",
                    Children =
                    [
                        new ArcButton
                        {
                            Variant = ButtonVariant.Secondary,
                            Size = ControlSize.Small,
                            OnClick = _ => _items.Value = s_initial,
                            Children = [new UIText("Reset notifications")],
                        },
                    ],
                });
            }

            return new Div
            {
                Class = "flex w-full max-w-[440px] flex-col gap-3",
                Children = containerChildren,
            };
        }
    }
}
