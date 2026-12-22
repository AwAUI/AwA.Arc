using System;
using System.Collections.Generic;
using AwAUI.Localization;

namespace AwA.Arc;

/// <summary>
/// Single comment node with optional nested replies for <see cref="CommentThread"/>.
/// Preserves 100% backward compatibility with the original 5-parameter positional record while
/// optionally carrying rich metadata (role badge, avatar, reactions, edited/deleted/resolved flags).
/// </summary>
public sealed record CommentItem(
    string Id,
    string Author,
    string Timestamp,
    string Body,
    IReadOnlyList<CommentItem>? Replies = null)
{
    /// <summary>Optional stable author id (defaults to <see cref="Author"/> when omitted).</summary>
    public string? AuthorId { get; init; }

    /// <summary>Optional role badge displayed next to the author name (e.g. "Author", "Maintainer").</summary>
    public string? AuthorRole { get; init; }

    /// <summary>Optional square portrait URL; deterministic OKLCH initials are rendered when null.</summary>
    public string? Avatar { get; init; }

    /// <summary>Optional UTC creation timestamp for relative time formatting and chronological sorting.</summary>
    public DateTimeOffset? CreatedAtUtc { get; init; }

    /// <summary>Shows "· edited" after the timestamp when true.</summary>
    public bool IsEdited { get; init; }

    /// <summary>Renders a quiet deleted placeholder while preserving child replies.</summary>
    public bool IsDeleted { get; init; }

    /// <summary>Marks this comment/sub-thread as resolved for Show/Hide Resolved filtering.</summary>
    public bool IsResolved { get; init; }

    /// <summary>Optional emoji reactions attached to this comment.</summary>
    public IReadOnlyList<CommentReaction>? Reactions { get; init; }
}

/// <summary>A person in a <see cref="CommentThread"/>: an author, the current user, or someone who can be mentioned.</summary>
public sealed record CommentAuthor
{
    /// <summary>Creates an empty author.</summary>
    public CommentAuthor()
    {
    }

    /// <summary>Creates an author.</summary>
    /// <param name="id">Stable id (decides whose comments the current user may edit and delete).</param>
    /// <param name="name">Display name; initials are derived from its first letters when there is no portrait.</param>
    /// <param name="avatar">Square portrait URL, or null for deterministic OKLCH initials.</param>
    /// <param name="role">Optional role badge (e.g. "Author", "Maintainer", "Design").</param>
    public CommentAuthor(string id, string name, string? avatar = null, string? role = null)
    {
        Id = id;
        Name = name;
        Avatar = avatar;
        Role = role;
    }

    /// <summary>Stable id.</summary>
    public string Id { get; init; } = string.Empty;

    /// <summary>Display name ("Mina Park"). Mentions are written "@Mina Park".</summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>Square portrait URL. Deterministic OKLCH initials are shown without one.</summary>
    public string? Avatar { get; init; }

    /// <summary>Optional role badge shown next to the author name.</summary>
    public string? Role { get; init; }
}

/// <summary>One emoji reaction under a comment and the people who chose it.</summary>
public sealed record CommentReaction
{
    /// <summary>Creates an empty reaction.</summary>
    public CommentReaction()
    {
    }

    /// <summary>Creates a reaction.</summary>
    public CommentReaction(string emoji, IReadOnlyList<string> userIds)
    {
        Emoji = emoji;
        UserIds = userIds;
    }

    /// <summary>The emoji ("👍").</summary>
    public string Emoji { get; init; } = string.Empty;

    /// <summary>Ids of the people who reacted.</summary>
    public IReadOnlyList<string> UserIds { get; init; } = Array.Empty<string>();
}

/// <summary>
/// Rich immutable comment node and its replies (1:1 with AtomUI.Arc's <c>ThreadComment</c>).
/// Every mutation produces a new tree sharing unchanged subtrees.
/// </summary>
public sealed record ThreadComment
{
    /// <summary>Creates an empty comment.</summary>
    public ThreadComment()
    {
    }

    /// <summary>Creates a comment.</summary>
    public ThreadComment(string id, CommentAuthor author, string body, string createdAt)
    {
        Id = id;
        Author = author;
        Body = body;
        CreatedAt = createdAt;
    }

    /// <summary>Stable id.</summary>
    public string Id { get; init; } = string.Empty;

    /// <summary>Who wrote it.</summary>
    public CommentAuthor Author { get; init; } = new();

    /// <summary>Plain text. "@Full Name" mentions of known people are highlighted.</summary>
    public string Body { get; init; } = string.Empty;

    /// <summary>Display label such as "2h" or "Sep 18". When empty and <see cref="CreatedAtUtc"/> is set, formatted relatively.</summary>
    public string CreatedAt { get; init; } = string.Empty;

    /// <summary>Optional UTC timestamp for relative time formatting and chronological sorting.</summary>
    public DateTimeOffset? CreatedAtUtc { get; init; }

    /// <summary>Shows "· edited" after the time.</summary>
    public bool IsEdited { get; init; }

    /// <summary>A deleted comment that still has replies keeps its place as a quiet placeholder.</summary>
    public bool IsDeleted { get; init; }

    /// <summary>Whether this individual comment/sub-thread is marked resolved.</summary>
    public bool IsResolved { get; init; }

    /// <summary>Reactions, in the order they were first added.</summary>
    public IReadOnlyList<CommentReaction> Reactions { get; init; } = Array.Empty<CommentReaction>();

    /// <summary>Replies, oldest first.</summary>
    public IReadOnlyList<ThreadComment> Replies { get; init; } = Array.Empty<ThreadComment>();
}

/// <summary>Sort order for top-level comments in <see cref="CommentThread"/>.</summary>
public enum CommentThreadSort
{
    /// <summary>Chronological order (oldest first, default).</summary>
    Oldest,

    /// <summary>Reverse chronological order (newest first).</summary>
    Newest,

    /// <summary>Ranked by engagement (total reactions + reply count, highest first).</summary>
    Top,
}

/// <summary>What kind of change a <see cref="CommentThreadChange"/> describes.</summary>
public enum CommentThreadChangeKind
{
    /// <summary>A new comment or reply.</summary>
    Reply,

    /// <summary>A comment's body was edited.</summary>
    Edit,

    /// <summary>A comment was deleted.</summary>
    Delete,

    /// <summary>A reaction was toggled.</summary>
    React,

    /// <summary>A comment or thread resolved state changed.</summary>
    Resolve,
}

/// <summary>
/// One discrete change made in a <see cref="CommentThread"/>, for syncing to a server without diffing trees.
/// </summary>
public sealed record CommentThreadChange
{
    public CommentThreadChangeKind Kind { get; init; }
    public string Id { get; init; } = string.Empty;
    public ThreadComment? Comment { get; init; }
    public string? ParentId { get; init; }
    public string? Body { get; init; }
    public string? Emoji { get; init; }
    public bool Added { get; init; }
    public bool IsResolved { get; init; }

    public static CommentThreadChange Reply(ThreadComment comment, string? parentId) =>
        new() { Kind = CommentThreadChangeKind.Reply, Id = comment.Id, Comment = comment, ParentId = parentId };

    public static CommentThreadChange Edit(string id, string body) =>
        new() { Kind = CommentThreadChangeKind.Edit, Id = id, Body = body };

    public static CommentThreadChange Delete(string id) =>
        new() { Kind = CommentThreadChangeKind.Delete, Id = id };

    public static CommentThreadChange React(string id, string emoji, bool added) =>
        new() { Kind = CommentThreadChangeKind.React, Id = id, Emoji = emoji, Added = added };

    public static CommentThreadChange Resolve(string id, bool isResolved) =>
        new() { Kind = CommentThreadChangeKind.Resolve, Id = id, IsResolved = isResolved };
}

/// <summary>Per-comment interactive mode.</summary>
internal enum CommentThreadItemMode
{
    View,
    Edit,
    Confirm,
    Picker,
}

/// <summary>Diagnostic counts of mounted on-demand subtrees for performance verification.</summary>
public readonly record struct CommentThreadSubtreeStats(
    int MountedComments,
    int CollapsedSubtrees,
    int MountedEditors,
    int MountedPickers,
    int MountedConfirms,
    int MountedReactionBars,
    int MountedRails);

/// <summary>
/// Every word a <see cref="CommentThread"/> shows or announces (1:1 with AtomUI.Arc's <c>CommentThreadLabels</c>).
/// Override single words with an initializer: <c>new CommentThreadLabels { Resolve = "Erledigen" }</c>.
/// </summary>
public sealed record CommentThreadLabels
{
    /// <summary>The English defaults.</summary>
    public static CommentThreadLabels Default { get; } = new();

    /// <summary>Creates labels whose defaults are resolved from the active localization catalogs.</summary>
    public static CommentThreadLabels FromLocalization(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    internal static CommentThreadLabels ResolveCached(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    private static CommentThreadLabels CreateLocalized(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        _ = localization.Culture;
        _ = localization.Version.Value;
        var d = Default;
        return new CommentThreadLabels
        {
            Thread = ArcLocalization.Text(localization, "arc.CommentThread.Thread", d.Thread),
            CommentCount = count => count == 1
                ? ArcLocalization.Text(localization, "arc.CommentThread.CommentCountOne", "1 comment")
                : ArcLocalization.Text(localization, "arc.CommentThread.CommentCount", "{0} comments", count),
            PeopleCount = count => count == 1
                ? ArcLocalization.Text(localization, "arc.CommentThread.PeopleCountOne", "1 person")
                : ArcLocalization.Text(localization, "arc.CommentThread.PeopleCount", "{0} people", count),
            Resolve = ArcLocalization.Text(localization, "arc.CommentThread.Resolve", d.Resolve),
            Resolved = ArcLocalization.Text(localization, "arc.CommentThread.Resolved", d.Resolved),
            Reopen = ArcLocalization.Text(localization, "arc.CommentThread.Reopen", d.Reopen),
            Empty = ArcLocalization.Text(localization, "arc.CommentThread.Empty", d.Empty),
            Reply = ArcLocalization.Text(localization, "arc.CommentThread.Reply", d.Reply),
            Edit = ArcLocalization.Text(localization, "arc.CommentThread.Edit", d.Edit),
            Delete = ArcLocalization.Text(localization, "arc.CommentThread.Delete", d.Delete),
            Cancel = ArcLocalization.Text(localization, "arc.CommentThread.Cancel", d.Cancel),
            Send = ArcLocalization.Text(localization, "arc.CommentThread.Send", d.Send),
            Save = ArcLocalization.Text(localization, "arc.CommentThread.Save", d.Save),
            EditComment = ArcLocalization.Text(localization, "arc.CommentThread.EditComment", d.EditComment),
            Edited = ArcLocalization.Text(localization, "arc.CommentThread.Edited", d.Edited),
            DeleteConfirm = ArcLocalization.Text(localization, "arc.CommentThread.DeleteConfirm", d.DeleteConfirm),
            DeletedText = ArcLocalization.Text(localization, "arc.CommentThread.DeletedText", d.DeletedText),
            DeletedComment = ArcLocalization.Text(localization, "arc.CommentThread.DeletedComment", d.DeletedComment),
            Undo = ArcLocalization.Text(localization, "arc.CommentThread.Undo", d.Undo),
            DeletedBanner = ArcLocalization.Text(localization, "arc.CommentThread.DeletedBanner", d.DeletedBanner),
            ReplyingTo = name => ArcLocalization.Text(localization, "arc.CommentThread.ReplyingTo", "Replying to {0}", name),
            CancelReply = ArcLocalization.Text(localization, "arc.CommentThread.CancelReply", d.CancelReply),
            ShowReplies = count => count == 1
                ? ArcLocalization.Text(localization, "arc.CommentThread.ShowRepliesOne", "Show 1 reply")
                : ArcLocalization.Text(localization, "arc.CommentThread.ShowReplies", "Show {0} replies", count),
            HideReplies = ArcLocalization.Text(localization, "arc.CommentThread.HideReplies", d.HideReplies),
            CollapseThread = ArcLocalization.Text(localization, "arc.CommentThread.CollapseThread", d.CollapseThread),
            ExpandThread = ArcLocalization.Text(localization, "arc.CommentThread.ExpandThread", d.ExpandThread),
            AddReaction = ArcLocalization.Text(localization, "arc.CommentThread.AddReaction", d.AddReaction),
            CloseReactions = ArcLocalization.Text(localization, "arc.CommentThread.CloseReactions", d.CloseReactions),
            Reactions = ArcLocalization.Text(localization, "arc.CommentThread.Reactions", d.Reactions),
            ReactWith = emoji => ArcLocalization.Text(localization, "arc.CommentThread.ReactWith", "React with {0}", emoji),
            ReactionCount = (emoji, count, includesYou) => includesYou
                ? ArcLocalization.Text(localization, "arc.CommentThread.ReactionCountIncludingYou", "{0} {1}, including you", emoji, count)
                : ArcLocalization.Text(localization, "arc.CommentThread.ReactionCount", "{0} {1}", emoji, count),
            Mentions = ArcLocalization.Text(localization, "arc.CommentThread.Mentions", d.Mentions),
            SortOldest = ArcLocalization.Text(localization, "arc.CommentThread.SortOldest", d.SortOldest),
            SortNewest = ArcLocalization.Text(localization, "arc.CommentThread.SortNewest", d.SortNewest),
            SortTop = ArcLocalization.Text(localization, "arc.CommentThread.SortTop", d.SortTop),
            ShowResolvedLabel = ArcLocalization.Text(localization, "arc.CommentThread.ShowResolvedLabel", d.ShowResolvedLabel),
        };
    }

    public string Thread { get; init; } = "Comment thread";
    public Func<int, string> CommentCount { get; init; } = static count => $"{count} {(count == 1 ? "comment" : "comments")}";
    public Func<int, string> PeopleCount { get; init; } = static count => $"{count} {(count == 1 ? "person" : "people")}";
    public string Resolve { get; init; } = "Resolve";
    public string Resolved { get; init; } = "Resolved";
    public string Reopen { get; init; } = "Reopen";
    public string Empty { get; init; } = "No comments yet. Start the conversation below.";
    public string Reply { get; init; } = "Reply";
    public string Edit { get; init; } = "Edit";
    public string Delete { get; init; } = "Delete";
    public string Cancel { get; init; } = "Cancel";
    public string Send { get; init; } = "Send";
    public string Save { get; init; } = "Save";
    public string EditComment { get; init; } = "Edit comment";
    public string Edited { get; init; } = "edited";
    public string DeleteConfirm { get; init; } = "Delete this comment?";
    public string DeletedText { get; init; } = "This comment was deleted";
    public string DeletedComment { get; init; } = "Deleted comment";
    public string Undo { get; init; } = "Undo";
    public string DeletedBanner { get; init; } = "Comment deleted.";
    public Func<string, string> ReplyingTo { get; init; } = static name => $"Replying to {name}";
    public string CancelReply { get; init; } = "Cancel reply";
    public Func<int, string> ShowReplies { get; init; } = static count => $"Show {count} {(count == 1 ? "reply" : "replies")}";
    public string HideReplies { get; init; } = "Hide replies";
    public string CollapseThread { get; init; } = "Collapse replies";
    public string ExpandThread { get; init; } = "Expand replies";
    public string AddReaction { get; init; } = "Add reaction";
    public string CloseReactions { get; init; } = "Close reactions";
    public string Reactions { get; init; } = "Reactions";
    public Func<string, string> ReactWith { get; init; } = static emoji => $"React with {emoji}";
    public Func<string, int, bool, string> ReactionCount { get; init; } =
        static (emoji, count, includesYou) => $"{emoji} {count}{(includesYou ? ", including you" : string.Empty)}";
    public string Mentions { get; init; } = "People";
    public string SortOldest { get; init; } = "Oldest";
    public string SortNewest { get; init; } = "Newest";
    public string SortTop { get; init; } = "Top";
    public string ShowResolvedLabel { get; init; } = "Show resolved";
}
