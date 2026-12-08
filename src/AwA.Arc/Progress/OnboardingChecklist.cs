using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Single step item inside <see cref="OnboardingChecklist"/>.</summary>
public sealed record OnboardingStep(
    string Id,
    string Title,
    string? Description = null,
    bool Completed = false,
    string? ActionLabel = null,
    Action? OnAction = null,
    string? EstimatedTime = null);

/// <summary>
/// Collapsible onboarding progress card pairing a live <see cref="ProgressRing"/> summary,
/// interactive step checkboxes, expandable active step guidance, inline CTA actions, and dismissal.
/// </summary>
public sealed partial class OnboardingChecklist : Component
{
    private readonly State<Dictionary<string, bool>> _completedOverrides = new(() => new Dictionary<string, bool>(StringComparer.Ordinal));
    private readonly State<string?> _expandedStepId = new((string?)null);
    private readonly State<bool> _collapsed = new(false);
    private readonly State<bool> _dismissed = new(false);
    private bool _defaultCollapsedApplied;

    /// <summary>Heading shown in the checklist header.</summary>
    public string Title { get; set; } = "Get started";

    /// <summary>Optional subtitle shown beneath the title.</summary>
    public string? Subtitle { get; set; }

    /// <summary>Ordered checklist steps.</summary>
    public IReadOnlyList<OnboardingStep> Steps { get; set; } = Array.Empty<OnboardingStep>();

    /// <summary>Controlled set of completed step IDs. When null, toggled state is tracked internally.</summary>
    public IReadOnlyCollection<string>? CompletedIds { get; set; }

    /// <summary>Invoked when any step's completion state is toggled.</summary>
    public Action<string, bool>? StepToggled { get; set; }

    /// <summary>Invoked when a step's inline CTA button is clicked.</summary>
    public Action<OnboardingStep>? StepAction { get; set; }

    /// <summary>Starts the checklist collapsed when true.</summary>
    public bool DefaultCollapsed { get; set; }

    /// <summary>Shows a dismiss button in the header when true.</summary>
    public bool Dismissible { get; set; }

    /// <summary>Invoked when the user dismisses the checklist.</summary>
    public Action? OnDismiss { get; set; }

    /// <summary>Message shown when all steps are completed.</summary>
    public string CompletedMessage { get; set; } = "All set! You completed every onboarding step.";

    /// <summary>Additional Tailwind classes merged onto the root card.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        _completedOverrides.Peek().Clear();
    }

    protected override Node Build()
    {
        if (_dismissed.Value)
        {
            return new Fragment();
        }

        if (!_defaultCollapsedApplied)
        {
            _defaultCollapsedApplied = true;
            if (DefaultCollapsed)
            {
                _collapsed.Value = true;
            }
        }

        var steps = Steps ?? Array.Empty<OnboardingStep>();
        var overrides = _completedOverrides.Value;
        bool collapsed = _collapsed.Value;

        int completedCount = 0;
        string? firstIncompleteId = null;
        for (int i = 0; i < steps.Count; i++)
        {
            bool done = IsStepCompleted(steps[i], overrides);
            if (done) completedCount++;
            else firstIncompleteId ??= steps[i].Id;
        }

        double pct = steps.Count > 0 ? (completedCount * 100.0) / steps.Count : 0.0;
        bool allDone = steps.Count > 0 && completedCount == steps.Count;
        string? activeId = _expandedStepId.Value ?? firstIncompleteId;

        var headerTextChildren = new NodeList(2)
        {
            new UIText(Title) { Class = "text-sm font-semibold text-foreground" },
            new UIText(!string.IsNullOrEmpty(Subtitle)
                ? Subtitle
                : string.Format(CultureInfo.InvariantCulture, "{0} of {1} completed", completedCount, steps.Count))
            {
                Class = "text-xs text-secondary",
            },
        };

        var headerControls = new NodeList(2);
        var collapseBtn = new UIButton
        {
            Class = "inline-flex size-7 items-center justify-center rounded-control text-secondary hover:bg-surface-muted hover:text-foreground transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = _ => _collapsed.Update(c => !c),
            Children = [ArcParts.Glyph(ArcIcons.ChevronDown, ArcParts.Cn("size-4 arc-chevron pointer-events-none", collapsed ? "" : "rotate-180"))],
        };
        collapseBtn.Attributes["type"] = "button";
        collapseBtn.Attributes["aria-label"] = collapsed ? "Expand checklist" : "Collapse checklist";
        collapseBtn.Attributes["aria-expanded"] = !collapsed ? "true" : "false";
        collapseBtn.Attributes["data-slot"] = "arc-onboarding-toggle";
        headerControls.Add(collapseBtn);

        if (Dismissible)
        {
            var dismissBtn = ArcParts.IconButton(
                ArcIcons.X,
                "Dismiss onboarding checklist",
                _ =>
                {
                    _dismissed.Value = true;
                    OnDismiss?.Invoke();
                },
                "size-7 rounded-control");
            dismissBtn.Attributes["data-slot"] = "arc-onboarding-dismiss";
            headerControls.Add(dismissBtn);
        }

        var header = new Div
        {
            Class = "flex items-center gap-3 px-4 py-3.5",
            Children =
            [
                new ProgressRing
                {
                    Value = pct,
                    Size = 40f,
                    StrokeWidth = 4f,
                    Tone = allDone ? ProgressRingTone.Success : ProgressRingTone.Accent,
                    ShowValue = true,
                },
                new Div { Class = "flex min-w-0 flex-1 flex-col gap-0.5", Children = headerTextChildren },
                new Div { Class = "flex shrink-0 items-center gap-1", Children = headerControls },
            ],
        };
        header.Attributes["data-slot"] = "arc-onboarding-header";

        var cardChildren = new NodeList(3) { header };

        if (!collapsed)
        {
            var stepNodes = new NodeList(steps.Count);
            for (int i = 0; i < steps.Count; i++)
            {
                var step = steps[i];
                bool done = IsStepCompleted(step, overrides);
                bool expanded = string.Equals(activeId, step.Id, StringComparison.Ordinal);
                string stepId = step.Id;
                var capturedStep = step;

                var checkBtn = new UIButton
                {
                    Class = ArcParts.Cn(
                        "inline-flex size-5 shrink-0 items-center justify-center rounded-pill border transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                        done
                            ? "border-success bg-success text-accent-foreground"
                            : "border-border-strong bg-surface hover:border-accent"),
                    OnClick = e =>
                    {
                        e.StopPropagation();
                        ToggleStep(stepId, !done);
                    },
                    Children = done ? [ArcParts.Glyph(ArcIcons.Check, "size-3 pointer-events-none")] : new NodeList(),
                };
                checkBtn.Attributes["type"] = "button";
                checkBtn.Attributes["aria-label"] = (done ? "Mark incomplete: " : "Mark complete: ") + step.Title;
                checkBtn.Attributes["aria-pressed"] = done ? "true" : "false";
                checkBtn.Attributes["data-slot"] = "arc-onboarding-step-check";

                var titleRowChildren = new NodeList(3)
                {
                    checkBtn,
                    new UIText(step.Title)
                    {
                        Class = ArcParts.Cn(
                            "flex-1 truncate text-left text-sm font-medium",
                            done ? "text-muted line-through" : "text-foreground"),
                    },
                };
                if (!string.IsNullOrEmpty(step.EstimatedTime) && !done)
                {
                    titleRowChildren.Add(new UIText(step.EstimatedTime) { Class = "shrink-0 text-[11px] text-muted" });
                }

                var stepContent = new NodeList(2)
                {
                    new Div
                    {
                        Class = "flex w-full items-center gap-2.5 cursor-pointer",
                        OnClick = _ => _expandedStepId.Value = expanded ? "" : stepId,
                        Children = titleRowChildren,
                    },
                };

                if (expanded && (!string.IsNullOrEmpty(step.Description) || !string.IsNullOrEmpty(step.ActionLabel)))
                {
                    var detailChildren = new NodeList(2);
                    if (!string.IsNullOrEmpty(step.Description))
                    {
                        detailChildren.Add(new UIText(step.Description) { Class = "text-xs leading-relaxed text-secondary" });
                    }
                    if (!string.IsNullOrEmpty(step.ActionLabel) && !done)
                    {
                        var cta = new UIButton(step.ActionLabel)
                        {
                            Class = "mt-1 inline-flex h-7 w-fit items-center rounded-pill bg-accent px-3 text-xs font-medium text-accent-foreground hover:bg-accent-strong arc-press-97 transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                            OnClick = e =>
                            {
                                e.StopPropagation();
                                capturedStep.OnAction?.Invoke();
                                StepAction?.Invoke(capturedStep);
                            },
                        };
                        cta.Attributes["type"] = "button";
                        cta.Attributes["data-slot"] = "arc-onboarding-step-action";
                        detailChildren.Add(cta);
                    }
                    stepContent.Add(new Div
                    {
                        Class = "mt-2 flex flex-col gap-1.5 pl-7",
                        Children = detailChildren,
                    });
                }

                var stepCard = new Div
                {
                    Key = step.Id,
                    Class = ArcParts.Cn(
                        "flex flex-col rounded-control px-3 py-2.5 transition-colors",
                        expanded ? "bg-surface-muted/70" : "hover:bg-surface-muted/40"),
                    Children = stepContent,
                };
                stepCard.Attributes["data-slot"] = "arc-onboarding-step";
                stepCard.Attributes["data-step-id"] = step.Id;
                stepCard.Attributes["data-completed"] = done ? "true" : "false";
                stepNodes.Add(stepCard);
            }

            cardChildren.Add(new Div
            {
                Class = "flex flex-col gap-1 border-t border-border-subtle px-2.5 py-2.5",
                Children = stepNodes,
            });

            if (allDone)
            {
                cardChildren.Add(new Div
                {
                    Class = "flex items-center gap-2 border-t border-border-subtle bg-success-subtle/60 px-4 py-2.5 text-xs font-medium text-success",
                    Children =
                    [
                        ArcParts.Glyph(ArcIcons.CircleCheck, "size-4 shrink-0 pointer-events-none"),
                        new UIText(CompletedMessage),
                    ],
                });
            }
        }

        var root = ArcParts.Style(
            new Div { Children = cardChildren },
            "arc-onboarding-checklist",
            "flex w-full flex-col overflow-hidden rounded-surface border border-border bg-surface shadow-resting",
            Class,
            Rest);
        root.Attributes["data-completed-count"] = completedCount.ToString(CultureInfo.InvariantCulture);
        root.Attributes["data-collapsed"] = collapsed ? "true" : "false";
        return root;
    }

    private bool IsStepCompleted(OnboardingStep step, Dictionary<string, bool> overrides)
    {
        if (CompletedIds is not null)
        {
            foreach (var id in CompletedIds)
            {
                if (string.Equals(id, step.Id, StringComparison.Ordinal)) return true;
            }
            return false;
        }
        return overrides.TryGetValue(step.Id, out bool custom) ? custom : step.Completed;
    }

    private void ToggleStep(string id, bool completed)
    {
        if (CompletedIds is null)
        {
            var next = new Dictionary<string, bool>(_completedOverrides.Peek(), StringComparer.Ordinal)
            {
                [id] = completed,
            };
            _completedOverrides.Value = next;
        }
        StepToggled?.Invoke(id, completed);
    }
}
