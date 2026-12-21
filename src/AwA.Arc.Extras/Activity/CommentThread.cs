using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>
/// 1:1 Arc threaded discussion component with deterministic OKLCH avatars, author role badges, relative timestamps,
/// mention-highlighted bodies, hover-highlighted retained <see cref="DrawingSurface"/> connector rails, toggleable
/// emoji reactions &amp; inline reaction picker, inline edit &amp; delete-with-confirm/undo, Sort (Oldest / Newest / Top)
/// &amp; Show Resolved filtering, thread Resolve / Reopen chip morph, and <c>c5af74c8</c> lazy on-demand subtrees.
/// </summary>
[SuppressMessage("Design", "CA1001:Types that own disposable fields should be disposable", Justification = "Animation timer is disposed in Component.OnUnmount.")]
public sealed partial class CommentThread : Component
{
    private static readonly IReadOnlyList<string> s_defaultReactions = ["👍", "❤️", "🎉", "👀", "🚀", "✅"];
    private static readonly CommentAuthor s_defaultUser = new("me", "You");
    private static readonly TimeSpan s_frameStep = TimeSpan.FromMilliseconds(16);

    // ---- Reactive UI state ----
    private readonly State<int> _treeVersion = new(0);
    private readonly State<int> _resolvedVersion = new(0);
    private readonly State<CommentThreadSort?> _internalSort = new((CommentThreadSort?)null);
    private readonly State<bool?> _internalShowResolved = new((bool?)null);
    private readonly State<string?> _replyingToId = new((string?)null);
    private readonly State<string?> _replyingToName = new((string?)null);
    private readonly State<string?> _editingId = new((string?)null);
    private readonly State<string?> _confirmingId = new((string?)null);
    private readonly State<string?> _pickerId = new((string?)null);
    private readonly State<int> _collapseVersion = new(0);
    private readonly State<IReadOnlyList<ThreadComment>?> _undoSnapshot = new((IReadOnlyList<ThreadComment>?)null);

    private IReadOnlyList<ThreadComment>? _currentTree;
    private bool? _currentResolved;

    private readonly HashSet<string> _collapsed = new(StringComparer.Ordinal);
    private readonly Ref<Element> _faceRef = new();

    // Source tracking so external prop updates override uncontrolled internal edits cleanly.
    private IReadOnlyList<CommentItem>? _lastLegacyProp;
    private IReadOnlyList<ThreadComment>? _lastRichProp;
    private IReadOnlyList<ThreadComment>? _bridgedLegacy;
    private bool _lastResolvedProp;
    private bool _collapsedInitialized;
    private bool _readyNotified;

    // Imperative micro-motion state (zero DOM rebuilds, zero idle timers).
    private IDisposable? _animTimer;
    private Action? _animStep;
    private TimeSpan _animStart;
    private double _animDurationSec;
    private bool _animReduced;
    private int _buildCount;
    private CommentThreadSubtreeStats _subtreeStats;

    // ---- Backward-compatible properties ----

    /// <summary>Legacy comment list (100% backward compatible with <see cref="CommentItem"/>).</summary>
    public IReadOnlyList<CommentItem> Comments { get; set; } = Array.Empty<CommentItem>();

    /// <summary>Raised with <c>(parentId, body)</c> when a reply or comment is submitted.</summary>
    public Action<string, string>? OnReply { get; set; }

    /// <summary>Additional Tailwind classes merged onto the root container.</summary>
    public string? Class { get; set; }

    /// <summary>Additional attributes forwarded to the root element.</summary>
    [CaptureUnmatchedAttributes]
    public AttributeDictionary? Rest { get; set; }

    // ---- Full TKCode.Arc fidelity properties ----

    /// <summary>Rich immutable comment tree (takes precedence over <see cref="Comments"/> when provided).</summary>
    public IReadOnlyList<ThreadComment>? ThreadComments { get; set; }

    /// <summary>The current user; their comments show Edit and Delete actions.</summary>
    public CommentAuthor CurrentUser { get; set; } = s_defaultUser;

    /// <summary>People who can be @mentioned. Null (default) offers everyone in the thread plus <see cref="CurrentUser"/>.</summary>
    public IReadOnlyList<CommentAuthor>? People { get; set; }

    /// <summary>Optional thread title shown in the header and on the resolved chip.</summary>
    public string? Title { get; set; }

    /// <summary>Whether the thread is folded into the compact resolved chip.</summary>
    public bool IsResolved { get; set; }

    /// <summary>Placeholder text for the bottom composer.</summary>
    public string Placeholder { get; set; } = "Reply, or @mention someone";

    /// <summary>Emoji offered by the inline reaction picker.</summary>
    public IReadOnlyList<string> Reactions { get; set; } = s_defaultReactions;

    /// <summary>Maximum reply nesting depth (default 2, minimum 1). Deeper replies attach to the deepest allowed ancestor.</summary>
    public int MaxDepth { get; set; } = 2;

    /// <summary>Timestamp label for newly created comments (default "Just now").</summary>
    public string NowLabel { get; set; } = "Just now";

    /// <summary>Localizable strings and plural formatters.</summary>
    private CommentThreadLabels? _labelsOverride;
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public CommentThreadLabels Labels
    {
        get => _labelsOverride ?? CommentThreadLabels.FromLocalization(ArcLocalization.ResolveManager(this));
        set { _labelsOverride = value; }
    }

    private CommentThreadLabels EffectiveLabels =>
        _labelsOverride ?? CommentThreadLabels.ResolveCached(ArcLocalization.ResolveManager(this));

    /// <summary>Initial / controlled sort order for top-level comments (default <see cref="CommentThreadSort.Oldest"/>).</summary>
    public CommentThreadSort Sort { get; set; } = CommentThreadSort.Oldest;

    /// <summary>Whether resolved individual comments are included when filtering (default true).</summary>
    public bool ShowResolved { get; set; } = true;

    /// <summary>Whether to render the thread header (title, count, Resolve). Defaults to true when Title, ThreadComments, or ShowToolbar is set.</summary>
    public bool? ShowHeader { get; set; }

    /// <summary>Whether to show the Sort (Oldest / Newest / Top) and Show Resolved filter controls in the header.</summary>
    public bool ShowToolbar { get; set; }

    /// <summary>Whether to render the bottom composer (default true).</summary>
    public bool ShowComposer { get; set; } = true;

    /// <summary>Whether to show a quiet inline Undo banner after deleting a comment (default true).</summary>
    public bool EnableUndoDelete { get; set; } = true;

    /// <summary>Optional comment ids that start with their reply subtrees collapsed (lazily unmounted).</summary>
    public IReadOnlyCollection<string>? InitialCollapsedIds { get; set; }

    /// <summary>Optional narrow layout override (&lt;420px: 12px reply indent, compact composer).</summary>
    public bool IsNarrow { get; set; }

    /// <summary>Optional per-instance motion level override (defaults to <see cref="ArcThemeManager.MotionLevel"/>).</summary>
    public ArcMotionLevel? MotionLevel { get; set; }

    /// <summary>Raised after every comment mutation with the new immutable tree and discrete change record.</summary>
    public Action<IReadOnlyList<ThreadComment>, CommentThreadChange>? OnCommentsChanged { get; set; }

    /// <summary>Raised when the thread is resolved or reopened.</summary>
    public Action<bool>? OnResolvedChanged { get; set; }

    /// <summary>Raised when the active sort order changes.</summary>
    public Action<CommentThreadSort>? OnSortChanged { get; set; }

    /// <summary>Invoked once on mount with this component instance (for imperative control or testing).</summary>
    public Action<CommentThread>? OnReady { get; set; }

    // ---- Diagnostics & inspection properties ----

    /// <summary>Total number of <see cref="Build"/> invocations.</summary>
    public int BuildCount => _buildCount;

    /// <summary>True only while a transient imperative micro-motion timer is actively ticking (always false at rest).</summary>
    public bool HasActiveAnimationTimer => _animTimer is not null;

    /// <summary>Snapshot of mounted on-demand subtrees from the most recent render.</summary>
    public CommentThreadSubtreeStats SubtreeStats => _subtreeStats;

    /// <summary>The current effective comment tree.</summary>
    public IReadOnlyList<ThreadComment> EffectiveComments => ResolveCurrentTree();

    /// <summary>Whether the thread is currently resolved.</summary>
    public bool IsThreadResolved => _currentResolved ?? IsResolved;

    /// <summary>The comment id the composer is currently replying to, or null.</summary>
    public string? ReplyingToId => _replyingToId.Peek();

    /// <summary>The active sort mode.</summary>
    public CommentThreadSort ActiveSort => _internalSort.Peek() ?? Sort;

    /// <summary>Returns whether replies under <paramref name="commentId"/> are currently collapsed.</summary>
    public bool IsRepliesCollapsed(string commentId) => _collapsed.Contains(commentId);

    // ---- Public imperative API (1:1 with TKCode.Arc) ----

    /// <summary>Folds the thread into the resolved chip when it has at least one non-deleted comment.</summary>
    public void Resolve()
    {
        var tree = ResolveCurrentTree();
        if (!IsThreadResolved && CommentThreadTree.Count(tree) > 0)
        {
            SetResolvedInternal(true);
        }
    }

    /// <summary>Reopens a resolved thread.</summary>
    public void Reopen()
    {
        if (IsThreadResolved)
        {
            SetResolvedInternal(false);
        }
    }

    /// <summary>Targets the composer at <paramref name="commentId"/> and opens the "Replying to" banner.</summary>
    public void ReplyTo(string commentId)
    {
        var tree = ResolveCurrentTree();
        if (CommentThreadTree.Find(tree, commentId) is not { IsDeleted: false } target)
        {
            return;
        }
        _replyingToId.Value = commentId;
        _replyingToName.Value = target.Author.Name;
    }

    /// <summary>Cancels the active reply target.</summary>
    public void CancelReply()
    {
        if (_replyingToId.Peek() is null)
        {
            return;
        }
        _replyingToId.Value = null;
        _replyingToName.Value = null;
    }

    /// <summary>Opens the lazy inline edit composer for <paramref name="commentId"/>.</summary>
    public void BeginEdit(string commentId)
    {
        _confirmingId.Value = null;
        _pickerId.Value = null;
        _editingId.Value = commentId;
    }

    /// <summary>Closes the inline edit composer for <paramref name="commentId"/>.</summary>
    public void CancelEdit(string commentId)
    {
        if (string.Equals(_editingId.Peek(), commentId, StringComparison.Ordinal))
        {
            _editingId.Value = null;
        }
    }

    /// <summary>Saves an edited comment body and marks it edited.</summary>
    public void SaveEdit(string commentId, string body)
    {
        string trimmed = (body ?? string.Empty).Trim();
        if (trimmed.Length == 0)
        {
            return;
        }
        _editingId.Value = null;
        var next = CommentThreadTree.Map(ResolveCurrentTree(), commentId, c => c with { Body = trimmed, IsEdited = true });
        CommitTree(next, CommentThreadChange.Edit(commentId, trimmed));
    }

    /// <summary>Opens the lazy inline delete confirmation row for <paramref name="commentId"/>.</summary>
    public void BeginConfirmDelete(string commentId)
    {
        _editingId.Value = null;
        _pickerId.Value = null;
        _confirmingId.Value = commentId;
    }

    /// <summary>Cancels the inline delete confirmation for <paramref name="commentId"/>.</summary>
    public void CancelConfirmDelete(string commentId)
    {
        if (string.Equals(_confirmingId.Peek(), commentId, StringComparison.Ordinal))
        {
            _confirmingId.Value = null;
        }
    }

    /// <summary>
    /// Deletes <paramref name="commentId"/> (leaf comments are removed; parents with replies become a quiet deleted placeholder).
    /// </summary>
    public void DeleteComment(string commentId)
    {
        var current = ResolveCurrentTree();
        _confirmingId.Value = null;
        if (string.Equals(_replyingToId.Peek(), commentId, StringComparison.Ordinal))
        {
            _replyingToId.Value = null;
            _replyingToName.Value = null;
        }
        if (EnableUndoDelete)
        {
            _undoSnapshot.Value = current;
        }

        var next = CommentThreadTree.Map(current, commentId, c => c.Replies.Count > 0
            ? c with { IsDeleted = true, Body = string.Empty, Reactions = Array.Empty<CommentReaction>() }
            : null);
        CommitTree(next, CommentThreadChange.Delete(commentId));
    }

    /// <summary>Restores the comment tree from the last deletion when <see cref="EnableUndoDelete"/> is enabled.</summary>
    public void UndoDelete()
    {
        if (_undoSnapshot.Peek() is not { } snapshot)
        {
            return;
        }
        _undoSnapshot.Value = null;
        _currentTree = snapshot;
        _treeVersion.Value = _treeVersion.Peek() + 1;
        OnCommentsChanged?.Invoke(snapshot, CommentThreadChange.Edit(string.Empty, string.Empty));
    }

    /// <summary>Opens the lazy inline emoji reaction picker for <paramref name="commentId"/>.</summary>
    public void OpenReactionPicker(string commentId)
    {
        _confirmingId.Value = null;
        _editingId.Value = null;
        _pickerId.Value = string.Equals(_pickerId.Peek(), commentId, StringComparison.Ordinal) ? null : commentId;
    }

    /// <summary>Closes the emoji reaction picker for <paramref name="commentId"/>.</summary>
    public void CloseReactionPicker(string commentId)
    {
        if (string.Equals(_pickerId.Peek(), commentId, StringComparison.Ordinal))
        {
            _pickerId.Value = null;
        }
    }

    /// <summary>Toggles an emoji reaction for <see cref="CurrentUser"/> on <paramref name="commentId"/>.</summary>
    public void ToggleReaction(string commentId, string emoji)
    {
        var current = ResolveCurrentTree();
        if (CommentThreadTree.Find(current, commentId) is not { } target)
        {
            return;
        }

        var user = CurrentUser ?? s_defaultUser;
        string me = user.Id;
        var existingList = target.Reactions;
        CommentReaction? existing = null;
        for (int i = 0; i < existingList.Count; i++)
        {
            if (string.Equals(existingList[i].Emoji, emoji, StringComparison.Ordinal))
            {
                existing = existingList[i];
                break;
            }
        }

        bool hasMe = false;
        if (existing is not null)
        {
            for (int i = 0; i < existing.UserIds.Count; i++)
            {
                if (string.Equals(existing.UserIds[i], me, StringComparison.Ordinal))
                {
                    hasMe = true;
                    break;
                }
            }
        }

        bool added = !hasMe;
        var nextReactions = new List<CommentReaction>(existingList.Count + (added ? 1 : 0));
        if (existing is not null)
        {
            for (int i = 0; i < existingList.Count; i++)
            {
                var r = existingList[i];
                if (!string.Equals(r.Emoji, emoji, StringComparison.Ordinal))
                {
                    nextReactions.Add(r);
                    continue;
                }

                var users = new List<string>(r.UserIds.Count + (added ? 1 : 0));
                for (int u = 0; u < r.UserIds.Count; u++)
                {
                    if (added || !string.Equals(r.UserIds[u], me, StringComparison.Ordinal))
                    {
                        users.Add(r.UserIds[u]);
                    }
                }
                if (added)
                {
                    users.Add(me);
                }
                if (users.Count > 0)
                {
                    nextReactions.Add(r with { UserIds = users });
                }
            }
        }
        else
        {
            for (int i = 0; i < existingList.Count; i++)
            {
                nextReactions.Add(existingList[i]);
            }
            nextReactions.Add(new CommentReaction(emoji, [me]));
        }

        _pickerId.Value = null;
        var next = CommentThreadTree.Map(current, commentId, c => c with { Reactions = nextReactions });
        CommitTree(next, CommentThreadChange.React(commentId, emoji, added));
    }

    /// <summary>Collapses or expands the nested replies subtree under <paramref name="commentId"/>.</summary>
    public void ToggleReplies(string commentId)
    {
        if (!_collapsed.Remove(commentId))
        {
            _collapsed.Add(commentId);
        }
        _collapseVersion.Value = _collapseVersion.Peek() + 1;
    }

    /// <summary>Updates the active top-level sort order.</summary>
    public void SetSort(CommentThreadSort sort)
    {
        _internalSort.Value = sort;
        OnSortChanged?.Invoke(sort);
    }

    /// <summary>Toggles whether resolved individual comments are visible.</summary>
    public void SetShowResolved(bool show)
    {
        _internalShowResolved.Value = show;
    }

    // ---- Lifecycle ----

    protected override void OnUnmount()
    {
        StopAnimation();
        _animStep = null;
    }

    protected override Node Build()
    {
        _buildCount++;
        _ = _labelsOverride is null ? CommentThreadLabels.ResolveCached(ArcLocalization.ResolveManager(this)) : null;
        SyncExternalProps();

        // Read reactive state values so updates trigger re-render.
        _ = _treeVersion.Value;
        _ = _resolvedVersion.Value;
        _ = _collapseVersion.Value;
        var tree = ResolveCurrentTree();
        bool resolved = _currentResolved ?? IsResolved;
        var sort = _internalSort.Value ?? Sort;
        bool showResolved = _internalShowResolved.Value ?? ShowResolved;
        string? replyingToId = _replyingToId.Value;
        string? replyingToName = _replyingToName.Value;
        string? editingId = _editingId.Value;
        string? confirmingId = _confirmingId.Value;
        string? pickerId = _pickerId.Value;
        var undoSnapshot = _undoSnapshot.Value;

        if (!_readyNotified)
        {
            _readyNotified = true;
            OnReady?.Invoke(this);
        }

        var tokens = ArcThemeManager.PeekTokens();
        var palette = CommentThreadTokens.ResolvePalette(tokens);
        var labels = EffectiveLabels;
        var user = CurrentUser ?? s_defaultUser;
        var mentionable = People ?? CommentThreadTree.Authors(tree, user);
        int totalCount = CommentThreadTree.Count(tree);

        int mountedComments = 0;
        int collapsedSubtrees = 0;
        int mountedEditors = 0;
        int mountedPickers = 0;
        int mountedConfirms = 0;
        int mountedReactionBars = 0;
        int mountedRails = 0;

        Node faceNode;
        if (resolved)
        {
            // Lazy on-demand: when resolved, ZERO comment nodes / editors / composers are mounted!
            var participants = CommentThreadTree.Authors(tree);
            faceNode = RenderResolvedFace(labels, palette, totalCount, participants);
        }
        else
        {
            faceNode = RenderThreadFace(
                tree,
                labels,
                palette,
                user,
                mentionable,
                totalCount,
                sort,
                showResolved,
                replyingToId,
                replyingToName,
                editingId,
                confirmingId,
                pickerId,
                undoSnapshot,
                ref mountedComments,
                ref collapsedSubtrees,
                ref mountedEditors,
                ref mountedPickers,
                ref mountedConfirms,
                ref mountedReactionBars,
                ref mountedRails);
        }

        _subtreeStats = new CommentThreadSubtreeStats(
            MountedComments: mountedComments,
            CollapsedSubtrees: collapsedSubtrees,
            MountedEditors: mountedEditors,
            MountedPickers: mountedPickers,
            MountedConfirms: mountedConfirms,
            MountedReactionBars: mountedReactionBars,
            MountedRails: mountedRails);

        var root = new Div
        {
            Children = [faceNode],
        };
        root.Attributes["role"] = "region";
        root.Attributes["aria-label"] = labels.Thread;
        root.Attributes["data-resolved"] = resolved ? "true" : "false";
        root.Attributes["data-sort"] = sort.ToString().ToLowerInvariant();

        return ArcParts.Style(
            root,
            "arc-comment-thread",
            resolved
                ? "rounded-[22px] border border-border bg-surface text-foreground"
                : "flex flex-col gap-3 rounded-panel border border-border bg-surface text-foreground",
            Class,
            Rest);
    }

    // ---- Face renderers ----

    private Node RenderResolvedFace(
        CommentThreadLabels labels,
        CommentThreadPalette palette,
        int totalCount,
        List<CommentAuthor> participants)
    {
        string titleLine = string.IsNullOrWhiteSpace(Title)
            ? labels.Resolved
            : $"{labels.Resolved} · {Title}";
        string metaLine = $"{labels.CommentCount(totalCount)} · {labels.PeopleCount(participants.Count)}";

        var reopenBtn = new UIButton
        {
            Class = "inline-flex h-8 items-center gap-1.5 rounded-pill border border-border bg-surface px-3 text-xs font-medium text-foreground hover:bg-surface-muted transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring shrink-0",
            OnClick = _ => Reopen(),
            Children =
            [
                ArcParts.Glyph(ArcIcons.RotateCcw, "size-3.5 pointer-events-none"),
                new UIText(labels.Reopen),
            ],
        };
        reopenBtn.Attributes["type"] = "button";
        reopenBtn.Attributes["aria-label"] = labels.Reopen;
        reopenBtn.Attributes["data-slot"] = "arc-comment-reopen";

        var row = new Div
        {
            Ref = _faceRef,
            Class = "flex items-center gap-3 px-3.5 py-2.5",
            Children =
            [
                new CommentThreadResolvedBadge
                {
                    BackgroundColor = palette.ResolvedIconBackground,
                    CheckColor = palette.Success,
                },
                new Div
                {
                    Class = "flex-1 min-w-0 flex flex-col",
                    Children =
                    [
                        new UIText(titleLine) { Class = "text-sm font-medium text-foreground truncate" },
                        new UIText(metaLine) { Class = "text-xs text-muted tabular-nums" },
                    ],
                },
                CommentThreadVisuals.RenderAvatarStack(participants, CommentThreadTokens.ResolvedAvatarDiameter, palette.IsDark),
                reopenBtn,
            ],
        };
        row.Attributes["data-slot"] = "arc-comment-resolved";
        return row;
    }

    private Node RenderThreadFace(
        IReadOnlyList<ThreadComment> tree,
        CommentThreadLabels labels,
        CommentThreadPalette palette,
        CommentAuthor user,
        IReadOnlyList<CommentAuthor> mentionable,
        int totalCount,
        CommentThreadSort sort,
        bool showResolved,
        string? replyingToId,
        string? replyingToName,
        string? editingId,
        string? confirmingId,
        string? pickerId,
        IReadOnlyList<ThreadComment>? undoSnapshot,
        ref int mountedComments,
        ref int collapsedSubtrees,
        ref int mountedEditors,
        ref int mountedPickers,
        ref int mountedConfirms,
        ref int mountedReactionBars,
        ref int mountedRails)
    {
        var sections = new NodeList(5);

        bool renderHeader = ShowHeader ?? (Title is not null || ThreadComments is not null || ShowToolbar);
        if (renderHeader)
        {
            sections.Add(RenderHeader(labels, totalCount, sort, showResolved));
        }

        // Filter & sort top-level comments.
        IReadOnlyList<ThreadComment> visibleTop = FilterResolved(tree, showResolved);
        visibleTop = CommentThreadTree.Sort(visibleTop, sort);

        if (visibleTop.Count > 0)
        {
            var listChildren = new NodeList(visibleTop.Count);
            for (int i = 0; i < visibleTop.Count; i++)
            {
                listChildren.Add(RenderComment(
                    visibleTop[i],
                    depth: 0,
                    labels,
                    palette,
                    user,
                    mentionable,
                    editingId,
                    confirmingId,
                    pickerId,
                    showResolved,
                    ref mountedComments,
                    ref collapsedSubtrees,
                    ref mountedEditors,
                    ref mountedPickers,
                    ref mountedConfirms,
                    ref mountedReactionBars,
                    ref mountedRails));
            }

            var list = new Div
            {
                Class = "flex flex-col gap-1 px-2",
                Children = listChildren,
            };
            list.Attributes["data-slot"] = "arc-comment-list";
            sections.Add(list);
        }
        else
        {
            var empty = new Div
            {
                Class = "px-4 py-3 text-sm text-muted",
                Children = [new UIText(labels.Empty)],
            };
            empty.Attributes["data-slot"] = "arc-comment-empty";
            sections.Add(empty);
        }

        // Lazy on-demand Undo banner after delete.
        if (undoSnapshot is not null && EnableUndoDelete)
        {
            var undoBtn = new UIButton
            {
                Class = "inline-flex h-7 items-center rounded-pill px-2.5 text-xs font-medium text-accent hover:bg-accent-subtle transition-colors cursor-pointer outline-none",
                OnClick = _ => UndoDelete(),
                Children = [new UIText(labels.Undo)],
            };
            undoBtn.Attributes["type"] = "button";
            undoBtn.Attributes["data-slot"] = "arc-comment-undo";

            var dismissBtn = new UIButton
            {
                Class = "inline-flex size-6 items-center justify-center rounded-pill text-muted hover:bg-surface-muted hover:text-foreground transition-colors cursor-pointer outline-none",
                OnClick = _ => _undoSnapshot.Value = null,
                Children = [ArcParts.Glyph(ArcIcons.X, "size-3.5 pointer-events-none")],
            };
            dismissBtn.Attributes["type"] = "button";
            dismissBtn.Attributes["aria-label"] = labels.Cancel;

            var banner = new Div
            {
                Class = "mx-3 px-3 py-1.5 rounded-control bg-surface-muted border border-border-subtle flex items-center justify-between gap-2 text-xs text-secondary",
                Children =
                [
                    new UIText(labels.DeletedBanner),
                    new Div { Class = "flex items-center gap-1", Children = [undoBtn, dismissBtn] },
                ],
            };
            banner.Attributes["data-slot"] = "arc-comment-undo-banner";
            sections.Add(banner);
        }

        if (ShowComposer)
        {
            var composerChildren = new NodeList(2);

            // Lazy on-demand "Replying to" bar: NOT mounted unless replying to a comment!
            if (!string.IsNullOrEmpty(replyingToId) && !string.IsNullOrEmpty(replyingToName))
            {
                var cancelReplyBtn = new UIButton
                {
                    Class = "inline-flex size-[22px] items-center justify-center rounded-pill text-muted hover:bg-surface-muted hover:text-foreground transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    OnClick = _ => CancelReply(),
                    Children = [ArcParts.Glyph(ArcIcons.X, "size-3.5 pointer-events-none")],
                };
                cancelReplyBtn.Attributes["type"] = "button";
                cancelReplyBtn.Attributes["aria-label"] = labels.CancelReply;
                cancelReplyBtn.Attributes["data-slot"] = "arc-comment-cancel-reply";

                var replyingBar = new Div
                {
                    Class = IsNarrow
                        ? "flex items-center gap-1.5 pb-2 pl-0.5 text-xs text-secondary"
                        : "flex items-center gap-1.5 pb-2 pl-[38px] text-xs text-secondary",
                    Children =
                    [
                        ArcParts.Glyph(ArcIcons.CornerDownRight, "size-3.5 text-muted pointer-events-none"),
                        new UIText(labels.ReplyingTo(replyingToName!)) { Class = "font-medium text-foreground" },
                        cancelReplyBtn,
                    ],
                };
                replyingBar.Attributes["data-slot"] = "arc-comment-replying-bar";
                composerChildren.Add(replyingBar);
            }

            composerChildren.Add(new CommentThreadComposer
            {
                Key = "main-composer",
                IsCompact = false,
                IsNarrow = IsNarrow,
                LeadingAuthor = user,
                People = mentionable,
                Placeholder = Placeholder,
                SubmitLabel = labels.Send,
                CancelLabel = labels.Cancel,
                MentionsLabel = labels.Mentions,
                IsDark = palette.IsDark,
                OnSubmit = HandleComposerSubmit,
                OnCancel = !string.IsNullOrEmpty(replyingToId) ? CancelReply : null,
            });

            var composerArea = new Div
            {
                Class = "mt-1 border-t border-border-subtle px-3 pt-2.5 pb-3 flex flex-col",
                Children = composerChildren,
            };
            composerArea.Attributes["data-slot"] = "arc-comment-composer-area";
            sections.Add(composerArea);
        }

        return new Div
        {
            Ref = _faceRef,
            Class = "flex flex-col",
            Children = sections,
        };
    }

    private Node RenderHeader(CommentThreadLabels labels, int totalCount, CommentThreadSort sort, bool showResolved)
    {
        var headingChildren = new NodeList(2);
        if (!string.IsNullOrWhiteSpace(Title))
        {
            headingChildren.Add(new UIText(Title!) { Class = "text-sm font-medium text-foreground truncate" });
        }
        headingChildren.Add(new UIText(labels.CommentCount(totalCount)) { Class = "text-xs text-muted tabular-nums" });

        var controls = new NodeList(3);
        if (ShowToolbar)
        {
            // Sort pills: Oldest / Newest / Top
            var sortButtons = new NodeList(3);
            sortButtons.Add(RenderSortPill(CommentThreadSort.Oldest, labels.SortOldest, sort));
            sortButtons.Add(RenderSortPill(CommentThreadSort.Newest, labels.SortNewest, sort));
            sortButtons.Add(RenderSortPill(CommentThreadSort.Top, labels.SortTop, sort));

            var sortGroup = new Div
            {
                Class = "inline-flex items-center rounded-pill bg-surface-muted p-0.5 gap-0.5",
                Children = sortButtons,
            };
            sortGroup.Attributes["role"] = "group";
            sortGroup.Attributes["data-slot"] = "arc-comment-sort";
            controls.Add(sortGroup);

            // Show Resolved filter toggle
            var filterBtn = new UIButton
            {
                Class = ArcParts.Cn(
                    "inline-flex h-7 items-center gap-1 rounded-pill border px-2.5 text-xs font-medium transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    showResolved
                        ? "border-accent bg-accent-subtle text-accent"
                        : "border-border bg-surface text-muted hover:text-foreground"),
                OnClick = _ => SetShowResolved(!showResolved),
                Children =
                [
                    ArcParts.Glyph(ArcIcons.Filter, "size-3 pointer-events-none"),
                    new UIText(labels.ShowResolvedLabel),
                ],
            };
            filterBtn.Attributes["type"] = "button";
            filterBtn.Attributes["aria-pressed"] = showResolved ? "true" : "false";
            filterBtn.Attributes["data-slot"] = "arc-comment-filter-resolved";
            controls.Add(filterBtn);
        }

        var resolveBtn = new UIButton
        {
            Disabled = totalCount == 0,
            Class = "inline-flex h-8 items-center gap-1.5 rounded-pill border border-border bg-surface px-3 text-xs font-medium text-foreground hover:bg-surface-muted disabled:opacity-45 transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring shrink-0",
            OnClick = _ => Resolve(),
            Children =
            [
                ArcParts.Glyph(ArcIcons.Check, "size-3.5 pointer-events-none"),
                new UIText(labels.Resolve),
            ],
        };
        resolveBtn.Attributes["type"] = "button";
        resolveBtn.Attributes["aria-label"] = labels.Resolve;
        resolveBtn.Attributes["data-slot"] = "arc-comment-resolve";
        controls.Add(resolveBtn);

        var header = new Div
        {
            Class = "flex flex-wrap items-center justify-between gap-3 pl-[18px] pr-3 pt-3 pb-2",
            Children =
            [
                new Div { Class = "min-w-0 flex flex-col", Children = headingChildren },
                new Div { Class = "flex flex-wrap items-center gap-2", Children = controls },
            ],
        };
        header.Attributes["data-slot"] = "arc-comment-header";
        return header;
    }

    private Node RenderSortPill(CommentThreadSort mode, string text, CommentThreadSort active)
    {
        bool isActive = mode == active;
        var btn = new UIButton
        {
            Class = ArcParts.Cn(
                "inline-flex h-6 items-center rounded-pill px-2 text-xs font-medium transition-colors cursor-pointer outline-none",
                isActive
                    ? "bg-surface text-foreground shadow-sm"
                    : "text-muted hover:text-foreground"),
            OnClick = _ => SetSort(mode),
            Children = [new UIText(text)],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["aria-pressed"] = isActive ? "true" : "false";
        btn.Attributes["data-slot"] = "arc-comment-sort-" + mode.ToString().ToLowerInvariant();
        return btn;
    }

    // ---- Recursive comment renderer with lazy on-demand subtrees ----

    private Node RenderComment(
        ThreadComment comment,
        int depth,
        CommentThreadLabels labels,
        CommentThreadPalette palette,
        CommentAuthor user,
        IReadOnlyList<CommentAuthor> mentionable,
        string? editingId,
        string? confirmingId,
        string? pickerId,
        bool showResolved,
        ref int mountedComments,
        ref int collapsedSubtrees,
        ref int mountedEditors,
        ref int mountedPickers,
        ref int mountedConfirms,
        ref int mountedReactionBars,
        ref int mountedRails)
    {
        mountedComments++;
        string id = comment.Id;
        bool isMine = string.Equals(comment.Author.Id, user.Id, StringComparison.Ordinal);
        bool isDeleted = comment.IsDeleted;
        CommentThreadItemMode mode = isDeleted
            ? CommentThreadItemMode.View
            : string.Equals(editingId, id, StringComparison.Ordinal) ? CommentThreadItemMode.Edit
            : string.Equals(confirmingId, id, StringComparison.Ordinal) ? CommentThreadItemMode.Confirm
            : string.Equals(pickerId, id, StringComparison.Ordinal) ? CommentThreadItemMode.Picker
            : CommentThreadItemMode.View;

        Node portrait;
        if (isDeleted)
        {
            var dot = new Div
            {
                Class = "flex size-7 items-center justify-center shrink-0",
                Children =
                [
                    new Div
                    {
                        Class = "size-2 rounded-pill",
                        Attributes = { ["style"] = "background-color:" + Oklch.ToCssHex(palette.DeletedDotColor) + ";" },
                    },
                ],
            };
            dot.Attributes["aria-hidden"] = "true";
            portrait = dot;
        }
        else
        {
            portrait = CommentThreadVisuals.RenderAvatar(comment.Author, CommentThreadTokens.AvatarDiameter, palette.IsDark);
        }

        var mainChildren = new NodeList(5);
        if (isDeleted)
        {
            var deletedText = new UIText(labels.DeletedText)
            {
                Class = "text-xs italic text-muted mt-1",
            };
            deletedText.Attributes["data-slot"] = "arc-comment-deleted";
            mainChildren.Add(deletedText);
        }
        else
        {
            // Meta row: author name, optional role badge, timestamp (+ "· edited"), optional resolved badge.
            var metaChildren = new NodeList(4);
            metaChildren.Add(new UIText(comment.Author.Name)
            {
                Class = "text-sm font-medium text-foreground truncate",
            });

            if (!string.IsNullOrWhiteSpace(comment.Author.Role))
            {
                var roleBadge = new Span
                {
                    Class = "inline-flex items-center rounded-pill px-1.5 py-0.5 text-[11px] font-medium leading-none",
                    Children = [new UIText(comment.Author.Role!)],
                };
                roleBadge.Attributes["style"] = FormattableString.Invariant(
                    $"background-color:{Oklch.ToCssHex(palette.RoleBadgeBackground)};color:{Oklch.ToCssHex(palette.RoleBadgeForeground)};");
                roleBadge.Attributes["data-slot"] = "arc-comment-role";
                metaChildren.Add(roleBadge);
            }

            string timeDisplay = !string.IsNullOrEmpty(comment.CreatedAt)
                ? comment.CreatedAt
                : comment.CreatedAtUtc.HasValue
                    ? CommentThreadTree.FormatRelativeTime(comment.CreatedAtUtc.Value, DateTimeOffset.UtcNow, NowLabel)
                    : string.Empty;
            if (comment.IsEdited && !string.IsNullOrEmpty(timeDisplay))
            {
                timeDisplay = $"{timeDisplay} · {labels.Edited}";
            }
            else if (comment.IsEdited)
            {
                timeDisplay = labels.Edited;
            }

            if (!string.IsNullOrEmpty(timeDisplay))
            {
                metaChildren.Add(new UIText(timeDisplay)
                {
                    Class = "text-xs text-muted tabular-nums",
                });
            }

            if (comment.IsResolved)
            {
                var resolvedPill = new Span
                {
                    Class = "inline-flex items-center gap-1 rounded-pill px-1.5 py-0.5 text-[11px] font-medium leading-none",
                    Children = [new UIText(labels.Resolved)],
                };
                resolvedPill.Attributes["style"] = FormattableString.Invariant(
                    $"background-color:{Oklch.ToCssHex(palette.ResolvedIconBackground)};color:{Oklch.ToCssHex(palette.Success)};");
                resolvedPill.Attributes["data-slot"] = "arc-comment-item-resolved";
                metaChildren.Add(resolvedPill);
            }

            mainChildren.Add(new Div
            {
                Class = "flex flex-wrap items-center gap-2",
                Children = metaChildren,
            });

            if (mode == CommentThreadItemMode.Edit)
            {
                // Lazy on-demand inline edit composer: ONLY mounted when editing this comment!
                mountedEditors++;
                mainChildren.Add(new CommentThreadComposer
                {
                    Key = "edit-" + id,
                    IsCompact = true,
                    IsNarrow = IsNarrow,
                    People = mentionable,
                    InitialText = comment.Body,
                    Placeholder = labels.EditComment,
                    SubmitLabel = labels.Save,
                    CancelLabel = labels.Cancel,
                    MentionsLabel = labels.Mentions,
                    IsDark = palette.IsDark,
                    OnSubmit = body => SaveEdit(id, body),
                    OnCancel = () => CancelEdit(id),
                });
            }
            else
            {
                // Comment body with highlighted @mentions.
                mainChildren.Add(CommentThreadVisuals.RenderBody(comment.Body, mentionable, palette));

                // Footer: lazy reaction bar (only when reactions > 0) + actions/picker/confirm sequence.
                var footerChildren = new NodeList(2);
                if (comment.Reactions.Count > 0)
                {
                    mountedReactionBars++;
                    footerChildren.Add(RenderReactionBar(id, comment.Reactions, user.Id, labels, palette));
                }

                if (mode == CommentThreadItemMode.Picker)
                {
                    mountedPickers++;
                    footerChildren.Add(RenderReactionPicker(id, comment.Reactions, user.Id, labels));
                }
                else if (mode == CommentThreadItemMode.Confirm)
                {
                    mountedConfirms++;
                    footerChildren.Add(RenderDeleteConfirm(id, labels, palette));
                }
                else
                {
                    footerChildren.Add(RenderActionRow(id, isMine, labels));
                }

                var footer = new Div
                {
                    Class = "mt-1 min-h-[30px] flex flex-wrap items-center gap-x-2 gap-y-1",
                    Children = footerChildren,
                };
                footer.Attributes["data-slot"] = "arc-comment-footer";
                mainChildren.Add(footer);
            }
        }

        // Replies toggle & lazy on-demand nested replies subtree!
        IReadOnlyList<ThreadComment> visibleReplies = FilterResolved(comment.Replies, showResolved);
        bool hasReplies = visibleReplies.Count > 0;
        bool isCollapsed = hasReplies && _collapsed.Contains(id);

        if (hasReplies)
        {
            int replyCount = CommentThreadTree.Count(visibleReplies);
            var toggleChildren = new NodeList(3);
            if (isCollapsed)
            {
                toggleChildren.Add(CommentThreadVisuals.RenderAvatarStack(
                    CommentThreadTree.Authors(visibleReplies),
                    CommentThreadTokens.ToggleAvatarDiameter,
                    palette.IsDark,
                    maxCount: 3));
            }
            toggleChildren.Add(ArcParts.Glyph(
                isCollapsed ? ArcIcons.ChevronRight : ArcIcons.ChevronDown,
                "size-3.5 text-muted pointer-events-none"));
            toggleChildren.Add(new UIText(isCollapsed ? labels.ShowReplies(replyCount) : labels.HideReplies));

            var toggleBtn = new UIButton
            {
                Class = "mt-0.5 -ml-1.5 inline-flex h-7 items-center gap-1.5 rounded-pill px-2 text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring w-fit",
                OnClick = _ => ToggleReplies(id),
                Children = toggleChildren,
            };
            toggleBtn.Attributes["type"] = "button";
            toggleBtn.Attributes["aria-expanded"] = isCollapsed ? "false" : "true";
            toggleBtn.Attributes["data-slot"] = "arc-comment-replies-toggle";
            mainChildren.Add(toggleBtn);
        }

        var article = new Div
        {
            Class = "flex items-start gap-2.5 rounded-[16px] p-2.5 hover:bg-surface-muted/40 transition-colors",
            Children =
            [
                portrait,
                new Div { Class = "flex-1 min-w-0 flex flex-col gap-0.5", Children = mainChildren },
            ],
        };
        article.Attributes["role"] = "article";
        article.Attributes["aria-label"] = isDeleted ? labels.DeletedComment : $"{comment.Author.Name}, {comment.CreatedAt}";

        var itemChildren = new NodeList(hasReplies && !isCollapsed ? 2 : 1);
        itemChildren.Add(article);

        if (hasReplies)
        {
            if (isCollapsed)
            {
                // c5af74c8 lazy on-demand optimization: collapsed reply subtrees are NOT mounted at all!
                collapsedSubtrees++;
            }
            else
            {
                mountedRails++;
                var replyNodes = new NodeList(visibleReplies.Count);
                for (int i = 0; i < visibleReplies.Count; i++)
                {
                    replyNodes.Add(RenderComment(
                        visibleReplies[i],
                        depth + 1,
                        labels,
                        palette,
                        user,
                        mentionable,
                        editingId,
                        confirmingId,
                        pickerId,
                        showResolved,
                        ref mountedComments,
                        ref collapsedSubtrees,
                        ref mountedEditors,
                        ref mountedPickers,
                        ref mountedConfirms,
                        ref mountedReactionBars,
                        ref mountedRails));
                }

                var rail = new CommentThreadRail
                {
                    Key = "rail-" + id,
                    RailColor = palette.RailColor,
                    HoverColor = palette.RailHoverColor,
                    AriaLabel = labels.CollapseThread,
                    OnToggle = () => ToggleReplies(id),
                };

                var repliesContainer = new Div
                {
                    Class = IsNarrow
                        ? "ml-3 flex items-stretch gap-2"
                        : "ml-6 flex items-stretch gap-2",
                    Children =
                    [
                        rail,
                        new Div { Class = "flex-1 min-w-0 flex flex-col gap-1", Children = replyNodes },
                    ],
                };
                repliesContainer.Attributes["data-slot"] = "arc-comment-replies";
                itemChildren.Add(repliesContainer);
            }
        }

        var wrapper = new Div
        {
            Key = id,
            Class = "flex flex-col",
            Children = itemChildren,
        };
        wrapper.Attributes["data-slot"] = "arc-comment-item";
        wrapper.Attributes["data-comment-id"] = id;
        wrapper.Attributes["data-depth"] = depth.ToString(CultureInfo.InvariantCulture);
        return wrapper;
    }

    private Node RenderReactionBar(
        string commentId,
        IReadOnlyList<CommentReaction> reactions,
        string currentUserId,
        CommentThreadLabels labels,
        CommentThreadPalette palette)
    {
        var pills = new NodeList(reactions.Count);
        for (int i = 0; i < reactions.Count; i++)
        {
            var r = reactions[i];
            if (r.UserIds.Count == 0)
            {
                continue;
            }
            bool mine = false;
            for (int u = 0; u < r.UserIds.Count; u++)
            {
                if (string.Equals(r.UserIds[u], currentUserId, StringComparison.Ordinal))
                {
                    mine = true;
                    break;
                }
            }

            string emoji = r.Emoji;
            var pill = new UIButton
            {
                Key = "rx-" + commentId + "-" + emoji,
                Class = "inline-flex h-7 items-center gap-1 rounded-pill border px-2 text-xs font-medium tabular-nums transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                OnClick = _ => ToggleReaction(commentId, emoji),
                Children =
                [
                    new Span { Class = "text-[13px] leading-none", Children = [new UIText(emoji)] },
                    new UIText(r.UserIds.Count.ToString(CultureInfo.InvariantCulture)),
                ],
            };
            pill.Attributes["type"] = "button";
            pill.Attributes["aria-pressed"] = mine ? "true" : "false";
            pill.Attributes["aria-label"] = labels.ReactionCount(emoji, r.UserIds.Count, mine);
            pill.Attributes["data-slot"] = "arc-comment-reaction";
            pill.Attributes["data-active"] = mine ? "true" : "false";
            pill.Attributes["style"] = mine
                ? FormattableString.Invariant(
                    $"background-color:{Oklch.ToCssHex(palette.ReactionActiveBackground)};border-color:{Oklch.ToCssHex(palette.ReactionActiveBorder)};color:{Oklch.ToCssHex(palette.ReactionActiveForeground)};")
                : FormattableString.Invariant(
                    $"background-color:{Oklch.ToCssHex(palette.ReactionBackground)};border-color:transparent;color:{Oklch.ToCssHex(palette.Secondary)};");
            pills.Add(pill);
        }

        var bar = new Div
        {
            Class = "inline-flex flex-wrap items-center gap-1",
            Children = pills,
        };
        bar.Attributes["data-slot"] = "arc-comment-reactions";
        return bar;
    }

    private Node RenderActionRow(string commentId, bool isMine, CommentThreadLabels labels)
    {
        var buttons = new NodeList(isMine ? 4 : 2);

        var reactBtn = new UIButton
        {
            Class = "inline-flex size-7 items-center justify-center rounded-pill text-muted hover:bg-surface-muted hover:text-foreground transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = _ => OpenReactionPicker(commentId),
            Children = [ArcParts.Glyph(ArcIcons.SmilePlus, "size-3.5 pointer-events-none")],
        };
        reactBtn.Attributes["type"] = "button";
        reactBtn.Attributes["aria-label"] = labels.AddReaction;
        reactBtn.Attributes["data-slot"] = "arc-comment-add-reaction";
        buttons.Add(reactBtn);

        var replyBtn = new UIButton
        {
            Class = "inline-flex h-7 items-center rounded-pill px-2 text-xs font-medium text-muted hover:bg-surface-muted hover:text-foreground transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = _ => ReplyTo(commentId),
            Children = [new UIText(labels.Reply)],
        };
        replyBtn.Attributes["type"] = "button";
        replyBtn.Attributes["data-slot"] = "arc-comment-reply";
        buttons.Add(replyBtn);

        if (isMine)
        {
            var editBtn = new UIButton
            {
                Class = "inline-flex h-7 items-center rounded-pill px-2 text-xs font-medium text-muted hover:bg-surface-muted hover:text-foreground transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                OnClick = _ => BeginEdit(commentId),
                Children = [new UIText(labels.Edit)],
            };
            editBtn.Attributes["type"] = "button";
            editBtn.Attributes["data-slot"] = "arc-comment-edit";
            buttons.Add(editBtn);

            var deleteBtn = new UIButton
            {
                Class = "inline-flex h-7 items-center rounded-pill px-2 text-xs font-medium text-muted hover:bg-surface-muted hover:text-danger transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                OnClick = _ => BeginConfirmDelete(commentId),
                Children = [new UIText(labels.Delete)],
            };
            deleteBtn.Attributes["type"] = "button";
            deleteBtn.Attributes["data-slot"] = "arc-comment-delete";
            buttons.Add(deleteBtn);
        }

        var row = new Div
        {
            Class = "inline-flex items-center gap-0.5",
            Children = buttons,
        };
        row.Attributes["data-slot"] = "arc-comment-actions";
        return row;
    }

    private Node RenderReactionPicker(
        string commentId,
        IReadOnlyList<CommentReaction> reactions,
        string currentUserId,
        CommentThreadLabels labels)
    {
        var choices = Reactions ?? s_defaultReactions;
        var items = new NodeList(choices.Count + 1);
        for (int i = 0; i < choices.Count; i++)
        {
            string emoji = choices[i];
            bool isOn = false;
            for (int r = 0; r < reactions.Count; r++)
            {
                if (string.Equals(reactions[r].Emoji, emoji, StringComparison.Ordinal))
                {
                    for (int u = 0; u < reactions[r].UserIds.Count; u++)
                    {
                        if (string.Equals(reactions[r].UserIds[u], currentUserId, StringComparison.Ordinal))
                        {
                            isOn = true;
                            break;
                        }
                    }
                    break;
                }
            }

            var btn = new UIButton
            {
                Key = "pick-" + commentId + "-" + emoji,
                Class = ArcParts.Cn(
                    "inline-flex size-7 items-center justify-center rounded-pill text-base leading-none transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    isOn ? "bg-accent-subtle" : "hover:bg-surface-muted"),
                OnClick = _ => ToggleReaction(commentId, emoji),
                Children = [new UIText(emoji)],
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["aria-pressed"] = isOn ? "true" : "false";
            btn.Attributes["aria-label"] = labels.ReactWith(emoji);
            btn.Attributes["data-slot"] = "arc-comment-picker-emoji";
            items.Add(btn);
        }

        var closeBtn = new UIButton
        {
            Class = "inline-flex size-7 items-center justify-center rounded-pill text-muted hover:bg-surface-muted hover:text-foreground transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = _ => CloseReactionPicker(commentId),
            Children = [ArcParts.Glyph(ArcIcons.X, "size-3.5 pointer-events-none")],
        };
        closeBtn.Attributes["type"] = "button";
        closeBtn.Attributes["aria-label"] = labels.CloseReactions;
        closeBtn.Attributes["data-slot"] = "arc-comment-picker-close";
        items.Add(closeBtn);

        var row = new Div
        {
            Class = "inline-flex items-center gap-0.5 rounded-pill border border-border bg-surface px-1 py-0.5 shadow-sm",
            Children = items,
        };
        row.Attributes["role"] = "group";
        row.Attributes["aria-label"] = labels.Reactions;
        row.Attributes["data-slot"] = "arc-comment-picker";
        return row;
    }

    private Node RenderDeleteConfirm(string commentId, CommentThreadLabels labels, CommentThreadPalette palette)
    {
        var cancelBtn = new UIButton
        {
            Class = "inline-flex h-7 items-center rounded-pill px-2 text-xs font-medium text-muted hover:bg-surface-muted hover:text-foreground transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = _ => CancelConfirmDelete(commentId),
            Children = [new UIText(labels.Cancel)],
        };
        cancelBtn.Attributes["type"] = "button";
        cancelBtn.Attributes["data-slot"] = "arc-comment-confirm-cancel";

        var confirmBtn = new UIButton
        {
            Class = "inline-flex h-7 items-center rounded-pill px-2.5 text-xs font-medium text-danger transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = _ => DeleteComment(commentId),
            Children = [new UIText(labels.Delete)],
        };
        confirmBtn.Attributes["type"] = "button";
        confirmBtn.Attributes["style"] = "background-color:" + Oklch.ToCssHex(palette.DangerHoverBackground) + ";";
        confirmBtn.Attributes["data-slot"] = "arc-comment-confirm-delete";

        var row = new Div
        {
            Class = "inline-flex items-center gap-1",
            Children =
            [
                new UIText(labels.DeleteConfirm) { Class = "text-xs text-foreground mr-1" },
                cancelBtn,
                confirmBtn,
            ],
        };
        row.Attributes["data-slot"] = "arc-comment-confirm";
        return row;
    }

    // ---- Internal state & mutation helpers ----

    private void SyncExternalProps()
    {
        if (!_collapsedInitialized)
        {
            _collapsedInitialized = true;
            if (InitialCollapsedIds is not null)
            {
                foreach (var cid in InitialCollapsedIds)
                {
                    _collapsed.Add(cid);
                }
            }
        }

        if (ThreadComments is not null)
        {
            if (!ReferenceEquals(ThreadComments, _lastRichProp))
            {
                _lastRichProp = ThreadComments;
                _currentTree = ThreadComments;
            }
        }
        else if (!ReferenceEquals(Comments, _lastLegacyProp))
        {
            _lastLegacyProp = Comments;
            _bridgedLegacy = CommentThreadTree.FromLegacyItems(Comments);
            _currentTree = _bridgedLegacy;
        }

        if (IsResolved != _lastResolvedProp)
        {
            _lastResolvedProp = IsResolved;
            _currentResolved = IsResolved;
        }
    }

    private IReadOnlyList<ThreadComment> ResolveCurrentTree()
    {
        if (_currentTree is { } currentTree)
        {
            return currentTree;
        }
        if (ThreadComments is not null)
        {
            return ThreadComments;
        }
        return _bridgedLegacy ?? CommentThreadTree.FromLegacyItems(Comments);
    }

    private static IReadOnlyList<ThreadComment> FilterResolved(IReadOnlyList<ThreadComment> list, bool showResolved)
    {
        if (showResolved || list.Count == 0)
        {
            return list;
        }

        List<ThreadComment>? filtered = null;
        for (int i = 0; i < list.Count; i++)
        {
            if (list[i].IsResolved)
            {
                if (filtered is null)
                {
                    filtered = new List<ThreadComment>(list.Count - 1);
                    for (int j = 0; j < i; j++)
                    {
                        filtered.Add(list[j]);
                    }
                }
            }
            else if (filtered is not null)
            {
                filtered.Add(list[i]);
            }
        }
        return filtered ?? list;
    }

    private void HandleComposerSubmit(string body)
    {
        var user = CurrentUser ?? s_defaultUser;
        var current = ResolveCurrentTree();
        var newComment = new ThreadComment
        {
            Id = CommentThreadTree.NewId(),
            Author = user,
            Body = body,
            CreatedAt = NowLabel,
            CreatedAtUtc = DateTimeOffset.UtcNow,
        };

        string? parentId = null;
        string? rawReplyTarget = _replyingToId.Peek();
        if (!string.IsNullOrEmpty(rawReplyTarget))
        {
            int maxDepth = Math.Max(1, MaxDepth);
            var path = CommentThreadTree.PathTo(current, rawReplyTarget!);
            if (path is { Count: > 0 })
            {
                int at = Math.Min(path.Count, maxDepth) - 1;
                parentId = path[at];
            }
        }

        IReadOnlyList<ThreadComment> next = parentId is null
            ? [.. current, newComment]
            : CommentThreadTree.Map(current, parentId, p => p with { Replies = [.. p.Replies, newComment] });

        if (parentId is not null)
        {
            _collapsed.Remove(parentId);
        }

        _replyingToId.Value = null;
        _replyingToName.Value = null;

        // Fire backward-compatible OnReply callback first, then rich OnCommentsChanged.
        OnReply?.Invoke(parentId ?? string.Empty, body);
        CommitTree(next, CommentThreadChange.Reply(newComment, parentId));
    }

    private void CommitTree(IReadOnlyList<ThreadComment> next, CommentThreadChange change)
    {
        _currentTree = next;
        _treeVersion.Value = _treeVersion.Peek() + 1;
        OnCommentsChanged?.Invoke(next, change);
    }

    private void SetResolvedInternal(bool resolved)
    {
        _editingId.Value = null;
        _confirmingId.Value = null;
        _pickerId.Value = null;
        _replyingToId.Value = null;
        _replyingToName.Value = null;
        _currentResolved = resolved;
        _resolvedVersion.Value = _resolvedVersion.Peek() + 1;
        OnResolvedChanged?.Invoke(resolved);
        StartFaceTransition();
    }

    // ---- Imperative zero-rebuild micro-motion ----

    private ArcMotionLevel EffectiveMotionLevel => MotionLevel ?? ArcThemeManager.MotionLevel;

    private void StartFaceTransition()
    {
        StopAnimation();
        var level = EffectiveMotionLevel;
        if (level == ArcMotionLevel.Off || !IsMounted || Root?.Clock is not { } clock)
        {
            ClearFaceStyleOverrides();
            return;
        }

        _animReduced = level == ArcMotionLevel.Reduced;
        _animDurationSec = _animReduced ? 0.14 : 0.24;
        _animStart = clock.Now;
        _animStep ??= TickFaceTransition;
        ApplyFaceTransition(0.0);
        _animTimer = clock.Schedule(s_frameStep, _animStep);
    }

    private void TickFaceTransition()
    {
        _animTimer = null;
        if (!IsMounted || Root?.Clock is not { } clock)
        {
            StopAnimation();
            return;
        }

        double elapsed = Math.Max(0.0, (clock.Now - _animStart).TotalSeconds);
        double t = _animDurationSec <= 0.0 ? 1.0 : Math.Clamp(elapsed / _animDurationSec, 0.0, 1.0);
        if (t >= 1.0)
        {
            StopAnimation();
            ClearFaceStyleOverrides();
            return;
        }

        ApplyFaceTransition(t);
        _animTimer = clock.Schedule(s_frameStep, _animStep!);
    }

    private void ApplyFaceTransition(double t)
    {
        if (_faceRef.Current is not { } el)
        {
            return;
        }

        // Cubic ease-out for crisp face crossfade/rise with ZERO DOM rebuilds.
        double eased = 1.0 - Math.Pow(1.0 - t, 3.0);
        double opacity = 0.25 + 0.75 * eased;
        el.SetStyleOverride("opacity", opacity.ToString("0.###", CultureInfo.InvariantCulture));
        if (!_animReduced)
        {
            double dy = (1.0 - eased) * 4.0;
            el.SetStyleOverride("transform", FormattableString.Invariant($"translateY({dy:0.##}px)"));
        }
    }

    private void ClearFaceStyleOverrides()
    {
        if (_faceRef.Current is { } el)
        {
            el.SetStyleOverride("opacity", null);
            el.SetStyleOverride("transform", null);
        }
    }

    private void StopAnimation()
    {
        _animTimer?.Dispose();
        _animTimer = null;
    }
}
