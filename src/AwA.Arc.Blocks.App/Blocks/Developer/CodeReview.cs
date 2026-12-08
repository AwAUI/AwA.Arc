using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using ArcInput = AwA.Arc.Input;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>PR code review card: file tabs with viewed tracking, unified diff with clickable inline comments, Resolve/Reopen, Apply suggestion, and Approve.</summary>
public sealed partial class CodeReview : Component
{
    private sealed record DiffLine(int Number, char Kind, string Content);
    private sealed record DiffFile(string Id, string Path, int Additions, int Deletions, DiffLine[] Lines);
    private sealed record ReviewThread(string Id, string FileId, int LineNumber, string Author, string Body, string? Suggestion, bool Resolved, bool Applied);

    private static readonly DiffFile[] Files =
    [
        new("f1", "src/Auth/TokenStore.cs", 14, 4,
        [
            new(82, ' ', "public async Task<SessionToken> RefreshAsync(string refreshToken)"),
            new(83, ' ', "{"),
            new(84, '-', "    var entry = await _store.FindAsync(refreshToken);"),
            new(85, '+', "    var entry = await _store.FindWithGraceAsync(refreshToken, TimeSpan.FromSeconds(30));"),
            new(86, ' ', "    if (entry is null || entry.RevokedAt is not null)"),
            new(87, '+', "        throw new UnauthorizedAccessException(\"Refresh token expired or revoked.\");"),
            new(88, ' ', "    return await IssueNextPairAsync(entry.UserId);"),
            new(89, ' ', "}"),
        ]),
        new("f2", "tests/Auth/TokenStoreTests.cs", 19, 1,
        [
            new(41, ' ', "[Fact]"),
            new(42, ' ', "public async Task Concurrent_refresh_succeeds_within_grace_window()"),
            new(43, ' ', "{"),
            new(44, '+', "    var first = await _sut.RefreshAsync(seedToken);"),
            new(45, '+', "    var second = await _sut.RefreshAsync(seedToken);"),
            new(46, '+', "    Assert.NotEqual(first.AccessToken, second.AccessToken);"),
            new(47, ' ', "}"),
        ]),
    ];

    private readonly State<string> _activeFileId = new("f1");
    private readonly State<HashSet<string>> _viewedFiles = new(new HashSet<string>(StringComparer.Ordinal) { "f1" });
    private readonly State<List<ReviewThread>> _threads = new(
    [
        new("t1", "f1", 85, "Alex Rivera", "Consider making the grace window configurable via AuthOptions instead of hardcoding 30 seconds.",
            "    var entry = await _store.FindWithGraceAsync(refreshToken, _options.RefreshGraceWindow);", false, false),
    ]);
    private readonly State<int?> _commentingLine = new((int?)null);
    private readonly State<string> _commentDraft = new("");
    private readonly State<bool> _approved = new(false);
    private readonly State<Dictionary<string, string>> _lineOverrides = new(new Dictionary<string, string>(StringComparer.Ordinal));
    private int _threadSeq = 2;

    public string PullRequestTitle { get; set; } = "PR #418 · Add 30s grace window for concurrent token refresh";
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        string fileId = _activeFileId.Value;
        var currentFile = Files.First(f => string.Equals(f.Id, fileId, StringComparison.Ordinal));
        var viewed = _viewedFiles.Value;
        var threads = _threads.Value;
        bool approved = _approved.Value;
        var overrides = _lineOverrides.Value;
        int? commentingLine = _commentingLine.Value;

        var header = BlockParts.HeaderBar(
            PullRequestTitle,
            viewed.Count.ToString(CultureInfo.InvariantCulture) + " of " + Files.Length.ToString(CultureInfo.InvariantCulture) + " files viewed · Click any diff line to comment",
            new ArcButton
            {
                Variant = approved ? ButtonVariant.Secondary : ButtonVariant.Primary,
                Size = ControlSize.Small,
                OnClick = _ => _approved.Value = !approved,
                Children =
                [
                    BlockParts.Glyph(approved ? ArcIcons.CircleCheck : ArcIcons.Check, BlockParts.Cn("size-3.5", approved ? "text-success" : null)),
                    new UIText(approved ? "Approved" : "Approve PR"),
                ],
            },
            ArcIcons.GitCompareArrows);

        // File tabs
        var tabRow = new NodeList();
        foreach (var f in Files)
        {
            string fid = f.Id;
            bool isActive = string.Equals(fid, fileId, StringComparison.Ordinal);
            bool isViewed = viewed.Contains(fid);

            var tab = new UIButton
            {
                Class = BlockParts.Cn(
                    "inline-flex items-center gap-2 border-b-2 px-4 py-2.5 text-xs font-mono cursor-pointer outline-none",
                    isActive ? "border-accent text-foreground font-semibold bg-surface" : "border-transparent text-secondary hover:text-foreground"),
                OnClick = _ =>
                {
                    _activeFileId.Value = fid;
                    _commentingLine.Value = null;
                },
                Children =
                [
                    BlockParts.Glyph(isViewed ? ArcIcons.CircleCheck : ArcIcons.FileCode, BlockParts.Cn("size-3.5", isViewed ? "text-success" : "text-muted")),
                    new UIText(f.Path),
                    new Span { Class = "text-success", Children = [new UIText("+" + f.Additions.ToString(CultureInfo.InvariantCulture))] },
                    new Span { Class = "text-danger", Children = [new UIText("-" + f.Deletions.ToString(CultureInfo.InvariantCulture))] },
                ],
            };
            tab.Attributes["type"] = "button";
            tabRow.Add(tab);
        }

        var fileBar = new Div
        {
            Class = "flex items-center justify-between gap-2 border-b border-border-subtle bg-surface-muted/30 pr-4 flex-wrap",
            Children =
            [
                new Div { Class = "flex items-center flex-wrap", Children = tabRow },
                new Checkbox
                {
                    Checked = viewed.Contains(fileId),
                    CheckedChanged = v =>
                    {
                        var next = new HashSet<string>(viewed, StringComparer.Ordinal);
                        if (v) next.Add(fileId);
                        else next.Remove(fileId);
                        _viewedFiles.Value = next;
                    },
                    Label = "Viewed",
                },
            ],
        };

        // Diff lines + inline threads
        var diffNodes = new NodeList();
        foreach (var line in currentFile.Lines)
        {
            int ln = line.Number;
            string overrideKey = fileId + ":" + ln.ToString(CultureInfo.InvariantCulture);
            string content = overrides.TryGetValue(overrideKey, out string? ov) ? ov : line.Content;

            string bgClass = line.Kind switch
            {
                '+' => "bg-success-subtle/35 text-foreground",
                '-' => "bg-danger-subtle/35 text-foreground",
                _ => "bg-surface text-secondary",
            };
            string gutterClass = line.Kind switch
            {
                '+' => "text-success",
                '-' => "text-danger",
                _ => "text-muted",
            };

            var lineBtn = new UIButton
            {
                Class = BlockParts.Cn("flex w-full items-center gap-3 px-4 py-1 font-mono text-xs text-left hover:bg-surface-muted/60 cursor-pointer", bgClass),
                OnClick = _ => _commentingLine.Value = commentingLine == ln ? null : ln,
                Children =
                [
                    new Span { Class = "w-8 shrink-0 text-right text-[11px] text-muted tabular-nums select-none", Children = [new UIText(ln.ToString(CultureInfo.InvariantCulture))] },
                    new Span { Class = BlockParts.Cn("w-3 shrink-0 font-bold select-none", gutterClass), Children = [new UIText(line.Kind.ToString())] },
                    new Span { Class = "flex-1 whitespace-pre overflow-x-auto", Children = [new UIText(content)] },
                    new Span { Class = "text-[10px] text-muted shrink-0", Children = [new UIText("+ comment")] },
                ],
            };
            lineBtn.Attributes["type"] = "button";
            diffNodes.Add(lineBtn);

            // Render inline threads for this line
            foreach (var thread in threads.Where(t => string.Equals(t.FileId, fileId, StringComparison.Ordinal) && t.LineNumber == ln))
            {
                string tid = thread.Id;
                if (thread.Resolved)
                {
                    diffNodes.Add(new Div
                    {
                        Class = "mx-4 my-1.5 flex items-center justify-between gap-2 rounded-control border border-border-subtle bg-surface-muted/40 px-3 py-1.5 text-xs text-muted",
                        Children =
                        [
                            new Span { Children = [new UIText("Conversation resolved · " + thread.Author)] },
                            new ArcButton
                            {
                                Key = "reopen-" + tid,
                                Variant = ButtonVariant.Ghost,
                                Size = ControlSize.Small,
                                OnClick = _ => ToggleResolved(tid),
                                Children = [new UIText("Reopen")],
                            },
                        ],
                    });
                }
                else
                {
                    var tChildren = new NodeList
                    {
                        new Div
                        {
                            Class = "flex items-center justify-between gap-2",
                            Children =
                            [
                                new Div
                                {
                                    Class = "flex items-center gap-2",
                                    Children =
                                    [
                                        new Avatar { Key = "av-" + tid, Name = thread.Author, Size = ControlSize.Small },
                                        new Span { Class = "text-xs font-semibold text-foreground", Children = [new UIText(thread.Author)] },
                                        new Span { Class = "text-[11px] text-muted", Children = [new UIText("on line " + ln.ToString(CultureInfo.InvariantCulture))] },
                                    ],
                                },
                                new ArcButton
                                {
                                    Key = "res-" + tid,
                                    Variant = ButtonVariant.Ghost,
                                    Size = ControlSize.Small,
                                    OnClick = _ => ToggleResolved(tid),
                                    Children = [BlockParts.Glyph(ArcIcons.Check, "size-3.5"), new UIText("Resolve")],
                                },
                            ],
                        },
                        new Div { Class = "text-xs text-secondary leading-relaxed", Children = [new UIText(thread.Body)] },
                    };

                    if (!string.IsNullOrEmpty(thread.Suggestion))
                    {
                        string suggestionCode = thread.Suggestion;
                        tChildren.Add(new Div
                        {
                            Class = "flex flex-col gap-2 rounded-control border border-border bg-surface-muted/50 p-2.5",
                            Children =
                            [
                                new Div
                                {
                                    Class = "flex items-center justify-between gap-2",
                                    Children =
                                    [
                                        new Span { Class = "text-[11px] font-semibold text-muted", Children = [new UIText("Suggested change")] },
                                        new ArcButton
                                        {
                                            Key = "apply-" + tid,
                                            Variant = thread.Applied ? ButtonVariant.Secondary : ButtonVariant.Primary,
                                            Size = ControlSize.Small,
                                            Disabled = thread.Applied,
                                            OnClick = _ =>
                                            {
                                                var nextOverrides = new Dictionary<string, string>(overrides, StringComparer.Ordinal)
                                                {
                                                    [overrideKey] = suggestionCode,
                                                };
                                                _lineOverrides.Value = nextOverrides;
                                                _threads.Value = _threads.Value.Select(x => string.Equals(x.Id, tid, StringComparison.Ordinal) ? x with { Applied = true } : x).ToList();
                                            },
                                            Children = [new UIText(thread.Applied ? "Applied to diff" : "Apply suggestion")],
                                        },
                                    ],
                                },
                                new Div { Class = "font-mono text-xs text-success overflow-x-auto", Children = [new UIText("+ " + suggestionCode)] },
                            ],
                        });
                    }

                    diffNodes.Add(new Div
                    {
                        Class = "mx-4 my-2 flex flex-col gap-2.5 rounded-panel border border-border bg-surface-raised p-3.5 shadow-resting",
                        Children = tChildren,
                    });
                }
            }

            // Inline comment composer
            if (commentingLine == ln)
            {
                diffNodes.Add(new Div
                {
                    Class = "mx-4 my-2 flex items-center gap-2 rounded-panel border border-accent/40 bg-surface-raised p-3",
                    Children =
                    [
                        new ArcInput
                        {
                            Key = "draft-" + fileId + "-" + ln.ToString(CultureInfo.InvariantCulture),
                            Value = _commentDraft.Value,
                            ValueChanged = v => _commentDraft.Value = v,
                            Placeholder = "Leave a review comment on line " + ln.ToString(CultureInfo.InvariantCulture) + "...",
                            Size = ControlSize.Small,
                            Class = "flex-1",
                        },
                        new ArcButton
                        {
                            Key = "post-" + fileId + "-" + ln.ToString(CultureInfo.InvariantCulture),
                            Variant = ButtonVariant.Primary,
                            Size = ControlSize.Small,
                            OnClick = _ => AddComment(fileId, ln),
                            Children = [new UIText("Comment")],
                        },
                    ],
                });
            }
        }

        return BlockParts.Shell(
            "arc-block-code-review",
            Class,
            Rest,
            [
                header,
                fileBar,
                new Div { Class = "flex flex-col py-2", Children = diffNodes },
                new BlockAnnouncer { Message = approved ? "Pull request approved" : null },
            ]);
    }

    private void ToggleResolved(string tid)
    {
        _threads.Value = _threads.Value
            .Select(t => string.Equals(t.Id, tid, StringComparison.Ordinal) ? t with { Resolved = !t.Resolved } : t)
            .ToList();
    }

    private void AddComment(string fileId, int lineNumber)
    {
        string text = _commentDraft.Value.Trim();
        if (string.IsNullOrEmpty(text)) return;
        int id = ++_threadSeq;
        var next = new List<ReviewThread>(_threads.Value)
        {
            new("t" + id.ToString(CultureInfo.InvariantCulture), fileId, lineNumber, "Maya Lin", text, null, false, false),
        };
        _threads.Value = next;
        _commentDraft.Value = "";
        _commentingLine.Value = null;
    }
}
