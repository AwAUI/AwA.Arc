---
title: "Comment thread"
summary: "Nested discussion feed with avatars, timestamps and inline reply composer."
---

<Demo name="Interactive review thread" />

## When to use

`CommentThread` — Nested discussion feed with avatars, timestamps and inline reply composer.

- Use when you need nested discussion feed with avatars, timestamps and inline reply composer.
- **Audit logs and incident feeds**: trace chronological events, status changes, and timestamps along a clean visual rail.
- **Threaded collaboration**: host review comments, inline replies, and mentions beside documents or issues.
- **Persistent notification inboxes**: organize alerts by category and unread state with batch read actions.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc` and make sure Arc theme tokens and controls are registered once during application startup:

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
<CommentThread Title="Hero headline & mobile typography"
               ThreadComments="@_comments"
               CurrentUser="@_me"
               ShowToolbar="true" />
```

## Examples

### Lazy on-demand subtrees & collapsed branches

Collapsed reply branches, unopened inline editors, reaction pickers, and delete confirmations are never mounted until opened — keeping large multi-branch discussions lightweight with zero idle timers.

<Demo name="Lazy on-demand subtrees & collapsed branches" />

### Localization & compact legacy mode

Override CommentThreadLabels to translate every visible word and plural rule, or pass legacy CommentItem records with OnReply for zero-migration compatibility.

<Demo name="Localization & compact legacy mode" />

## Anatomy and states

`CommentThread` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- 1:1 Arc threaded discussion component with deterministic OKLCH avatars, author role badges, relative timestamps, mention-highlighted bodies, hover-highlighted retained DrawingSurface connector rails, toggleable emoji reactions & inline reaction picker, inline edit & delete-with-confirm/undo, Sort (Oldest / Newest / Top) & Show Resolved filtering, thread Resolve / Reopen chip morph, and `c5af74c8` lazy on-demand subtrees.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- **Semantic roles**: `article`, `group`, `region`.
- **ARIA attributes**: `aria-expanded`, `aria-hidden`, `aria-label`, `aria-pressed`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Responsive**: 1:1 Arc threaded discussion component with deterministic OKLCH avatars, author role badges, relative timestamps, mention-highlighted bodies, hover-highlighted retained DrawingSurface connector rails, toggleable emoji reactions & inline reaction picker, inline edit & delete-with-confirm/undo, Sort (Oldest / Newest / Top) & Show Resolved filtering, thread Resolve / Reopen chip morph, and `c5af74c8` lazy on-demand subtrees.

## API reference

Public properties and callbacks on `CommentThread`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `CurrentUser` | `CommentAuthor` | `You` | The signed-in user; their own comments show Edit and Delete actions. |
| `EnableUndoDelete` | `bool` | `true` | Whether to show a quiet inline Undo banner after deleting a comment (default true). |
| `IsNarrow` | `bool` | `false` | Optional narrow layout override (<420px: 12px reply indent, compact composer). |
| `IsResolved` | `bool` | `false` | Folds the thread into a compact 22px-radius Resolved chip with participant stack and Reopen button. |
| `Labels` | `CommentThreadLabels` | `Default` | Custom localized labels and plural formatters for every visible string and aria-label. |
| `MaxDepth` | `int` | `2` | Maximum nesting depth; deeper replies attach to the deepest allowed ancestor. |
| `MotionLevel` | `ArcMotionLevel?` | `Theme default` | Per-instance motion compliance override (Full, Reduced, or Off). |
| `NowLabel` | `string` | `"Just now"` | Timestamp label for newly created comments (default "Just now"). |
| `Placeholder` | `string` | `"Reply, or @mention someone"` | Placeholder text for the bottom composer. |
| `ShowComposer` | `bool` | `true` | Whether to render the bottom composer (default true). |
| `ShowHeader` | `bool?` | `null` | Whether to render the thread header (title, count, Resolve). Defaults to true when Title, ThreadComments, or ShowToolbar is set. |
| `ShowResolved` | `bool` | `true` | Includes or hides individually resolved comments. |
| `ShowToolbar` | `bool` | `false` | Displays Sort pills and Show Resolved filter toggle in the header. |
| `Sort` | `CommentThreadSort` | `Oldest` | Top-level sort order: Oldest, Newest, or Top (reactions + replies). |
| `Title` | `string?` | `null` | Optional discussion title displayed in the header and resolved chip. |
| `Comments` | `IReadOnlyList<CommentItem>` | `Empty` | Backward-compatible legacy comment items with recursive Replies lists. |
| `InitialCollapsedIds` | `IReadOnlyCollection<string>?` | `null` | Comment ids whose reply subtrees start lazily collapsed (unmounted until expanded). |
| `People` | `IReadOnlyList<CommentAuthor>?` | `null` | Mentionable people for @autocomplete (defaults to thread participants plus CurrentUser). |
| `Reactions` | `IReadOnlyList<string>` | `6 items` | Emoji offered by the inline reaction picker. |
| `ThreadComments` | `IReadOnlyList<ThreadComment>?` | `null` | Rich immutable comment tree with authors, roles, reactions, edited/deleted/resolved flags, and nested replies. |
| `OnCommentsChanged` | `Action<IReadOnlyList<ThreadComment>, CommentThreadChange>?` | `null` | Raised after every mutation with the new immutable tree and discrete change record. |
| `OnReady` | `Action<CommentThread>?` | `null` | Invoked once on mount with this component instance (for imperative control or testing). |
| `OnReply` | `Action<string, string>?` | `null` | Backward-compatible callback invoked with (parentId, body) on submit. |
| `OnResolvedChanged` | `Action<bool>?` | `null` | Raised when the thread is resolved or reopened. |
| `OnSortChanged` | `Action<CommentThreadSort>?` | `null` | Raised when the active sort order changes. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveSort` | `CommentThreadSort` | `not extracted` | Read-only active sort state exposed by the component. |
| `BuildCount` | `int` | `not extracted` | Read-only build count state exposed by the component. |
| `EffectiveComments` | `IReadOnlyList<ThreadComment>` | `not extracted` | Read-only effective comments state exposed by the component. |
| `HasActiveAnimationTimer` | `bool` | `not extracted` | Read-only has active animation timer state exposed by the component. |
| `IsThreadResolved` | `bool` | `not extracted` | Read-only is thread resolved state exposed by the component. |
| `ReplyingToId` | `string?` | `not extracted` | Read-only replying to id state exposed by the component. |
| `SubtreeStats` | `CommentThreadSubtreeStats` | `not extracted` | Read-only subtree stats state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `CommentAuthor` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable id. |
| `Name` | `string` | `—` | Display name ("Mina Park"). Mentions are written "@Mina Park". |
| `Avatar` | `string?` | `—` | Optional square portrait URL; deterministic OKLCH initials are rendered when null. |
| `Role` | `string?` | `—` | Optional role badge shown next to the author name. |

### `CommentItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable id. |
| `Author` | `string` | `—` | Who wrote it. |
| `Timestamp` | `string` | `—` | Text data supplied by the consuming application. |
| `Body` | `string` | `—` | Plain text. "@Full Name" mentions of known people are highlighted. |
| `Replies` | `IReadOnlyList<CommentItem>?` | `—` | Replies, oldest first. |
| `AuthorId` | `string?` | `—` | Optional stable author id (defaults to Author when omitted). |
| `AuthorRole` | `string?` | `—` | Optional role badge displayed next to the author name (e.g. "Author", "Maintainer"). |
| `Avatar` | `string?` | `—` | Optional square portrait URL; deterministic OKLCH initials are rendered when null. |
| `CreatedAtUtc` | `DateTimeOffset?` | `—` | Optional UTC creation timestamp for relative time formatting and chronological sorting. |
| `IsEdited` | `bool` | `—` | Shows "· edited" after the timestamp when true. |
| `IsDeleted` | `bool` | `—` | Renders a quiet deleted placeholder while preserving child replies. |
| `IsResolved` | `bool` | `—` | Marks this comment/sub-thread as resolved for Show/Hide Resolved filtering. |
| `Reactions` | `IReadOnlyList<CommentReaction>?` | `—` | Optional emoji reactions attached to this comment. |

### `CommentReaction` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Emoji` | `string` | `—` | The emoji ("👍"). |
| `UserIds` | `IReadOnlyList<string>` | `—` | Ids of the people who reacted. |

### `CommentThreadChange` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Kind` | `CommentThreadChangeKind` | `—` | Structured data supplied by the consuming application. |
| `Id` | `string` | `—` | Stable id. |
| `Comment` | `ThreadComment?` | `—` | Structured data supplied by the consuming application. |
| `ParentId` | `string?` | `—` | Text data supplied by the consuming application. |
| `Body` | `string?` | `—` | Plain text. "@Full Name" mentions of known people are highlighted. |
| `Emoji` | `string?` | `—` | The emoji ("👍"). |
| `Added` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `IsResolved` | `bool` | `—` | Marks this comment/sub-thread as resolved for Show/Hide Resolved filtering. |

### `CommentThreadChangeKind` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Reply` | `0` | A new comment or reply. |
| `Edit` | `1` | A comment's body was edited. |
| `Delete` | `2` | A comment was deleted. |
| `React` | `3` | A reaction was toggled. |
| `Resolve` | `4` | A comment or thread resolved state changed. |

### `CommentThreadLabels` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Thread` | `string` | `—` | Text data supplied by the consuming application. |
| `CommentCount` | `Func<int, string>` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `PeopleCount` | `Func<int, string>` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Resolve` | `string` | `—` | A comment or thread resolved state changed. |
| `Resolved` | `string` | `—` | Text data supplied by the consuming application. |
| `Reopen` | `string` | `—` | Text data supplied by the consuming application. |
| `Empty` | `string` | `—` | Text data supplied by the consuming application. |
| `Reply` | `string` | `—` | A new comment or reply. |
| `Edit` | `string` | `—` | A comment's body was edited. |
| `Delete` | `string` | `—` | A comment was deleted. |
| `Cancel` | `string` | `—` | Text data supplied by the consuming application. |
| `Send` | `string` | `—` | Text data supplied by the consuming application. |
| `Save` | `string` | `—` | Text data supplied by the consuming application. |
| `EditComment` | `string` | `—` | Text data supplied by the consuming application. |
| `Edited` | `string` | `—` | Text data supplied by the consuming application. |
| `DeleteConfirm` | `string` | `—` | Text data supplied by the consuming application. |
| `DeletedText` | `string` | `—` | Text data supplied by the consuming application. |
| `DeletedComment` | `string` | `—` | Text data supplied by the consuming application. |
| `Undo` | `string` | `—` | Text data supplied by the consuming application. |
| `DeletedBanner` | `string` | `—` | Text data supplied by the consuming application. |

### `CommentThreadSort` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Oldest` | `0` | Chronological order (oldest first, default). |
| `Newest` | `1` | Reverse chronological order (newest first). |
| `Top` | `2` | Ranked by engagement (total reactions + reply count, highest first). |

### `CommentThreadSubtreeStats` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `MountedComments` | `int` | `—` | Numeric value supplied by the consuming application. |
| `CollapsedSubtrees` | `int` | `—` | Numeric value supplied by the consuming application. |
| `MountedEditors` | `int` | `—` | Numeric value supplied by the consuming application. |
| `MountedPickers` | `int` | `—` | Numeric value supplied by the consuming application. |
| `MountedConfirms` | `int` | `—` | Numeric value supplied by the consuming application. |
| `MountedReactionBars` | `int` | `—` | Numeric value supplied by the consuming application. |
| `MountedRails` | `int` | `—` | Numeric value supplied by the consuming application. |

### `ThreadComment` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable id. |
| `Author` | `CommentAuthor` | `—` | Who wrote it. |
| `Body` | `string` | `—` | Plain text. "@Full Name" mentions of known people are highlighted. |
| `CreatedAt` | `string` | `—` | Display label such as "2h" or "Sep 18". When empty and CreatedAtUtc is set, formatted relatively. |
| `CreatedAtUtc` | `DateTimeOffset?` | `—` | Optional UTC creation timestamp for relative time formatting and chronological sorting. |
| `IsEdited` | `bool` | `—` | Shows "· edited" after the timestamp when true. |
| `IsDeleted` | `bool` | `—` | Renders a quiet deleted placeholder while preserving child replies. |
| `IsResolved` | `bool` | `—` | Marks this comment/sub-thread as resolved for Show/Hide Resolved filtering. |
| `Reactions` | `IReadOnlyList<CommentReaction>` | `—` | Optional emoji reactions attached to this comment. |
| `Replies` | `IReadOnlyList<ThreadComment>` | `—` | Replies, oldest first. |

## Related

- [Timeline](/arc/timeline): Vertical chronological feed with tone-colored milestones, rail lines and timestamps.
- [Notification center](/arc/activity-notification-center): Persistent inbox-style notification center with category tabs, unread badge, popover bell mode, pagination and batch read actions.

## Source

- `src/AwA.Arc.Extras/Activity/CommentThread.cs`
- NuGet package: `AwAUI.Arc`
