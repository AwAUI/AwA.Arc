---
title: "Comment thread"
summary: "Nested discussion feed with avatars, timestamps and inline reply composer."
---

<Demo name="Interactive review thread" />

## When to use

`CommentThread` attaches a structured discussion to a single object—a design frame, a document clause, a pull request, or a support ticket. Each comment carries nested replies along a hover-highlighted connector rail, supports emoji reactions, inline editing, delete-with-confirm/undo, `@mention` autocomplete, sorting/filtering, and resolves into a compact summary chip once a decision is reached.

- **Design review on a screen or component**: Designers and engineers discuss spacing, copy, or visual details; replies nest under the comment they answer, and resolving the thread records the agreement without losing context.
- **Feedback on a document clause or specification**: Reviewers comment inline on a specific section and `@mention` owners so action items stay visible right next to the text.
- **Triage discussion on a support ticket or incident**: Responders trace root cause, react with status emoji, and fold solved threads out of the way while keeping them reopenable.
- **Questions attached to an analytics metric**: Stakeholders ask why a metric shifted and analysts reply in place with deterministic author avatars and timestamps.

## When not to use

- **Real-time multi-turn chat between online participants**: use [Chat thread](/arc/chat-thread), which is built for live messaging streams rather than nested review threads.
- **Chronological activity events across many objects**, such as builds, deployments, or audit logs: use [Timeline](/arc/timeline).
- **A standalone text field with `@mention` autocomplete and no discussion tree**: use [Mention input](/arc/mention-input).
- **A single static note that receives no replies**: use [Textarea](/arc/textarea) instead of a full thread chrome.

## Usage

Install `AwAUI.Arc` and register Arc theme tokens and controls once during application startup:

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcExtrasControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc

<CommentThread Title="Hero headline & mobile typography"
               ThreadComments="@_comments"
               CurrentUser="@_me"
               People="@_people"
               Sort="CommentThreadSort.Oldest"
               ShowToolbar="true"
               ShowResolved="true"
               OnCommentsChanged="@HandleCommentsChanged"
               OnResolvedChanged="@HandleResolvedChanged" />
```

### Imperative C# usage

```csharp
var mina = new CommentAuthor("u-mina", "Mina Park", role: "Design");
var you = new CommentAuthor("u-you", "Alex Rivera", role: "Author");

var thread = new CommentThread
{
    Title = "Pricing table spacing",
    CurrentUser = you,
    People = [you, mina],
    ShowToolbar = true,
    ThreadComments =
    [
        new ThreadComment("c-1", mina, "Can we tighten the subhead tracking? @Alex Rivera", "2h")
        {
            Reactions = [new CommentReaction("👍", ["u-you"])],
            Replies =
            [
                new ThreadComment("c-1-1", you, "Updated to -0.02em on narrow viewports.", "1h"),
            ],
        },
    ],
    OnCommentsChanged = (nextTree, change) => PersistChange(change),
    OnResolvedChanged = resolved => SaveResolvedState(resolved),
};
```

## Examples

### Lazy on-demand subtrees & collapsed branches

Collapsed reply branches (via `InitialCollapsedIds`), unopened inline edit forms, emoji reaction pickers, and delete confirmation rows are never mounted until opened—keeping large multi-branch discussions lightweight with zero idle timers.

<Demo name="Lazy on-demand subtrees & collapsed branches" />

### Localization & compact legacy mode

Override `Labels` (`CommentThreadLabels`) to translate every visible word, accessible label, and count pluralizer, or pass legacy `CommentItem` records via `Comments` with `OnReply` for zero-migration compatibility.

<Demo name="Localization & compact legacy mode" />

## Anatomy and states

### Anatomy

1. **Header & toolbar**: Renders `Title`, participant/comment count, optional `ShowToolbar` controls (`Oldest` / `Newest` / `Top` sort pills and `Show resolved` filter), and the `Resolve` button. When `IsResolved` is `true`, the header morphs into a compact 22 px-radius Resolved chip with participant stack and `Reopen` button.
2. **Comment row**: Deterministic OKLCH initial avatars (or `Avatar` image URL), author name, optional `Role` badge, relative or pre-formatted timestamp (`CreatedAt` / `CreatedAtUtc`), and `"· edited"` marker when `IsEdited` is `true`.
3. **Mention-highlighted body**: Highlights `@Full Name` tokens matching known `People` in medium accent-styled weight.
4. **Retained `DrawingSurface` connector rails**: Hovering or clicking a vertical reply rail highlights the branch and collapses or expands its nested subtree.
5. **On-demand inline actions**: Reply, reaction picker toggle, and (when `Author.Id == CurrentUser.Id`) Edit and Delete with an optional inline Undo banner (`EnableUndoDelete`).
6. **Bottom composer**: Grows with input, offers `@mention` autocomplete matching word prefixes, and targets either top-level comments or the active `ReplyingToId` branch.

### Persistence and imperative control

- Every mutation builds a new immutable `IReadOnlyList<ThreadComment>` tree and invokes `OnCommentsChanged(nextTree, change)` with a discrete `CommentThreadChange` (`Reply`, `Edit`, `Delete`, `React`, or `Resolve`) so you can persist individual operations without diffing trees.
- Use `OnReady` to capture the component instance for imperative control: `Resolve()`, `Reopen()`, `ReplyTo(id)`, `CancelReply()`, `BeginEdit(id)`, `SaveEdit(id, body)`, `DeleteComment(id)`, `UndoDelete()`, and `ToggleReaction(id, emoji)`.
- Inspect `SubtreeStats`, `BuildCount`, `HasActiveAnimationTimer`, `EffectiveComments`, `IsThreadResolved`, `ReplyingToId`, and `ActiveSort` for diagnostics or testing.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

### Best practices

- Set `CurrentUser` before rendering so Edit and Delete controls appear only on comments authored by the active user—and still enforce ownership checks on your server.
- Give every `ThreadComment` a stable `Id` so expansion state, connector rails, and inline editors stay anchored across updates.
- When deleting a parent comment that has replies, keep it as a placeholder (`IsDeleted = true`) rather than pruning the subtree—`DeleteComment` handles this automatically.
- Set `IsNarrow` (or place the thread in a `<420 px` container) so reply indentation tightens to 12 px and the composer drops redundant avatar chrome.

## Motion

- Face transitions (such as resolving or reopening the thread) run on AwAUI's `UIClock` with imperative style overrides—producing zero per-frame DOM rebuilds and zero idle timers when at rest.
- Honors `ArcThemeManager.MotionLevel` and per-instance `MotionLevel`: **Full** plays smooth crossfade/rise motion (240 ms), **Reduced** falls back to short crossfades (140 ms) without vertical translation, and **Off** snaps immediately.

## Accessibility and keyboard

- **Semantic roles**: `article`, `group`, and `region`.
- **ARIA attributes**: `aria-expanded` on collapsible reply toggles, `aria-hidden` on decorative glyphs/rails, `aria-label` on the thread region and icon-only buttons, and `aria-pressed` on reaction chips and toolbar filter pills.
- **Deleted comments**: Announce a quiet `"Deleted comment"` placeholder (`Labels.DeletedComment`) while keeping nested replies navigable.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus across header controls, comment action buttons, reaction chips, reply branch toggles, and the bottom composer. |
| `@` (in composer) | Opens the `@mention` autocomplete suggestion list filtered by name prefix. |
| `ArrowUp` / `ArrowDown` (mentions) | Moves through suggested `People` in the mention list. |
| `Enter` or `Tab` (mentions) | Inserts the highlighted `@Full Name` mention into the composer. |
| `Enter` / `Space` | Activates focused reply, edit, delete, reaction, or branch-collapse buttons. |
| `Escape` | Closes mention suggestions first, then cancels active inline edit, reply target, delete confirmation, or reaction picker. |

## API reference

Public properties and callbacks on `CommentThread`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `CurrentUser` | `CommentAuthor` | `You` | The signed-in user; their own comments show Edit and Delete actions. |
| `EnableUndoDelete` | `bool` | `true` | Whether to show a quiet inline Undo banner after deleting a comment. |
| `IsNarrow` | `bool` | `false` | Optional narrow layout override (<420px: 12px reply indent, compact composer). |
| `IsResolved` | `bool` | `false` | Folds the thread into a compact 22px-radius Resolved chip with participant stack and Reopen button. |
| `Labels` | `CommentThreadLabels` | `Default` | Custom localized labels and plural formatters for every visible string and `aria-label`. |
| `MaxDepth` | `int` | `2` | Maximum nesting depth; deeper replies attach to the deepest allowed ancestor. |
| `MotionLevel` | `ArcMotionLevel?` | `Theme default` | Per-instance motion compliance override (`Full`, `Reduced`, or `Off`). |
| `NowLabel` | `string` | `"Just now"` | Timestamp label for newly created comments. |
| `Placeholder` | `string` | `"Reply, or @mention someone"` | Placeholder text for the bottom composer. |
| `ShowComposer` | `bool` | `true` | Whether to render the bottom composer. |
| `ShowHeader` | `bool?` | `null` | Whether to render the thread header (title, count, Resolve). Defaults to `true` when `Title`, `ThreadComments`, or `ShowToolbar` is set. |
| `ShowResolved` | `bool` | `true` | Includes or hides individually resolved comments. |
| `ShowToolbar` | `bool` | `false` | Displays Sort pills and Show Resolved filter toggle in the header. |
| `Sort` | `CommentThreadSort` | `Oldest` | Top-level sort order: `Oldest`, `Newest`, or `Top` (reactions + replies). |
| `Title` | `string?` | `null` | Optional discussion title displayed in the header and resolved chip. |
| `Comments` | `IReadOnlyList<CommentItem>` | `Empty` | Backward-compatible legacy comment items with recursive `Replies` lists. |
| `InitialCollapsedIds` | `IReadOnlyCollection<string>?` | `null` | Comment ids whose reply subtrees start lazily collapsed (unmounted until expanded). |
| `People` | `IReadOnlyList<CommentAuthor>?` | `null` | Mentionable people for `@autocomplete` (defaults to thread participants plus `CurrentUser`). |
| `Reactions` | `IReadOnlyList<string>` | `6 items` | Emoji offered by the inline reaction picker. |
| `ThreadComments` | `IReadOnlyList<ThreadComment>?` | `null` | Rich immutable comment tree with authors, roles, reactions, edited/deleted/resolved flags, and nested replies. |
| `OnCommentsChanged` | `Action<IReadOnlyList<ThreadComment>, CommentThreadChange>?` | `null` | Raised after every mutation with the new immutable tree and discrete change record. |
| `OnReady` | `Action<CommentThread>?` | `null` | Invoked once on mount with this component instance (for imperative control or testing). |
| `OnReply` | `Action<string, string>?` | `null` | Backward-compatible callback invoked with `(parentId, body)` on submit. |
| `OnResolvedChanged` | `Action<bool>?` | `null` | Raised when the thread is resolved or reopened. |
| `OnSortChanged` | `Action<CommentThreadSort>?` | `null` | Raised when the active sort order changes. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveSort` | `CommentThreadSort` | `Oldest` | Read-only active sort mode exposed by the component. |
| `BuildCount` | `int` | `0` | Read-only count of `Build()` invocations for diagnostics. |
| `EffectiveComments` | `IReadOnlyList<ThreadComment>` | `[]` | Read-only effective comment tree currently rendered. |
| `HasActiveAnimationTimer` | `bool` | `false` | Read-only flag indicating whether an imperative micro-motion timer is actively ticking. |
| `IsThreadResolved` | `bool` | `false` | Read-only effective resolved state of the thread. |
| `ReplyingToId` | `string?` | `null` | Read-only comment id the composer is currently replying to, or `null`. |
| `SubtreeStats` | `CommentThreadSubtreeStats` | `default` | Read-only snapshot of mounted vs. lazy-collapsed subtrees from the most recent build. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and micro-motion transitions. |
| `Reduced` | `1` | Reduced motion: quick crossfades without spatial translation. |
| `Off` | `2` | Immediate state transitions with all animation disabled. |

### `CommentAuthor` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable author identifier used to match `CurrentUser` ownership and reaction user lists. |
| `Name` | `string` | `—` | Display name (e.g. `"Mina Park"`). Mentions are written `"@Mina Park"`. |
| `Avatar` | `string?` | `null` | Optional square portrait URL; deterministic OKLCH initials are rendered when `null`. |
| `Role` | `string?` | `null` | Optional role badge shown next to the author name (e.g. `"Design"`, `"Maintainer"`). |

### `CommentItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable comment identifier. |
| `Author` | `string` | `—` | Display name of the comment author. |
| `Timestamp` | `string` | `—` | Pre-formatted display timestamp string (e.g. `"2h"`). |
| `Body` | `string` | `—` | Plain text body; `"@Full Name"` mentions of known people are highlighted. |
| `Replies` | `IReadOnlyList<CommentItem>?` | `null` | Nested child replies, oldest first. |
| `AuthorId` | `string?` | `null` | Optional stable author id (defaults to `Author` when omitted). |
| `AuthorRole` | `string?` | `null` | Optional role badge displayed next to the author name. |
| `Avatar` | `string?` | `null` | Optional square portrait URL; deterministic OKLCH initials are rendered when `null`. |
| `CreatedAtUtc` | `DateTimeOffset?` | `null` | Optional UTC creation timestamp for relative time formatting and chronological sorting. |
| `IsEdited` | `bool` | `false` | Shows `"· edited"` after the timestamp when `true`. |
| `IsDeleted` | `bool` | `false` | Renders a quiet deleted placeholder while preserving child replies. |
| `IsResolved` | `bool` | `false` | Marks this comment or sub-thread as resolved for `ShowResolved` filtering. |
| `Reactions` | `IReadOnlyList<CommentReaction>?` | `null` | Optional emoji reactions attached to this comment. |

### `CommentReaction` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Emoji` | `string` | `—` | The reaction emoji character or sequence (e.g. `"👍"`). |
| `UserIds` | `IReadOnlyList<string>` | `—` | Identifiers of the users who toggled this reaction. |

### `CommentThreadChange` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Kind` | `CommentThreadChangeKind` | `—` | Mutation type (`Reply`, `Edit`, `Delete`, `React`, or `Resolve`). |
| `Id` | `string` | `—` | Identifier of the created or modified comment. |
| `Comment` | `ThreadComment?` | `null` | Newly created `ThreadComment` for `Reply` changes. |
| `ParentId` | `string?` | `null` | Target parent comment id for replies (`null` for top-level comments). |
| `Body` | `string?` | `null` | Updated body text for `Edit` changes. |
| `Emoji` | `string?` | `null` | Toggled reaction emoji for `React` changes. |
| `Added` | `bool` | `false` | `true` when a reaction was added; `false` when removed. |
| `IsResolved` | `bool` | `false` | Updated resolved flag for `Resolve` changes. |

### `CommentThreadChangeKind` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Reply` | `0` | A new top-level comment or nested reply was submitted. |
| `Edit` | `1` | An existing comment's body was edited. |
| `Delete` | `2` | A comment was deleted (removed or turned into a deleted placeholder). |
| `React` | `3` | An emoji reaction was added or removed on a comment. |
| `Resolve` | `4` | A comment or the entire thread resolved state changed. |

### `CommentThreadLabels` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Thread` | `string` | `"Comment thread"` | Accessible region label for the thread container. |
| `CommentCount` | `Func<int, string>` | `"{n} comments"` | Pluralized formatter for total comment count in the header. |
| `PeopleCount` | `Func<int, string>` | `"{n} people"` | Pluralized formatter for participant count on the resolved chip. |
| `Resolve` | `string` | `"Resolve"` | Label for the header Resolve button. |
| `Resolved` | `string` | `"Resolved"` | Label displayed on the resolved chip. |
| `Reopen` | `string` | `"Reopen"` | Label for the Reopen button on the resolved chip. |
| `Empty` | `string` | `"No comments yet..."` | Message shown when the thread has zero visible comments. |
| `Reply` | `string` | `"Reply"` | Action label for replying to a comment. |
| `Edit` | `string` | `"Edit"` | Action label for editing one's own comment. |
| `Delete` | `string` | `"Delete"` | Action label for deleting one's own comment. |
| `Cancel` | `string` | `"Cancel"` | Cancel button label in inline edit, reply, and delete prompts. |
| `Send` | `string` | `"Send"` | Accessible and tooltip label for the composer submit button. |
| `Save` | `string` | `"Save"` | Submit label when saving an inline comment edit. |
| `EditComment` | `string` | `"Edit comment"` | Accessible label for the inline edit textarea. |
| `Edited` | `string` | `"edited"` | Suffix badge rendered next to the timestamp of edited comments. |
| `DeleteConfirm` | `string` | `"Delete this comment?"` | Confirmation prompt text shown inline before deleting a comment. |
| `DeletedText` | `string` | `"This comment was deleted"` | Visible placeholder body for deleted comments that retain replies. |
| `DeletedComment` | `string` | `"Deleted comment"` | Accessible name announced for deleted comment placeholders. |
| `Undo` | `string` | `"Undo"` | Button label on the post-delete undo banner. |
| `DeletedBanner` | `string` | `"Comment deleted"` | Status text shown on the inline undo banner after deletion. |

### `CommentThreadSort` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Oldest` | `0` | Chronological order (oldest top-level comments first, default). |
| `Newest` | `1` | Reverse chronological order (newest top-level comments first). |
| `Top` | `2` | Ranked by engagement (total reactions plus reply count, highest first). |

### `CommentThreadSubtreeStats` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `MountedComments` | `int` | `0` | Number of comment nodes currently mounted in the visual tree. |
| `CollapsedSubtrees` | `int` | `0` | Number of collapsed reply subtrees currently unmounted. |
| `MountedEditors` | `int` | `0` | Number of inline edit forms currently mounted (`0` or `1`). |
| `MountedPickers` | `int` | `0` | Number of inline emoji reaction pickers currently mounted (`0` or `1`). |
| `MountedConfirms` | `int` | `0` | Number of inline delete confirmation prompts currently mounted (`0` or `1`). |
| `MountedReactionBars` | `int` | `0` | Number of comment reaction bars rendered with active reactions. |
| `MountedRails` | `int` | `0` | Number of retained `DrawingSurface` connector rails currently mounted. |

### `ThreadComment` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable unique comment identifier. |
| `Author` | `CommentAuthor` | `—` | Author metadata including id, display name, optional avatar URL, and role. |
| `Body` | `string` | `—` | Plain text body; `"@Full Name"` mentions of known people are highlighted. |
| `CreatedAt` | `string` | `""` | Display label such as `"2h"` or `"Sep 18"`. Formatted relatively from `CreatedAtUtc` when empty. |
| `CreatedAtUtc` | `DateTimeOffset?` | `null` | Optional UTC creation timestamp for relative time formatting and chronological sorting. |
| `IsEdited` | `bool` | `false` | Shows `"· edited"` after the timestamp when `true`. |
| `IsDeleted` | `bool` | `false` | Renders a quiet deleted placeholder while preserving child replies. |
| `IsResolved` | `bool` | `false` | Marks this comment or sub-thread as resolved for `ShowResolved` filtering. |
| `Reactions` | `IReadOnlyList<CommentReaction>` | `[]` | Emoji reactions attached to this comment. |
| `Replies` | `IReadOnlyList<ThreadComment>` | `[]` | Nested child replies, oldest first. |

## Related

- [Timeline](/arc/timeline): Vertical chronological feed with tone-colored milestones, rail lines and timestamps.
- [Notification center](/arc/activity-notification-center): Persistent inbox-style notification center with category tabs, unread badge, popover bell mode, pagination and batch read actions.
- [Chat thread](/arc/chat-thread): Live conversational message stream with typing and streaming updates.
- [Mention input](/arc/mention-input): Standalone input control with `@mention` autocomplete suggestions.

## Source

- `src/AwA.Arc.Extras/Activity/CommentThread.cs`
- NuGet package: `AwAUI.Arc`
