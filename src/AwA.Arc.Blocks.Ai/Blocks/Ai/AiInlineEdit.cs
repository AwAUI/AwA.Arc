using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using AwA.Arc.Primitives;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Inline paragraph rewrite block with instruction input, quick presets, word-level diff via <see cref="WordDiff"/>, and per-hunk or all Accept/Reject controls.</summary>
public sealed partial class AiInlineEdit : Component
{
    private const string InitialPassage =
        "When our API gateway sees too many webhook errors in a row, it will basically pause sending events for a bit and tell the team later so things do not break.";

    private readonly State<string> _baseText = new(InitialPassage);
    private readonly State<string> _proposedText = new("When the API gateway detects consecutive webhook delivery failures, it pauses dispatch automatically and alerts the workspace owner before retries exhaust.");
    private readonly State<string> _instruction = new("Make this clearer and more precise");
    private readonly State<int> _revision = new(0);
    private readonly State<string> _announcement = new("");
    private readonly Dictionary<int, bool> _hunkDecisions = new(); // true = accepted, false = rejected

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        _ = _revision.Value;
        string before = _baseText.Value;
        string after = _proposedText.Value;
        string instruction = _instruction.Value;

        var diff = WordDiff.Compute(before, after);

        // Group adjacent Delete+Insert runs into reviewable hunks
        var hunks = new List<(int HunkIndex, string Deleted, string Inserted)>();
        var inlineSpans = new NodeList();
        int segIdx = 0;
        int hunkCounter = 0;

        while (segIdx < diff.Segments.Count)
        {
            var seg = diff.Segments[segIdx];
            if (seg.Kind == WordDiffKind.Equal)
            {
                inlineSpans.Add(new Span { Class = "text-foreground", Children = [new UIText(seg.Text)] });
                segIdx++;
                continue;
            }

            string del = "";
            string ins = "";
            if (seg.Kind == WordDiffKind.Delete)
            {
                del = seg.Text;
                segIdx++;
                if (segIdx < diff.Segments.Count && diff.Segments[segIdx].Kind == WordDiffKind.Insert)
                {
                    ins = diff.Segments[segIdx].Text;
                    segIdx++;
                }
            }
            else if (seg.Kind == WordDiffKind.Insert)
            {
                ins = seg.Text;
                segIdx++;
            }

            int hIdx = hunkCounter++;
            hunks.Add((hIdx, del, ins));

            if (_hunkDecisions.TryGetValue(hIdx, out bool accepted))
            {
                string chosen = accepted ? ins : del;
                if (!string.IsNullOrEmpty(chosen))
                {
                    inlineSpans.Add(new Span
                    {
                        Class = accepted ? "rounded bg-success-subtle/60 px-1 text-foreground" : "text-foreground",
                        Children = [new UIText(chosen)],
                    });
                }
            }
            else
            {
                if (!string.IsNullOrEmpty(del))
                {
                    inlineSpans.Add(new Span
                    {
                        Class = "arc-ai-diff-del rounded bg-danger-subtle px-1 py-0.5 text-danger",
                        Children = [new UIText(del)],
                    });
                }
                if (!string.IsNullOrEmpty(ins))
                {
                    inlineSpans.Add(new Span
                    {
                        Class = "arc-ai-diff-ins rounded bg-success-subtle px-1 py-0.5 text-success font-medium",
                        Children = [new UIText(ins)],
                    });
                }
            }
        }

        void ApplyPreset(string presetName, string rewrite)
        {
            // The next rewrite starts from the passage as reviewed: accepted edits stay, the rest keep their original words.
            if (_hunkDecisions.Count > 0)
            {
                _baseText.Value = ReviewedText(diff);
            }
            _instruction.Value = presetName;
            _proposedText.Value = rewrite;
            _hunkDecisions.Clear();
            _announcement.Value = $"Generated “{presetName}” rewrite.";
            _revision.Value = _revision.Peek() + 1;
        }

        var presets = new Div
        {
            Class = "flex items-center gap-1.5 flex-wrap",
            Children =
            [
                BlockParts.PillButton("Shorter", instruction == "Shorter", () => ApplyPreset("Shorter", "On repeated webhook failures, the gateway pauses delivery and notifies the workspace owner.")),
                BlockParts.PillButton("Clearer", instruction == "Clearer", () => ApplyPreset("Clearer", "When the API gateway detects consecutive webhook delivery failures, it pauses dispatch automatically and alerts the workspace owner before retries exhaust.")),
                BlockParts.PillButton("Formal", instruction == "Formal", () => ApplyPreset("Formal", "Upon detecting consecutive webhook delivery errors, the API gateway suspends outbound dispatch and issues an automated incident notification to workspace administrators.")),
            ],
        };

        var hunkRows = new NodeList();
        foreach (var (hIdx, del, ins) in hunks)
        {
            int captureIdx = hIdx;
            bool decided = _hunkDecisions.TryGetValue(captureIdx, out bool isAcc);
            hunkRows.Add(new Div
            {
                Key = "hunk-" + captureIdx,
                Class = "flex items-center justify-between gap-2 rounded-control border border-border-subtle bg-surface px-3 py-2 text-xs flex-wrap",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-1.5 flex-wrap min-w-0",
                        Children =
                        [
                            .. (string.IsNullOrEmpty(del)
                                ? Array.Empty<Node>()
                                : [new Span { Class = "arc-ai-diff-del rounded bg-danger-subtle px-1.5 py-0.5 text-danger", Children = [new UIText(del.Trim())] }]),
                            BlockParts.Glyph(ArcIcons.ArrowRight, "size-3 text-muted shrink-0"),
                            .. (string.IsNullOrEmpty(ins)
                                ? Array.Empty<Node>()
                                : [new Span { Class = "rounded bg-success-subtle px-1.5 py-0.5 text-success font-medium", Children = [new UIText(ins.Trim())] }]),
                        ],
                    },
                    decided
                        ? new Badge
                        {
                            Key = "hunk-badge-" + captureIdx,
                            Variant = isAcc ? BadgeVariant.Success : BadgeVariant.Default,
                            Children = [new UIText(isAcc ? "Accepted" : "Rejected")],
                        }
                        : new Div
                        {
                            Class = "flex items-center gap-1 shrink-0",
                            Children =
                            [
                                new ArcButton
                                {
                                    Key = "hunk-rej-" + captureIdx,
                                    Variant = ButtonVariant.Ghost,
                                    Size = ControlSize.Small,
                                    OnClick = _ => { _hunkDecisions[captureIdx] = false; _revision.Value = _revision.Peek() + 1; },
                                    Children = [new UIText("Reject")],
                                },
                                new ArcButton
                                {
                                    Key = "hunk-acc-" + captureIdx,
                                    Variant = ButtonVariant.Secondary,
                                    Size = ControlSize.Small,
                                    OnClick = _ => { _hunkDecisions[captureIdx] = true; _revision.Value = _revision.Peek() + 1; },
                                    Children = [new UIText("Accept")],
                                },
                            ],
                        },
                ],
            });
        }

        int pendingHunks = hunks.Count(h => !_hunkDecisions.ContainsKey(h.HunkIndex));

        return BlockParts.Shell(
            "arc-block-ai-inline-edit",
            Class,
            Rest,
            [
                BlockParts.HeaderBar(
                    "AI inline edit",
                    "Rewrite a selected passage in place and review word-level insertions and deletions.",
                    new Badge
                    {
                        Variant = pendingHunks == 0 ? BadgeVariant.Success : BadgeVariant.Secondary,
                        Children = [new UIText($"+{diff.InsertedWords} / -{diff.DeletedWords} words")],
                    },
                    ArcIcons.PenLine),
                new Div
                {
                    Class = "flex flex-col gap-4 p-5",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center gap-2 flex-wrap",
                            Children =
                            [
                                new Input
                                {
                                    Value = instruction,
                                    ValueChanged = v => _instruction.Value = v,
                                    Placeholder = "Describe how to edit this passage...",
                                    Size = ControlSize.Small,
                                    Class = "flex-1 min-w-[200px]",
                                },
                                new ArcButton
                                {
                                    Variant = ButtonVariant.Primary,
                                    Size = ControlSize.Small,
                                    OnClick = _ =>
                                    {
                                        string promptText = _instruction.Peek().Trim();
                                        ApplyPreset(
                                            string.IsNullOrEmpty(promptText) ? "Clearer" : promptText,
                                            SynthesizeRewrite(promptText));
                                    },
                                    Children = [BlockParts.Glyph(ArcIcons.Sparkles, "size-3.5 mr-1"), new UIText("Rewrite")],
                                },
                            ],
                        },
                        presets,
                        new Div
                        {
                            Class = "rounded-panel border border-border bg-surface-raised p-4 text-sm leading-relaxed whitespace-pre-wrap",
                            Children = inlineSpans,
                        },
                        new Div
                        {
                            Class = "flex items-center justify-between gap-2 flex-wrap",
                            Children =
                            [
                                AiBlockParts.SectionHeading("Changes", $"{pendingHunks} pending of {hunks.Count}"),
                                new Div
                                {
                                    Class = "flex items-center gap-2",
                                    Children =
                                    [
                                        new ArcButton
                                        {
                                            Variant = ButtonVariant.Secondary,
                                            Size = ControlSize.Small,
                                            OnClick = _ =>
                                            {
                                                foreach (var h in hunks)
                                                {
                                                    if (!_hunkDecisions.ContainsKey(h.HunkIndex))
                                                    {
                                                        _hunkDecisions[h.HunkIndex] = false;
                                                    }
                                                }
                                                _announcement.Value = "Rejected remaining edits.";
                                                _revision.Value = _revision.Peek() + 1;
                                            },
                                            Children = [new UIText("Reject all")],
                                        },
                                        new ArcButton
                                        {
                                            Variant = ButtonVariant.Primary,
                                            Size = ControlSize.Small,
                                            OnClick = _ =>
                                            {
                                                // Preserve explicit per-hunk rejections; only accept undecided hunks
                                                foreach (var h in hunks)
                                                {
                                                    if (!_hunkDecisions.ContainsKey(h.HunkIndex))
                                                    {
                                                        _hunkDecisions[h.HunkIndex] = true;
                                                    }
                                                }
                                                _announcement.Value = "Accepted remaining inline edits.";
                                                _revision.Value = _revision.Peek() + 1;
                                            },
                                            Children = [BlockParts.Glyph(ArcIcons.CheckCheck, "size-3.5 mr-1"), new UIText("Accept all")],
                                        },
                                    ],
                                },
                            ],
                        },
                        new Div { Class = "flex flex-col gap-1.5", Children = hunkRows },
                    ],
                },
                new BlockAnnouncer { Message = _announcement.Value },
            ]);
    }

    private string ReviewedText(WordDiffResult diff)
    {
        var text = new StringBuilder();
        int hunk = 0;
        for (int i = 0; i < diff.Segments.Count; i++)
        {
            var segment = diff.Segments[i];
            if (segment.Kind == WordDiffKind.Equal)
            {
                text.Append(segment.Text);
                continue;
            }

            // Same grouping as Build: a deletion and the insertion right after it are one hunk.
            string deleted = segment.Kind == WordDiffKind.Delete ? segment.Text : "";
            string inserted = segment.Kind == WordDiffKind.Insert ? segment.Text : "";
            if (deleted.Length > 0 && i + 1 < diff.Segments.Count && diff.Segments[i + 1].Kind == WordDiffKind.Insert)
            {
                inserted = diff.Segments[++i].Text;
            }
            text.Append(_hunkDecisions.GetValueOrDefault(hunk++) ? inserted : deleted);
        }
        return text.ToString();
    }

    private static string SynthesizeRewrite(string instruction)
    {
        if (instruction.Contains("bullet", StringComparison.OrdinalIgnoreCase)
            || instruction.Contains("list", StringComparison.OrdinalIgnoreCase))
        {
            return "• API gateway detects consecutive webhook delivery failures.\n• Outbound event dispatch pauses automatically before retries exhaust.\n• Workspace owners receive an immediate alert with recovery steps.";
        }

        if (instruction.Contains("short", StringComparison.OrdinalIgnoreCase)
            || instruction.Contains("concise", StringComparison.OrdinalIgnoreCase)
            || instruction.Contains("brief", StringComparison.OrdinalIgnoreCase))
        {
            return "On repeated webhook failures, the gateway pauses delivery and notifies the workspace owner.";
        }

        if (instruction.Contains("formal", StringComparison.OrdinalIgnoreCase)
            || instruction.Contains("executive", StringComparison.OrdinalIgnoreCase))
        {
            return "Upon detecting consecutive webhook delivery errors, the API gateway suspends outbound dispatch and issues an automated incident notification to workspace administrators.";
        }

        if (instruction.Contains("casual", StringComparison.OrdinalIgnoreCase)
            || instruction.Contains("friendly", StringComparison.OrdinalIgnoreCase))
        {
            return "If webhook deliveries fail a few times in a row, the API gateway automatically hits pause and pings your team right away so nothing breaks.";
        }

        if (string.IsNullOrWhiteSpace(instruction))
        {
            return "When consecutive webhook delivery errors occur, the API gateway pauses outbound dispatch and notifies the workspace owner immediately.";
        }

        return $"When consecutive webhook delivery errors occur, the API gateway pauses outbound dispatch and alerts the workspace owner ({instruction.Trim()}).";
    }
}
