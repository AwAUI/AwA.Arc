using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Scheduled task bar displayed inside <see cref="GanttTimeline"/>.</summary>
public sealed record GanttTaskItem(
    string Id,
    string PhaseId,
    string Title,
    string Owner,
    int StartDay,
    int DurationDays,
    BlockStatusTone Tone,
    string? DependsOnId = null);

/// <summary>
/// Project timeline screen with Day/Week/Month zoom switcher, collapsible project phases,
/// interactive task bars with shift left/right and resize controls, automatic dependency conflict badges,
/// and Undo last schedule change.
/// </summary>
public sealed partial class GanttTimeline : Component
{
    private static readonly SegmentedOption[] ZoomOptions =
    [
        new("Day", "Day"),
        new("Week", "Week"),
        new("Month", "Month"),
    ];

    private static readonly (string Id, string Name)[] Phases =
    [
        ("phase-1", "Phase 1 · Discovery & Spec"),
        ("phase-2", "Phase 2 · Core Implementation"),
        ("phase-3", "Phase 3 · Verification & Launch"),
    ];

    private readonly State<string> _zoom = new("Week");
    private readonly State<HashSet<string>> _collapsedPhases = new(() => new HashSet<string>(StringComparer.Ordinal));
    private readonly State<List<GanttTaskItem>> _tasks = new(CreateDefaultTasks);
    private readonly State<List<GanttTaskItem>?> _undoSnapshot = new((List<GanttTaskItem>?)null);
    private readonly State<string?> _selectedTaskId = new("t-3");
    private readonly State<string> _announcement = new("");

    public string Title { get; set; } = "Gantt timeline";
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        string zoom = _zoom.Value;
        var tasks = _tasks.Value;
        var collapsed = _collapsedPhases.Value;
        int totalUnits = zoom switch
        {
            "Day" => 14,
            "Month" => 30,
            _ => 21,
        };

        var taskLookup = new Dictionary<string, GanttTaskItem>(StringComparer.Ordinal);
        for (int i = 0; i < tasks.Count; i++)
        {
            taskLookup[tasks[i].Id] = tasks[i];
        }

        int conflictCount = 0;
        for (int i = 0; i < tasks.Count; i++)
        {
            if (HasDependencyConflict(tasks[i], taskLookup))
            {
                conflictCount++;
            }
        }

        var actions = new Div
        {
            Class = "flex items-center gap-2 flex-wrap",
            Children =
            [
                conflictCount > 0
                    ? new Badge
                    {
                        Variant = BadgeVariant.Danger,
                        ShowDot = true,
                        Children = [new UIText(conflictCount.ToString(CultureInfo.InvariantCulture) + " dependency conflict" + (conflictCount == 1 ? "" : "s"))],
                    }
                    : new Badge
                    {
                        Variant = BadgeVariant.Success,
                        ShowDot = true,
                        Children = [new UIText("No conflicts")],
                    },
                new ArcButton
                {
                    Variant = ButtonVariant.Secondary,
                    Size = ControlSize.Small,
                    Disabled = _undoSnapshot.Value is null,
                    OnClick = _ => UndoSchedule(),
                    Children = [BlockParts.Glyph(ArcIcons.Undo2, "size-3.5"), new UIText("Undo")],
                },
                new SegmentedControl
                {
                    Options = ZoomOptions,
                    Value = zoom,
                    ValueChanged = z =>
                    {
                        _zoom.Value = z;
                        _announcement.Value = "Zoomed timeline to " + z + " view";
                    },
                    Size = ControlSize.Small,
                },
            ],
        };

        var selectedTask = tasks.FirstOrDefault(t => string.Equals(t.Id, _selectedTaskId.Value, StringComparison.Ordinal));
        Node? toolbar = selectedTask is not null ? BuildTaskToolbar(selectedTask, taskLookup) : null;

        var timelineRows = new NodeList { BuildScaleHeader(zoom, totalUnits) };
        for (int p = 0; p < Phases.Length; p++)
        {
            var (phaseId, phaseName) = Phases[p];
            var phaseTasks = tasks.Where(t => string.Equals(t.PhaseId, phaseId, StringComparison.Ordinal)).ToList();
            bool isCollapsed = collapsed.Contains(phaseId);
            string capturedPhaseId = phaseId;

            var phaseBtn = new UIButton
            {
                Class = "flex w-full items-center justify-between gap-2 border-t border-border-subtle bg-surface-muted/45 px-3.5 py-2 text-left cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                OnClick = _ => TogglePhase(capturedPhaseId, phaseName),
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-2",
                        Children =
                        [
                            BlockParts.Glyph(isCollapsed ? ArcIcons.ChevronRight : ArcIcons.ChevronDown, "size-3.5 text-muted"),
                            new Span { Class = "text-xs font-semibold text-foreground", Children = [new UIText(phaseName)] },
                        ],
                    },
                    new Badge { Variant = BadgeVariant.Default, Children = [new UIText(phaseTasks.Count.ToString(CultureInfo.InvariantCulture) + " tasks")] },
                ],
            };
            phaseBtn.Attributes["type"] = "button";
            timelineRows.Add(phaseBtn);

            if (!isCollapsed)
            {
                for (int ti = 0; ti < phaseTasks.Count; ti++)
                {
                    timelineRows.Add(BuildTaskRow(phaseTasks[ti], taskLookup, totalUnits));
                }
            }
        }

        var board = new Div
        {
            Class = "overflow-hidden rounded-panel border border-border bg-surface",
            Children = timelineRows,
        };

        var shell = new ScreenShell
        {
            Title = Title,
            Subtitle = "Shift or resize task bars to inspect dependency conflicts across project phases",
            Icon = ArcIcons.CalendarRange,
            Actions = actions,
            Toolbar = toolbar,
            Children = [board],
        };

        var root = new Div
        {
            Children =
            [
                shell,
                new BlockAnnouncer { Message = _announcement.Value },
            ],
        };

        return BlockParts.Style(root, "arc-screen-gantt-timeline", "w-full", Class, Rest);
    }

    private Div BuildTaskToolbar(GanttTaskItem task, Dictionary<string, GanttTaskItem> lookup)
    {
        bool conflict = HasDependencyConflict(task, lookup);
        string id = task.Id;
        return new Div
        {
            Class = "flex w-full items-center justify-between gap-3 flex-wrap",
            Children =
            [
                new Div
                {
                    Class = "flex items-center gap-2 flex-wrap",
                    Children =
                    [
                        new Span { Class = "text-xs font-semibold text-foreground", Children = [new UIText(task.Title)] },
                        new Span
                        {
                            Class = "text-xs text-secondary tabular-nums",
                            Children = [new UIText("Day " + (task.StartDay + 1).ToString(CultureInfo.InvariantCulture) + " – " + (task.StartDay + task.DurationDays).ToString(CultureInfo.InvariantCulture) + " (" + task.DurationDays.ToString(CultureInfo.InvariantCulture) + "d)")],
                        },
                        conflict
                            ? new Badge { Variant = BadgeVariant.Danger, Children = [new UIText("Starts before prerequisite finishes")] }
                            : new Span(),
                    ],
                },
                new Div
                {
                    Class = "flex items-center gap-1.5 flex-wrap",
                    Children =
                    [
                        new ArcButton
                        {
                            Variant = ButtonVariant.Secondary,
                            Size = ControlSize.Small,
                            Disabled = task.StartDay <= 0,
                            OnClick = _ => MutateTask(id, t => t with { StartDay = Math.Max(0, t.StartDay - 1) }, "Shifted " + task.Title + " earlier"),
                            Children = [BlockParts.Glyph(ArcIcons.ChevronLeft, "size-3"), new UIText("Shift -1d")],
                        },
                        new ArcButton
                        {
                            Variant = ButtonVariant.Secondary,
                            Size = ControlSize.Small,
                            OnClick = _ => MutateTask(id, t => t with { StartDay = Math.Min(24, t.StartDay + 1) }, "Shifted " + task.Title + " later"),
                            Children = [new UIText("Shift +1d"), BlockParts.Glyph(ArcIcons.ChevronRight, "size-3")],
                        },
                        new ArcButton
                        {
                            Variant = ButtonVariant.Secondary,
                            Size = ControlSize.Small,
                            Disabled = task.DurationDays <= 1,
                            OnClick = _ => MutateTask(id, t => t with { DurationDays = Math.Max(1, t.DurationDays - 1) }, "Shortened " + task.Title),
                            Children = [BlockParts.Glyph(ArcIcons.Minus, "size-3"), new UIText("1d")],
                        },
                        new ArcButton
                        {
                            Variant = ButtonVariant.Secondary,
                            Size = ControlSize.Small,
                            OnClick = _ => MutateTask(id, t => t with { DurationDays = Math.Min(12, t.DurationDays + 1) }, "Extended " + task.Title),
                            Children = [BlockParts.Glyph(ArcIcons.Plus, "size-3"), new UIText("1d")],
                        },
                    ],
                },
            ],
        };
    }

    private static Div BuildScaleHeader(string zoom, int totalUnits)
    {
        int ticks = zoom switch
        {
            "Day" => 7,
            "Month" => 6,
            _ => 7,
        };
        var tickNodes = new NodeList();
        for (int i = 0; i < ticks; i++)
        {
            string label = zoom switch
            {
                "Day" => "D" + (i * 2 + 1).ToString(CultureInfo.InvariantCulture),
                "Month" => "W" + (i + 1).ToString(CultureInfo.InvariantCulture),
                _ => "Oct " + (12 + i * 3).ToString(CultureInfo.InvariantCulture),
            };
            tickNodes.Add(new Span
            {
                Class = "text-[10px] font-semibold uppercase tracking-wider text-muted tabular-nums",
                Children = [new UIText(label)],
            });
        }

        return new Div
        {
            Class = "grid grid-cols-[240px_minmax(0,1fr)] items-center bg-surface-muted/30 px-3.5 py-2",
            Children =
            [
                new Span { Class = "text-[11px] font-semibold uppercase tracking-wider text-muted", Children = [new UIText("Task · Owner (" + totalUnits.ToString(CultureInfo.InvariantCulture) + "d window)")] },
                new Div { Class = "flex items-center justify-between", Children = tickNodes },
            ],
        };
    }

    private Div BuildTaskRow(GanttTaskItem task, Dictionary<string, GanttTaskItem> lookup, int totalUnits)
    {
        bool selected = string.Equals(_selectedTaskId.Value, task.Id, StringComparison.Ordinal);
        bool conflict = HasDependencyConflict(task, lookup);
        string id = task.Id;

        double leftPct = Math.Clamp(task.StartDay / (double)totalUnits * 100.0, 0, 92);
        double widthPct = Math.Clamp(task.DurationDays / (double)totalUnits * 100.0, 6, 100.0 - leftPct);

        string barTone = conflict
            ? "bg-danger text-white border-danger"
            : task.Tone switch
            {
                BlockStatusTone.Success => "bg-success text-white border-success",
                BlockStatusTone.Warning => "bg-warning text-white border-warning",
                _ => "bg-accent text-accent-foreground border-accent",
            };

        var bar = new UIButton
        {
            Class = BlockParts.Cn(
                "arc-screen-bar absolute top-1.5 h-7 rounded-control border px-2 text-[11px] font-semibold truncate cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                barTone,
                selected ? "ring-2 ring-focus-ring shadow-resting" : null),
            Style = string.Format(
                CultureInfo.InvariantCulture,
                "left: {0:0.##}%; width: {1:0.##}%;",
                leftPct,
                widthPct),
            OnClick = _ => _selectedTaskId.Value = id,
            Children =
            [
                new UIText(task.Title),
            ],
        };
        bar.Attributes["type"] = "button";

        return new Div
        {
            Class = BlockParts.Cn(
                "grid grid-cols-[240px_minmax(0,1fr)] items-center border-t border-border-subtle px-3.5 py-1.5",
                selected ? "bg-accent-subtle/20" : "bg-surface hover:bg-surface-muted/20"),
            OnClick = _ => _selectedTaskId.Value = id,
            Children =
            [
                new Div
                {
                    Class = "flex items-center justify-between gap-2 pr-3 min-w-0",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex flex-col min-w-0",
                            Children =
                            [
                                new Span { Class = "text-xs font-medium text-foreground truncate", Children = [new UIText(task.Title)] },
                                new Span { Class = "text-[10px] text-muted truncate", Children = [new UIText(task.Owner)] },
                            ],
                        },
                        conflict
                            ? new Badge { Variant = BadgeVariant.Danger, Children = [new UIText("Conflict")] }
                            : new Span(),
                    ],
                },
                new Div
                {
                    Class = "relative h-10 rounded-control bg-surface-muted/35",
                    Children = [bar],
                },
            ],
        };
    }

    private void TogglePhase(string phaseId, string phaseName)
    {
        var next = new HashSet<string>(_collapsedPhases.Peek(), StringComparer.Ordinal);
        bool collapsedNow = next.Add(phaseId);
        if (!collapsedNow)
        {
            next.Remove(phaseId);
        }
        _collapsedPhases.Value = next;
        _announcement.Value = (collapsedNow ? "Collapsed " : "Expanded ") + phaseName;
    }

    private void MutateTask(string id, Func<GanttTaskItem, GanttTaskItem> transform, string message)
    {
        var current = _tasks.Peek();
        _undoSnapshot.Value = new List<GanttTaskItem>(current);
        _tasks.Value = current.Select(t => string.Equals(t.Id, id, StringComparison.Ordinal) ? transform(t) : t).ToList();
        _announcement.Value = message;
    }

    private void UndoSchedule()
    {
        var snap = _undoSnapshot.Peek();
        if (snap is null) return;
        _tasks.Value = snap;
        _undoSnapshot.Value = null;
        _announcement.Value = "Undid last timeline schedule change";
    }

    private static bool HasDependencyConflict(GanttTaskItem task, Dictionary<string, GanttTaskItem> lookup)
    {
        if (string.IsNullOrEmpty(task.DependsOnId)) return false;
        if (!lookup.TryGetValue(task.DependsOnId, out var dep)) return false;
        return task.StartDay < dep.StartDay + dep.DurationDays;
    }

    private static List<GanttTaskItem> CreateDefaultTasks() =>
    [
        new("t-1", "phase-1", "Token & API audit", "Nadia Chen", 0, 4, BlockStatusTone.Success),
        new("t-2", "phase-1", "Screen wireframes", "Sora Takahashi", 3, 4, BlockStatusTone.Accent, DependsOnId: "t-1"),
        new("t-3", "phase-2", "Calendar & Chart blocks", "Devon Brooks", 6, 5, BlockStatusTone.Accent, DependsOnId: "t-2"),
        new("t-4", "phase-2", "Commerce & Billing screens", "Amara Okafor", 9, 4, BlockStatusTone.Warning, DependsOnId: "t-3"),
        new("t-5", "phase-3", "AOT & Accessibility QA", "Liam Patel", 13, 4, BlockStatusTone.Success, DependsOnId: "t-4"),
        new("t-6", "phase-3", "Docs & Release ship", "Mateo Silva", 17, 3, BlockStatusTone.Accent, DependsOnId: "t-5"),
    ];
}
