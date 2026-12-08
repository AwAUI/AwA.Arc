using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>Lifecycle status of a <see cref="CodeSuggestion"/>.</summary>
public enum CodeSuggestionStatus
{
    Thinking,
    Streaming,
    Ready,
    Error,
}

/// <summary>Reviewer decision for a single hunk in <see cref="CodeSuggestion"/>.</summary>
public enum CodeSuggestionDecision
{
    Pending,
    Accepted,
    Rejected,
}

/// <summary>One proposed diff hunk inside <see cref="CodeSuggestion"/>.</summary>
public sealed record CodeSuggestionHunk(
    string Id,
    string Summary,
    IReadOnlyList<string> RemovedLines,
    IReadOnlyList<string> AddedLines);

/// <summary>
/// Inline AI code diff reviewer: displays file metadata, prompt instruction, color-coded removed/added diff hunks,
/// per-hunk Accept / Reject buttons, bulk Accept all / Reject all controls, and Regenerate flow.
/// </summary>
public sealed partial class CodeSuggestion : Component
{
    private static readonly TimeSpan RegenDelay = TimeSpan.FromMilliseconds(750);

    private static readonly CodeSuggestionHunk[] s_defaultHunks =
    [
        new(
            "h1",
            "Add exponential backoff with jitter",
            [
                "await Task.Delay(TimeSpan.FromSeconds(1), ct);",
            ],
            [
                "var delay = TimeSpan.FromMilliseconds(200 * Math.Pow(2, attempt) + Random.Shared.Next(0, 120));",
                "await Task.Delay(delay, ct);",
            ]),
        new(
            "h2",
            "Skip retries on non-transient 4xx status codes",
            [
                "catch (HttpRequestException ex) when (attempt < MaxRetries)",
            ],
            [
                "catch (HttpRequestException ex) when (attempt < MaxRetries && IsTransient(ex.StatusCode))",
            ]),
    ];

    private readonly State<CodeSuggestionStatus> _status = new(CodeSuggestionStatus.Ready);
    private readonly State<Dictionary<string, CodeSuggestionDecision>> _decisions =
        new(() => new Dictionary<string, CodeSuggestionDecision>(StringComparer.Ordinal));

    private IDisposable? _timer;

    public string FileName { get; set; } = "RetryPolicy.cs";
    public string FilePath { get; set; } = "src/Net/RetryPolicy.cs";
    public string Instruction { get; set; } = "Use exponential backoff with jitter and skip 4xx errors";
    public string ModelName { get; set; } = "Claude Sonnet";
    public IReadOnlyList<CodeSuggestionHunk>? Hunks { get; set; }
    public CodeSuggestionStatus? Status { get; set; }
    public bool AllowsRegenerate { get; set; } = true;
    public Action<CodeSuggestionHunk, CodeSuggestionDecision>? OnDecision { get; set; }
    public Action? OnRegenerate { get; set; }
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

    private void SetDecision(CodeSuggestionHunk hunk, CodeSuggestionDecision decision)
    {
        var map = new Dictionary<string, CodeSuggestionDecision>(_decisions.Peek(), StringComparer.Ordinal)
        {
            [hunk.Id] = decision,
        };
        _decisions.Value = map;
        OnDecision?.Invoke(hunk, decision);
    }

    private void DecideAll(IReadOnlyList<CodeSuggestionHunk> hunks, CodeSuggestionDecision decision)
    {
        var map = new Dictionary<string, CodeSuggestionDecision>(_decisions.Peek(), StringComparer.Ordinal);
        for (int i = 0; i < hunks.Count; i++)
        {
            map[hunks[i].Id] = decision;
            OnDecision?.Invoke(hunks[i], decision);
        }
        _decisions.Value = map;
    }

    private void TriggerRegenerate()
    {
        StopTimer();
        _decisions.Value = new Dictionary<string, CodeSuggestionDecision>(StringComparer.Ordinal);
        _status.Value = CodeSuggestionStatus.Thinking;
        OnRegenerate?.Invoke();

        if (Root?.Clock is not { } clock)
        {
            _status.Value = CodeSuggestionStatus.Ready;
            return;
        }
        _timer = clock.Schedule(RegenDelay, () =>
        {
            _timer = null;
            if (!IsMounted) return;
            _status.Value = CodeSuggestionStatus.Ready;
        });
    }

    protected override Node Build()
    {
        var hunks = Hunks is { Count: > 0 } h ? h : s_defaultHunks;
        var activeStatus = Status ?? _status.Value;
        var decisions = _decisions.Value;

        int pending = 0;
        for (int i = 0; i < hunks.Count; i++)
        {
            if (!decisions.TryGetValue(hunks[i].Id, out var d) || d == CodeSuggestionDecision.Pending)
            {
                pending++;
            }
        }

        // Header
        var header = new Div
        {
            Class = "flex flex-wrap items-center justify-between gap-2 border-b border-border-subtle px-4 py-3",
            Children =
            [
                new Div
                {
                    Class = "flex items-center gap-2 min-w-0",
                    Children =
                    [
                        ArcSpecialAiParts.Glyph(ArcIcons.Code, "size-4 text-accent shrink-0"),
                        new Div
                        {
                            Class = "flex flex-col min-w-0",
                            Children =
                            [
                                new UIText(FileName) { Class = "truncate text-xs font-semibold text-foreground font-mono" },
                                new UIText(FilePath) { Class = "truncate text-[10px] text-muted font-mono" },
                            ],
                        },
                    ],
                },
                new Div
                {
                    Class = "flex items-center gap-2 shrink-0",
                    Children =
                    [
                        new Span(ModelName) { Class = "rounded-pill bg-surface-muted px-2 py-0.5 text-[10px] font-medium text-secondary" },
                        new Span(pending == 0 ? "Resolved" : FormattableString.Invariant($"{pending} pending"))
                        {
                            Class = ArcSpecialAiParts.Cn(
                                "rounded-pill px-2 py-0.5 text-[10px] font-medium tabular-nums",
                                pending == 0 ? "bg-success-subtle text-success" : "bg-accent-subtle text-accent"),
                        },
                    ],
                },
            ],
        };

        // Instruction banner
        var promptRow = new Div
        {
            Class = "flex items-center gap-2 border-b border-border-subtle bg-surface-muted/35 px-4 py-2 text-xs text-secondary",
            Children =
            [
                ArcSpecialAiParts.Glyph(ArcIcons.Sparkles, ArcSpecialAiParts.Cn("size-3.5 text-accent shrink-0", activeStatus == CodeSuggestionStatus.Thinking ? "arc-ai-pulse" : null)),
                new UIText(Instruction) { Class = "truncate" },
            ],
        };

        var bodyNodes = new NodeList();
        if (activeStatus == CodeSuggestionStatus.Thinking)
        {
            bodyNodes.Add(new Div
            {
                Class = "flex items-center gap-2 px-4 py-6 text-xs text-muted",
                Children =
                [
                    ArcSpecialAiParts.Glyph(ArcIcons.LoaderCircle, "size-4 text-accent arc-ai-pulse"),
                    new UIText("Analyzing file and drafting diff hunks..."),
                ],
            });
        }
        else
        {
            for (int i = 0; i < hunks.Count; i++)
            {
                var hunk = hunks[i];
                var dec = decisions.TryGetValue(hunk.Id, out var d) ? d : CodeSuggestionDecision.Pending;

                var lineNodes = new NodeList(hunk.RemovedLines.Count + hunk.AddedLines.Count);
                if (dec != CodeSuggestionDecision.Accepted)
                {
                    for (int r = 0; r < hunk.RemovedLines.Count; r++)
                    {
                        lineNodes.Add(new Div
                        {
                            Key = "r-" + r.ToString(CultureInfo.InvariantCulture),
                            Class = ArcSpecialAiParts.Cn(
                                "flex items-start gap-2 px-3 py-1 font-mono text-[11px]",
                                dec == CodeSuggestionDecision.Rejected ? "text-foreground bg-surface" : "bg-danger-subtle/60 text-danger"),
                            Children =
                            [
                                new Span(dec == CodeSuggestionDecision.Rejected ? " " : "-") { Class = "w-3 shrink-0 select-none font-bold" },
                                new UIText(hunk.RemovedLines[r]) { Class = "break-all" },
                            ],
                        });
                    }
                }
                if (dec != CodeSuggestionDecision.Rejected)
                {
                    for (int a = 0; a < hunk.AddedLines.Count; a++)
                    {
                        lineNodes.Add(new Div
                        {
                            Key = "a-" + a.ToString(CultureInfo.InvariantCulture),
                            Class = ArcSpecialAiParts.Cn(
                                "flex items-start gap-2 px-3 py-1 font-mono text-[11px]",
                                dec == CodeSuggestionDecision.Accepted ? "text-foreground bg-surface" : "bg-success-subtle/60 text-success"),
                            Children =
                            [
                                new Span(dec == CodeSuggestionDecision.Accepted ? " " : "+") { Class = "w-3 shrink-0 select-none font-bold" },
                                new UIText(hunk.AddedLines[a]) { Class = "break-all" },
                            ],
                        });
                    }
                }

                var hunkControls = new NodeList();
                if (dec == CodeSuggestionDecision.Pending)
                {
                    var rejectBtn = new UIButton("Reject")
                    {
                        Class = "rounded-control border border-border bg-surface px-2 py-0.5 text-[11px] font-medium text-secondary hover:bg-danger-subtle hover:text-danger transition-colors cursor-pointer",
                        OnClick = _ => SetDecision(hunk, CodeSuggestionDecision.Rejected),
                    };
                    rejectBtn.Attributes["type"] = "button";
                    rejectBtn.Attributes["data-slot"] = "arc-code-suggestion-reject";

                    var acceptBtn = new UIButton("Accept")
                    {
                        Class = "rounded-control border-0 bg-accent px-2 py-0.5 text-[11px] font-medium text-accent-foreground hover:bg-accent-strong transition-colors cursor-pointer",
                        OnClick = _ => SetDecision(hunk, CodeSuggestionDecision.Accepted),
                    };
                    acceptBtn.Attributes["type"] = "button";
                    acceptBtn.Attributes["data-slot"] = "arc-code-suggestion-accept";

                    hunkControls.Add(rejectBtn);
                    hunkControls.Add(acceptBtn);
                }
                else
                {
                    hunkControls.Add(new Span(dec == CodeSuggestionDecision.Accepted ? "Accepted" : "Rejected")
                    {
                        Class = ArcSpecialAiParts.Cn(
                            "rounded-pill px-2 py-0.5 text-[10px] font-medium",
                            dec == CodeSuggestionDecision.Accepted ? "bg-success-subtle text-success" : "bg-surface-muted text-muted"),
                    });
                    var resetHunk = new UIButton("Undo")
                    {
                        Class = "rounded-control border-0 bg-transparent px-1.5 py-0.5 text-[11px] text-muted hover:text-foreground cursor-pointer",
                        OnClick = _ => SetDecision(hunk, CodeSuggestionDecision.Pending),
                    };
                    resetHunk.Attributes["type"] = "button";
                    hunkControls.Add(resetHunk);
                }

                var hunkBox = new Div
                {
                    Key = hunk.Id,
                    Class = "flex flex-col border-b border-border-subtle last:border-b-0",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center justify-between gap-2 bg-surface-muted/45 px-3 py-1.5",
                            Children =
                            [
                                new UIText(hunk.Summary) { Class = "truncate text-[11px] font-medium text-secondary" },
                                new Div { Class = "flex items-center gap-1.5 shrink-0", Children = hunkControls },
                            ],
                        },
                        new Div { Class = "flex flex-col", Children = lineNodes },
                    ],
                };
                hunkBox.Attributes["data-slot"] = "arc-code-suggestion-hunk";
                bodyNodes.Add(hunkBox);
            }
        }

        // Footer bulk actions
        var footerActions = new NodeList();
        if (pending > 0 && activeStatus == CodeSuggestionStatus.Ready)
        {
            var rejectAll = new UIButton("Reject all")
            {
                Class = "inline-flex h-7 items-center rounded-control border border-border bg-surface px-2.5 text-xs font-medium text-secondary hover:bg-surface-muted cursor-pointer",
                OnClick = _ => DecideAll(hunks, CodeSuggestionDecision.Rejected),
            };
            rejectAll.Attributes["type"] = "button";
            rejectAll.Attributes["data-slot"] = "arc-code-suggestion-reject-all";

            var acceptAll = new UIButton("Accept all")
            {
                Class = "inline-flex h-7 items-center rounded-control border-0 bg-accent px-2.5 text-xs font-medium text-accent-foreground hover:bg-accent-strong cursor-pointer",
                OnClick = _ => DecideAll(hunks, CodeSuggestionDecision.Accepted),
            };
            acceptAll.Attributes["type"] = "button";
            acceptAll.Attributes["data-slot"] = "arc-code-suggestion-accept-all";

            footerActions.Add(rejectAll);
            footerActions.Add(acceptAll);
        }
        if (AllowsRegenerate)
        {
            var regenBtn = new UIButton
            {
                Class = "inline-flex h-7 items-center gap-1 rounded-control border border-border bg-surface px-2.5 text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
                OnClick = _ => TriggerRegenerate(),
                Children = [ArcSpecialAiParts.Glyph(ArcIcons.RotateCcw, "size-3"), new UIText("Regenerate")],
            };
            regenBtn.Attributes["type"] = "button";
            regenBtn.Attributes["data-slot"] = "arc-code-suggestion-regenerate";
            footerActions.Add(regenBtn);
        }

        var footer = new Div
        {
            Class = "flex flex-wrap items-center justify-between gap-2 border-t border-border-subtle bg-surface-muted/25 px-4 py-2.5",
            Children =
            [
                new UIText(FormattableString.Invariant($"{hunks.Count} hunks")) { Class = "text-[11px] text-muted tabular-nums" },
                new Div { Class = "flex items-center gap-2", Children = footerActions },
            ],
        };

        return ArcSpecialAiParts.Style(
            new Div
            {
                Children =
                [
                    header,
                    promptRow,
                    new Div { Class = "flex flex-col", Children = bodyNodes },
                    footer,
                ],
            },
            "arc-code-suggestion",
            "flex w-full flex-col overflow-hidden rounded-surface border border-border bg-surface shadow-resting text-foreground",
            Class,
            Rest);
    }
}
