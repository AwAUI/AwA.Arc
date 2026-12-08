using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI.Tailwind;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Completion state of an individual <see cref="StepItem"/>.</summary>
public enum StepStatus
{
    Pending,
    Active,
    Completed,
    Error,
}

/// <summary>Data model for a single step rendered by <see cref="Stepper"/>.</summary>
public sealed record StepItem(string Title, string? Description = null, StepStatus? Status = null);

/// <summary>Horizontal or vertical multi-step progress indicator with numbered or checked circles and connector lines.</summary>
public sealed partial class Stepper : Component
{
    private static readonly Cva<StepStatus> s_badge = new(
        "flex size-8 shrink-0 items-center justify-center rounded-pill border text-xs font-semibold transition-colors",
        new Dictionary<StepStatus, string>
        {
            [StepStatus.Completed] = "bg-accent border-accent text-accent-foreground",
            [StepStatus.Active] = "bg-surface border-accent text-accent ring-2 ring-accent-subtle",
            [StepStatus.Error] = "bg-danger border-danger text-accent-foreground",
            [StepStatus.Pending] = "bg-surface-muted border-border text-muted",
        });

    private static readonly Cva<StepStatus> s_title = new(
        "text-sm font-medium leading-snug",
        new Dictionary<StepStatus, string>
        {
            [StepStatus.Completed] = "text-foreground",
            [StepStatus.Active] = "text-foreground font-semibold",
            [StepStatus.Error] = "text-danger font-semibold",
            [StepStatus.Pending] = "text-secondary",
        });

    /// <summary>Ordered list of steps to display.</summary>
    public IReadOnlyList<StepItem>? Steps { get; set; }

    /// <summary>Zero-based index of the currently active step.</summary>
    public int ActiveIndex { get; set; }

    /// <summary>Optional callback invoked with the step index when a step is clicked.</summary>
    public Action<int>? OnStepClick { get; set; }

    /// <summary>When true, lays out steps vertically instead of horizontally.</summary>
    public bool Vertical { get; set; }

    /// <summary>Additional Tailwind classes merged onto the root container.</summary>
    public string? Class { get; set; }

    protected override Node Build()
    {
        var steps = Steps;
        if (steps is null || steps.Count == 0)
        {
            return new Div { Class = ArcParts.Cn("flex", Class) };
        }

        var children = new NodeList(steps.Count * 2);
        for (int i = 0; i < steps.Count; i++)
        {
            var step = steps[i];
            var status = ResolveStatus(step, i, ActiveIndex);
            bool isLast = i == steps.Count - 1;

            if (Vertical)
            {
                children.Add(BuildVerticalStep(step, i, status, isLast));
            }
            else
            {
                children.Add(BuildHorizontalStep(step, i, status));
                if (!isLast)
                {
                    bool lineCompleted = status == StepStatus.Completed;
                    children.Add(new Div
                    {
                        Class = ArcParts.Cn(
                            "h-0.5 flex-1 mx-3 mt-4 rounded-pill transition-colors",
                            lineCompleted ? "bg-accent" : "bg-border"),
                    });
                }
            }
        }

        var root = new Div
        {
            Role = Role.List,
            Class = ArcParts.Cn(
                Vertical ? "flex flex-col" : "flex w-full items-start",
                Class),
            Children = children,
        };
        root.Attributes["data-slot"] = "arc-stepper";
        root.Attributes["data-orientation"] = Vertical ? "vertical" : "horizontal";
        return root;
    }

    private Node BuildHorizontalStep(StepItem step, int index, StepStatus status)
    {
        var labelChildren = new NodeList
        {
            new UIText(step.Title) { Class = s_title.Of(status) },
        };
        if (!string.IsNullOrEmpty(step.Description))
        {
            labelChildren.Add(new UIText(step.Description) { Class = "text-xs text-muted leading-snug" });
        }

        var content = new NodeList
        {
            BuildIndicator(index, status),
            new Div { Class = "flex flex-col gap-0.5 text-left", Children = labelChildren },
        };

        return WrapStepItem(index, status, "flex items-center gap-2.5 shrink-0", content);
    }

    private Node BuildVerticalStep(StepItem step, int index, StepStatus status, bool isLast)
    {
        var railChildren = new NodeList { BuildIndicator(index, status) };
        if (!isLast)
        {
            railChildren.Add(new Div
            {
                Class = ArcParts.Cn(
                    "w-0.5 flex-1 min-h-6 my-1.5 rounded-pill transition-colors",
                    status == StepStatus.Completed ? "bg-accent" : "bg-border"),
            });
        }

        var textChildren = new NodeList
        {
            new UIText(step.Title) { Class = s_title.Of(status) },
        };
        if (!string.IsNullOrEmpty(step.Description))
        {
            textChildren.Add(new UIText(step.Description) { Class = "text-xs text-muted leading-relaxed" });
        }

        var content = new NodeList
        {
            new Div { Class = "flex flex-col items-center shrink-0", Children = railChildren },
            new Div { Class = ArcParts.Cn("flex flex-col gap-0.5 pt-1 text-left", isLast ? null : "pb-5"), Children = textChildren },
        };

        return WrapStepItem(index, status, "flex items-stretch gap-3", content);
    }

    private Node WrapStepItem(int index, StepStatus status, string baseClass, NodeList content)
    {
        if (OnStepClick is { } handler)
        {
            int capturedIndex = index;
            var btn = new UIButton
            {
                Role = Role.ListItem,
                Class = ArcParts.Cn(
                    baseClass,
                    "rounded-control outline-none focus-visible:ring-2 focus-visible:ring-focus-ring cursor-pointer"),
                OnClick = _ => handler(capturedIndex),
                Children = content,
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["data-status"] = status.ToString().ToLowerInvariant();
            if (status == StepStatus.Active)
            {
                btn.Attributes["aria-current"] = "step";
            }
            return btn;
        }

        var div = new Div
        {
            Role = Role.ListItem,
            Class = baseClass,
            Children = content,
        };
        div.Attributes["data-status"] = status.ToString().ToLowerInvariant();
        if (status == StepStatus.Active)
        {
            div.Attributes["aria-current"] = "step";
        }
        return div;
    }

    private static Node BuildIndicator(int index, StepStatus status)
    {
        Node glyph = status switch
        {
            StepStatus.Completed => ArcParts.Glyph(ArcIcons.Check, "size-4 pointer-events-none"),
            StepStatus.Error => ArcParts.Glyph(ArcIcons.X, "size-4 pointer-events-none"),
            _ => new UIText((index + 1).ToString(CultureInfo.InvariantCulture)) { Class = "tabular-nums" },
        };

        var circle = new Div
        {
            Class = s_badge.Of(status),
            Children = [glyph],
        };
        circle.Attributes["data-slot"] = "arc-step-indicator";
        return circle;
    }

    private static StepStatus ResolveStatus(StepItem step, int index, int activeIndex)
    {
        if (step.Status.HasValue)
        {
            return step.Status.Value;
        }
        if (index < activeIndex) return StepStatus.Completed;
        if (index == activeIndex) return StepStatus.Active;
        return StepStatus.Pending;
    }
}
