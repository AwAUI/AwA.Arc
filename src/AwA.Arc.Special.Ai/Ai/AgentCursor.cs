using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>Lifecycle phase of an <see cref="AgentCursor"/> editing session.</summary>
public enum AgentCursorPhase
{
    Idle,
    Editing,
    Review,
    Accepted,
    Undone,
}

/// <summary>Structural role of a document block in <see cref="AgentCursor"/>.</summary>
public enum AgentCursorBlockKind
{
    Title,
    Heading,
    Paragraph,
}

/// <summary>Kind of edit applied by the agent in <see cref="AgentCursor"/>.</summary>
public enum AgentCursorEditKind
{
    Rewrite,
    Insert,
    Fix,
}

/// <summary>One block of text inside an <see cref="AgentCursor"/> document.</summary>
public sealed record AgentCursorBlock(
    string Id,
    AgentCursorBlockKind Kind,
    string Text);

/// <summary>A proposed edit applied to a block inside <see cref="AgentCursor"/>.</summary>
public sealed record AgentCursorEdit(
    string BlockId,
    AgentCursorEditKind Kind,
    string NewText,
    string? Note = null);

/// <summary>
/// Collaborative document card with a live AI agent cursor that rewrites, fixes, and inserts paragraphs
/// alongside a teammate presence indicator, inline diff highlights, and Accept / Undo / Replay review controls.
/// </summary>
public sealed partial class AgentCursor : Component
{
    private static readonly TimeSpan StepInterval = TimeSpan.FromMilliseconds(900);

    private static readonly AgentCursorBlock[] s_defaultBlocks =
    [
        new("title", AgentCursorBlockKind.Title, "Q3 launch readiness brief"),
        new("h1", AgentCursorBlockKind.Heading, "Rollout & safeguards"),
        new("p1", AgentCursorBlockKind.Paragraph, "We will ship the new billing portal to all workspaces on Friday afternoon after smoke tests finish."),
        new("p2", AgentCursorBlockKind.Paragraph, "Support has a draft macro ready for invoice questions and the status page will stay green unless errors exceed 5%."),
    ];

    private static readonly AgentCursorEdit[] s_defaultEdits =
    [
        new("p1", AgentCursorEditKind.Rewrite, "We will roll out the new billing portal in three cohorts (5% → 25% → 100%) starting Tuesday morning after automated canary checks pass.", "Safer staged rollout"),
        new("p2", AgentCursorEditKind.Fix, "Support has verified invoice macros ready, and automated rollback triggers if 5xx error rates exceed 0.5% for 3 minutes.", "Tighter SLO threshold"),
    ];

    private readonly State<AgentCursorPhase> _phase = new(AgentCursorPhase.Idle);
    private readonly State<int> _appliedCount = new(0);
    private readonly State<bool> _initialized = new(false);

    private IDisposable? _timer;

    public IReadOnlyList<AgentCursorBlock>? Blocks { get; set; }
    public IReadOnlyList<AgentCursorEdit>? Edits { get; set; }
    public string Meta { get; set; } = "Owner: Maya Lin · Target Oct 18";
    public string AgentName { get; set; } = "Arc Writer";
    public string CollaboratorName { get; set; } = "Maya";
    public bool IsCollaboratorVisible { get; set; } = true;
    public bool AutoPlay { get; set; } = true;
    public Action<AgentCursorPhase>? OnPhaseChanged { get; set; }
    public Action<IReadOnlyList<AgentCursorBlock>>? OnAccepted { get; set; }
    public Action? OnUndone { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        StopTimer();
    }

    private void StopTimer()
    {
        _timer?.Dispose();
        _timer = null;
    }

    private void StartSimulation(int totalEdits)
    {
        StopTimer();
        _appliedCount.Value = 0;
        SetPhase(AgentCursorPhase.Editing);

        if (totalEdits <= 0)
        {
            SetPhase(AgentCursorPhase.Review);
            return;
        }

        void ScheduleStep()
        {
            if (!IsMounted || Root?.Clock is not { } clock) return;
            _timer = clock.Schedule(StepInterval, () =>
            {
                _timer = null;
                if (!IsMounted) return;
                int next = _appliedCount.Peek() + 1;
                _appliedCount.Value = next;
                if (next >= totalEdits)
                {
                    SetPhase(AgentCursorPhase.Review);
                }
                else
                {
                    ScheduleStep();
                }
            });
        }

        ScheduleStep();
    }

    private void SetPhase(AgentCursorPhase next)
    {
        if (_phase.Peek() == next) return;
        _phase.Value = next;
        OnPhaseChanged?.Invoke(next);
    }

    protected override Node Build()
    {
        var blocks = Blocks is { Count: > 0 } b ? b : s_defaultBlocks;
        var edits = Edits is { Count: > 0 } e ? e : s_defaultEdits;
        var phase = _phase.Value;
        int applied = _appliedCount.Value;

        UseEffect(() =>
        {
            if (!_initialized.Peek())
            {
                _initialized.Value = true;
                if (AutoPlay) StartSimulation(edits.Count);
            }
            return null;
        });

        // Map active edits by block ID
        var editMap = new Dictionary<string, AgentCursorEdit>(StringComparer.Ordinal);
        int limit = phase == AgentCursorPhase.Undone ? 0 : Math.Min(applied, edits.Count);
        string? activeBlockId = null;
        for (int i = 0; i < limit; i++)
        {
            editMap[edits[i].BlockId] = edits[i];
            if (phase == AgentCursorPhase.Editing && i == limit - 1)
            {
                activeBlockId = edits[i].BlockId;
            }
        }
        if (phase == AgentCursorPhase.Editing && limit < edits.Count)
        {
            activeBlockId = edits[limit].BlockId;
        }

        // Top presence & status header
        var presenceItems = new NodeList
        {
            new Span
            {
                Class = "inline-flex items-center gap-1.5 rounded-pill border border-accent/30 bg-accent-subtle px-2.5 py-0.5 text-[11px] font-medium text-accent",
                Children =
                [
                    ArcSpecialAiParts.Glyph(ArcIcons.Sparkles, ArcSpecialAiParts.Cn("size-3", phase == AgentCursorPhase.Editing ? "arc-ai-pulse" : null)),
                    new UIText(AgentName),
                ],
            },
        };
        if (IsCollaboratorVisible && !string.IsNullOrEmpty(CollaboratorName))
        {
            presenceItems.Add(new Span
            {
                Class = "inline-flex items-center gap-1.5 rounded-pill border border-border bg-surface-muted px-2.5 py-0.5 text-[11px] font-medium text-secondary",
                Children =
                [
                    new Span { Class = "size-1.5 rounded-pill bg-success" },
                    new UIText(CollaboratorName),
                ],
            });
        }

        var header = new Div
        {
            Class = "flex flex-wrap items-center justify-between gap-2 border-b border-border-subtle pb-3",
            Children =
            [
                new Div { Class = "flex items-center gap-2", Children = presenceItems },
                new Span(PhaseBadge(phase, limit, edits.Count))
                {
                    Class = ArcSpecialAiParts.Cn(
                        "rounded-pill px-2 py-0.5 text-[11px] font-medium",
                        phase == AgentCursorPhase.Accepted
                            ? "bg-success-subtle text-success"
                            : phase == AgentCursorPhase.Editing
                                ? "bg-accent-subtle text-accent"
                                : "bg-surface-muted text-muted"),
                },
            ],
        };

        // Document body blocks
        var docNodes = new NodeList(blocks.Count + 1);
        for (int i = 0; i < blocks.Count; i++)
        {
            var blk = blocks[i];
            bool hasEdit = editMap.TryGetValue(blk.Id, out var edit);
            bool isCursorHere = string.Equals(activeBlockId, blk.Id, StringComparison.Ordinal);

            if (blk.Kind == AgentCursorBlockKind.Title)
            {
                docNodes.Add(new UIText(blk.Text) { Class = "text-base font-semibold tracking-tight text-foreground" });
                if (!string.IsNullOrEmpty(Meta))
                {
                    docNodes.Add(new UIText(Meta) { Class = "text-xs text-muted -mt-1.5" });
                }
                continue;
            }

            if (blk.Kind == AgentCursorBlockKind.Heading)
            {
                docNodes.Add(new UIText(blk.Text) { Class = "pt-1 text-xs font-semibold uppercase tracking-wider text-secondary" });
                continue;
            }

            var paraChildren = new NodeList();
            if (isCursorHere && phase == AgentCursorPhase.Editing)
            {
                paraChildren.Add(new Span
                {
                    Class = "inline-flex items-center gap-1 rounded-pill bg-accent px-2 py-0.5 text-[10px] font-semibold text-accent-foreground mb-1",
                    Children =
                    [
                        ArcSpecialAiParts.Glyph(ArcIcons.Sparkles, "size-2.5"),
                        new UIText(AgentName + " is editing..."),
                    ],
                });
            }

            if (hasEdit && edit is not null)
            {
                if (phase == AgentCursorPhase.Accepted)
                {
                    paraChildren.Add(new UIText(edit.NewText) { Class = "text-sm leading-relaxed text-foreground" });
                }
                else
                {
                    paraChildren.Add(new UIText(blk.Text) { Class = "text-xs leading-relaxed text-muted line-through decoration-danger/60" });
                    paraChildren.Add(new Div
                    {
                        Class = "mt-1 rounded-control border border-accent/25 bg-accent-subtle/50 px-2.5 py-1.5 text-sm leading-relaxed text-foreground",
                        Children =
                        [
                            new UIText(edit.NewText),
                            !string.IsNullOrEmpty(edit.Note)
                                ? new Span(edit.Note) { Class = "mt-1 inline-block rounded-pill bg-surface px-1.5 py-0.5 text-[10px] font-medium text-accent" }
                                : new Span(),
                        ],
                    });
                }
            }
            else
            {
                paraChildren.Add(new UIText(blk.Text) { Class = "text-sm leading-relaxed text-secondary" });
            }

            var blockEl = new Div
            {
                Key = blk.Id,
                Class = ArcSpecialAiParts.Cn(
                    "flex flex-col rounded-control p-2 -mx-2 transition-colors",
                    isCursorHere ? "bg-accent-subtle/30 ring-1 ring-accent/30" : null),
                Children = paraChildren,
            };
            blockEl.Attributes["data-slot"] = "arc-agent-cursor-block";
            docNodes.Add(blockEl);
        }

        // Action bar
        var actions = new NodeList();
        if (phase == AgentCursorPhase.Review)
        {
            var acceptBtn = new UIButton
            {
                Class = "inline-flex h-8 items-center gap-1.5 rounded-control border-0 bg-accent px-3 text-xs font-medium text-accent-foreground hover:bg-accent-strong transition-colors cursor-pointer",
                OnClick = _ =>
                {
                    SetPhase(AgentCursorPhase.Accepted);
                    var resolved = new List<AgentCursorBlock>(blocks.Count);
                    for (int i = 0; i < blocks.Count; i++)
                    {
                        var blk = blocks[i];
                        resolved.Add(editMap.TryGetValue(blk.Id, out var ed) ? blk with { Text = ed.NewText } : blk);
                    }
                    OnAccepted?.Invoke(resolved);
                },
                Children = [ArcSpecialAiParts.Glyph(ArcIcons.Check, "size-3.5"), new UIText("Accept changes")],
            };
            acceptBtn.Attributes["type"] = "button";
            acceptBtn.Attributes["data-slot"] = "arc-agent-cursor-accept";

            var undoBtn = new UIButton
            {
                Class = "inline-flex h-8 items-center gap-1.5 rounded-control border border-border bg-surface px-3 text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground transition-colors cursor-pointer",
                OnClick = _ =>
                {
                    SetPhase(AgentCursorPhase.Undone);
                    OnUndone?.Invoke();
                },
                Children = [ArcSpecialAiParts.Glyph(ArcIcons.RotateCcw, "size-3.5"), new UIText("Undo")],
            };
            undoBtn.Attributes["type"] = "button";
            undoBtn.Attributes["data-slot"] = "arc-agent-cursor-undo";

            actions.Add(acceptBtn);
            actions.Add(undoBtn);
        }
        else
        {
            var replayBtn = new UIButton
            {
                Class = "inline-flex h-8 items-center gap-1.5 rounded-control border border-border bg-surface px-3 text-xs font-medium text-foreground hover:bg-surface-muted transition-colors cursor-pointer",
                Disabled = phase == AgentCursorPhase.Editing,
                OnClick = _ => StartSimulation(edits.Count),
                Children = [ArcSpecialAiParts.Glyph(ArcIcons.Play, "size-3.5"), new UIText(phase == AgentCursorPhase.Idle ? "Run edits" : "Replay edits")],
            };
            replayBtn.Attributes["type"] = "button";
            replayBtn.Attributes["data-slot"] = "arc-agent-cursor-replay";
            actions.Add(replayBtn);
        }

        var footer = new Div
        {
            Class = "flex items-center justify-between gap-2 border-t border-border-subtle pt-3",
            Children =
            [
                new UIText(FormattableString.Invariant($"{limit} of {edits.Count} edits staged")) { Class = "text-xs text-muted tabular-nums" },
                new Div { Class = "flex items-center gap-2", Children = actions },
            ],
        };

        return ArcSpecialAiParts.Style(
            new Div
            {
                Children =
                [
                    header,
                    new Div { Class = "flex flex-col gap-2.5", Children = docNodes },
                    footer,
                ],
            },
            "arc-agent-cursor",
            "flex w-full flex-col gap-3 rounded-surface border border-border bg-surface p-5 shadow-resting text-foreground",
            Class,
            Rest);
    }

    private static string PhaseBadge(AgentCursorPhase phase, int done, int total) => phase switch
    {
        AgentCursorPhase.Editing => FormattableString.Invariant($"Editing {done}/{total}"),
        AgentCursorPhase.Review => FormattableString.Invariant($"{total} pending review"),
        AgentCursorPhase.Accepted => "Accepted",
        AgentCursorPhase.Undone => "Reverted",
        _ => "Ready",
    };
}
