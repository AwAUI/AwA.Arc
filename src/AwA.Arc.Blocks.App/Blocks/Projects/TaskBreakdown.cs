using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using ArcInput = AwA.Arc.Input;
using ArcSelect = AwA.Arc.Select;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Task-to-subtasks planner: parent task, editable subtasks with estimate & assignee, move up/down reorder, workload bars, and Create action.</summary>
public sealed partial class TaskBreakdown : Component
{
    public sealed record SubtaskDraft(string Id, string Title, int Hours, string Assignee);

    private static readonly string[] Assignees = ["Maya Lin", "Devon Brooks", "Alex Rivera", "Claire Zhou"];

    private readonly State<List<SubtaskDraft>> _subtasks = new(DefaultSubtasks());
    private readonly State<bool> _created = new(false);
    private int _seq = 5;

    public string ParentTitle { get; set; } = "Launch SAML SSO & SCIM directory sync";
    public string ParentSummary { get; set; } = "End-to-end enterprise authentication with Okta/Entra provisioning and audit events.";
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    private static List<SubtaskDraft> DefaultSubtasks() =>
    [
        new("st1", "Implement SAML assertion parser & signature verifier", 6, "Alex Rivera"),
        new("st2", "Build SCIM /Users and /Groups sync endpoints", 8, "Maya Lin"),
        new("st3", "Design workspace SSO configuration & domain claim UI", 5, "Devon Brooks"),
        new("st4", "Add integration tests for IdP-initiated login", 4, "Claire Zhou"),
    ];

    protected override Node Build()
    {
        var tasks = _subtasks.Value;
        int totalHours = tasks.Sum(t => t.Hours);
        bool created = _created.Value;

        var header = BlockParts.HeaderBar(
            ParentTitle,
            ParentSummary,
            new Badge { Variant = BadgeVariant.Secondary, Children = [new UIText(tasks.Count.ToString(CultureInfo.InvariantCulture) + " subtasks · " + totalHours.ToString(CultureInfo.InvariantCulture) + "h total")] },
            ArcIcons.ListTodo);

        var assigneeOptions = Assignees.Select(a => new SelectOption(a, a)).ToArray();

        var listNodes = new NodeList();
        for (int i = 0; i < tasks.Count; i++)
        {
            int idx = i;
            var task = tasks[i];
            string sid = task.Id;

            listNodes.Add(new Div
            {
                Class = "flex items-center gap-2.5 rounded-panel border border-border bg-surface-raised p-3 flex-wrap",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-1 shrink-0",
                        Children =
                        [
                            new ArcButton
                            {
                                Key = "up-" + sid,
                                Variant = ButtonVariant.Ghost,
                                Size = ControlSize.Small,
                                Disabled = idx == 0,
                                OnClick = _ => Move(idx, idx - 1),
                                Children = [BlockParts.Glyph(ArcIcons.ArrowUp, "size-3.5")],
                            },
                            new ArcButton
                            {
                                Key = "dn-" + sid,
                                Variant = ButtonVariant.Ghost,
                                Size = ControlSize.Small,
                                Disabled = idx == tasks.Count - 1,
                                OnClick = _ => Move(idx, idx + 1),
                                Children = [BlockParts.Glyph(ArcIcons.ArrowDown, "size-3.5")],
                            },
                        ],
                    },
                    new ArcInput
                    {
                        Key = "ttl-" + sid,
                        Value = task.Title,
                        ValueChanged = v => UpdateTask(sid, t => t with { Title = v }),
                        Size = ControlSize.Small,
                        Class = "flex-1 min-w-[200px]",
                    },
                    new ArcSelect
                    {
                        Key = "asg-" + sid,
                        Value = task.Assignee,
                        ValueChanged = v => UpdateTask(sid, t => t with { Assignee = v }),
                        Size = ControlSize.Small,
                        Class = "w-36",
                        Options = assigneeOptions,
                    },
                    new ArcSelect
                    {
                        Key = "hrs-" + sid,
                        Value = task.Hours.ToString(CultureInfo.InvariantCulture),
                        ValueChanged = v =>
                        {
                            if (int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out int h))
                            {
                                UpdateTask(sid, t => t with { Hours = h });
                            }
                        },
                        Size = ControlSize.Small,
                        Class = "w-20",
                        Options = [new("2", "2h"), new("4", "4h"), new("5", "5h"), new("6", "6h"), new("8", "8h"), new("12", "12h")],
                    },
                    new ArcButton
                    {
                        Key = "rm-" + sid,
                        Variant = ButtonVariant.Ghost,
                        Size = ControlSize.Small,
                        OnClick = _ => _subtasks.Value = tasks.Where(x => !string.Equals(x.Id, sid, StringComparison.Ordinal)).ToList(),
                        Children = [BlockParts.Glyph(ArcIcons.X, "size-3.5 text-muted")],
                    },
                ],
            });
        }

        // Per-assignee workload breakdown
        var loadBars = new NodeList();
        int maxLoad = Math.Max(12, Assignees.Max(a => tasks.Where(t => string.Equals(t.Assignee, a, StringComparison.Ordinal)).Sum(t => t.Hours)));
        foreach (string person in Assignees)
        {
            int hrs = tasks.Where(t => string.Equals(t.Assignee, person, StringComparison.Ordinal)).Sum(t => t.Hours);
            loadBars.Add(new Div
            {
                Class = "flex flex-col gap-1",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between text-xs",
                        Children =
                        [
                            new Span { Class = "font-medium text-foreground", Children = [new UIText(person)] },
                            new Span { Class = "text-muted tabular-nums", Children = [new UIText(hrs.ToString(CultureInfo.InvariantCulture) + "h")] },
                        ],
                    },
                    BlockParts.ProgressBar(hrs / (double)maxLoad, hrs > 10 ? "bg-warning" : "bg-accent", "h-1.5"),
                ],
            });
        }

        var body = new NodeList
        {
            header,
            new Div
            {
                Class = "flex flex-col gap-4 p-5",
                Children =
                [
                    new Div { Class = "flex flex-col gap-2", Children = listNodes },
                    new Div
                    {
                        Class = "rounded-panel border border-border bg-surface-muted/30 p-4 flex flex-col gap-2.5",
                        Children =
                        [
                            new Span { Class = "text-[11px] font-semibold uppercase tracking-wide text-muted", Children = [new UIText("Workload by assignee")] },
                            new Div { Class = "grid grid-cols-1 sm:grid-cols-2 gap-3", Children = loadBars },
                        ],
                    },
                ],
            },
        };

        if (created)
        {
            body.Add(new Div
            {
                Class = "px-5 pb-4",
                Children =
                [
                    new Alert
                    {
                        Tone = AlertTone.Success,
                        Title = "Created " + tasks.Count.ToString(CultureInfo.InvariantCulture) + " subtasks (" + totalHours.ToString(CultureInfo.InvariantCulture) + "h estimated)",
                        Description = "All subtasks have been added to Sprint 24 and assigned.",
                    },
                ],
            });
        }

        body.Add(new Div
        {
            Class = "flex items-center justify-between gap-2 border-t border-border-subtle bg-surface-muted/30 px-5 py-3.5 flex-wrap",
            Children =
            [
                new ArcButton
                {
                    Variant = ButtonVariant.Secondary,
                    Size = ControlSize.Small,
                    OnClick = _ =>
                    {
                        int id = ++_seq;
                        var next = new List<SubtaskDraft>(tasks)
                        {
                            new("st" + id.ToString(CultureInfo.InvariantCulture), "New follow-up subtask", 2, Assignees[id % Assignees.Length]),
                        };
                        _subtasks.Value = next;
                        _created.Value = false;
                    },
                    Children = [BlockParts.Glyph(ArcIcons.Plus, "size-3.5"), new UIText("Add subtask")],
                },
                new ArcButton
                {
                    Variant = ButtonVariant.Primary,
                    Size = ControlSize.Small,
                    Disabled = tasks.Count == 0,
                    OnClick = _ => _created.Value = true,
                    Children = [BlockParts.Glyph(ArcIcons.Check, "size-3.5"), new UIText(created ? "Subtasks created" : "Create " + tasks.Count.ToString(CultureInfo.InvariantCulture) + " subtasks")],
                },
            ],
        });

        body.Add(new BlockAnnouncer { Message = created ? "Created subtasks" : null });

        return BlockParts.Shell("arc-block-task-breakdown", Class, Rest, body);
    }

    private void UpdateTask(string sid, Func<SubtaskDraft, SubtaskDraft> map)
    {
        _subtasks.Value = _subtasks.Value.Select(t => string.Equals(t.Id, sid, StringComparison.Ordinal) ? map(t) : t).ToList();
        _created.Value = false;
    }

    private void Move(int from, int to)
    {
        var list = new List<SubtaskDraft>(_subtasks.Value);
        if (from < 0 || to < 0 || from >= list.Count || to >= list.Count) return;
        (list[from], list[to]) = (list[to], list[from]);
        _subtasks.Value = list;
    }
}
