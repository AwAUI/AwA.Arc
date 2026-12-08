using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Single comment node with optional nested replies for <see cref="CommentThread"/>.</summary>
public sealed record CommentItem(
    string Id,
    string Author,
    string Timestamp,
    string Body,
    IReadOnlyList<CommentItem>? Replies = null);

/// <summary>
/// Nested discussion thread with initials avatars, author/timestamp metadata, and an inline reply composer toggle.
/// </summary>
public sealed partial class CommentThread : Component
{
    private readonly State<string?> _replyingToId = new((string?)null);
    private readonly State<string> _replyDraft = new("");

    public IReadOnlyList<CommentItem> Comments { get; set; } = Array.Empty<CommentItem>();
    public Action<string, string>? OnReply { get; set; }
    public string? Class { get; set; }
    public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var comments = Comments ?? Array.Empty<CommentItem>();
        string? replyingTo = _replyingToId.Value;
        string draft = _replyDraft.Value;

        var items = new NodeList(comments.Count);
        for (int i = 0; i < comments.Count; i++)
        {
            items.Add(RenderComment(comments[i], replyingTo, draft));
        }

        return ArcParts.Style(
            new Div { Children = items },
            "arc-comment-thread",
            "flex flex-col gap-4",
            Class,
            Rest);
    }

    private Node RenderComment(CommentItem comment, string? replyingTo, string draft)
    {
        string id = comment.Id;
        bool isReplying = string.Equals(replyingTo, id, StringComparison.Ordinal);

        var avatar = new Div
        {
            Class = "flex size-8 items-center justify-center rounded-pill bg-accent-subtle text-xs font-semibold text-accent shrink-0 select-none",
            Children = [new UIText(ExtractInitials(comment.Author))],
        };

        var replyToggle = new UIButton
        {
            Class = "inline-flex items-center gap-1.5 rounded-control px-2 py-1 text-xs font-medium text-muted hover:bg-surface-muted hover:text-foreground transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = _ => ToggleReply(id),
            Children =
            [
                ArcParts.Glyph(ArcIcons.Reply, "size-3.5 pointer-events-none"),
                new UIText(isReplying ? "Cancel" : "Reply"),
            ],
        };
        replyToggle.Attributes["type"] = "button";

        var bodyColumnChildren = new NodeList(5);
        bodyColumnChildren.Add(new Div
        {
            Class = "flex flex-wrap items-baseline gap-2",
            Children =
            [
                new UIText(comment.Author) { Class = "text-sm font-medium text-foreground" },
                new UIText(comment.Timestamp) { Class = "text-xs text-muted tabular-nums" },
            ],
        });
        bodyColumnChildren.Add(new UIText(comment.Body)
        {
            Class = "text-sm text-secondary leading-relaxed mt-1",
        });
        bodyColumnChildren.Add(new Div
        {
            Class = "flex items-center gap-2 mt-1.5",
            Children = [replyToggle],
        });

        if (isReplying)
        {
            var input = new UIInput
            {
                Value = draft,
                Placeholder = "Reply to " + comment.Author + "...",
                Class = "flex-1 min-w-0 h-9 rounded-control border border-border bg-surface px-3 text-sm text-foreground outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                OnInput = e => _replyDraft.Value = e.Value,
                OnSubmit = e => SubmitReply(id, e.Value),
            };

            var sendBtn = new UIButton
            {
                Disabled = string.IsNullOrWhiteSpace(draft),
                Class = "inline-flex h-9 items-center gap-1.5 rounded-control bg-control-on px-3 text-xs font-medium text-control-glyph arc-press-97 hover:opacity-90 disabled:opacity-40 cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring shrink-0",
                OnClick = _ => SubmitReply(id, _replyDraft.Peek()),
                Children =
                [
                    ArcParts.Glyph(ArcIcons.Send, "size-3.5 pointer-events-none"),
                    new UIText("Send"),
                ],
            };
            sendBtn.Attributes["type"] = "button";

            bodyColumnChildren.Add(new Div
            {
                Class = "flex items-center gap-2 mt-2.5 animate-arc-menu-item-in",
                Children = [input, sendBtn],
            });
        }

        if (comment.Replies is { Count: > 0 } replies)
        {
            var replyNodes = new NodeList(replies.Count);
            for (int i = 0; i < replies.Count; i++)
            {
                replyNodes.Add(RenderComment(replies[i], replyingTo, draft));
            }

            bodyColumnChildren.Add(new Div
            {
                Class = "mt-3 pl-4 border-l border-border flex flex-col gap-3.5",
                Children = replyNodes,
            });
        }

        var item = new Div
        {
            Key = comment.Id,
            Class = "flex items-start gap-3",
            Children =
            [
                avatar,
                new Div { Class = "flex-1 min-w-0 flex flex-col", Children = bodyColumnChildren },
            ],
        };
        item.Attributes["data-slot"] = "arc-comment-item";
        return item;
    }

    private void ToggleReply(string commentId)
    {
        if (string.Equals(_replyingToId.Peek(), commentId, StringComparison.Ordinal))
        {
            _replyingToId.Value = null;
            _replyDraft.Value = "";
        }
        else
        {
            _replyingToId.Value = commentId;
            _replyDraft.Value = "";
        }
    }

    private void SubmitReply(string commentId, string rawText)
    {
        string trimmed = (rawText ?? "").Trim();
        if (trimmed.Length == 0)
        {
            return;
        }

        OnReply?.Invoke(commentId, trimmed);
        _replyDraft.Value = "";
        _replyingToId.Value = null;
    }

    private static string ExtractInitials(string author)
    {
        if (string.IsNullOrWhiteSpace(author))
        {
            return "?";
        }

        string[] parts = author.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 1)
        {
            return char.ToUpper(parts[0][0], CultureInfo.CurrentCulture).ToString();
        }

        char first = char.ToUpper(parts[0][0], CultureInfo.CurrentCulture);
        char last = char.ToUpper(parts[^1][0], CultureInfo.CurrentCulture);
        return new string([first, last]);
    }
}
