---
title: "Feedback board"
summary: "A public board of feature requests: filter by status, sort by top, newest or trending, vote with a rolling count, open a request to discuss it in a comment thread, and suggest new ones."
---

<Demo name="Feedback board" />

## When to use

`FeedbackBoard` brings roadmap triage, community voting, inline proposal submission, and contextual discussion together in a master-detail workspace. Users can filter requests by roadmap stage, re-sort by votes, recency, or trend score, toggle upvotes with an animated digit counter, inspect details alongside a live `CommentThread`, and submit new feature ideas directly on the board.

- **Public product feedback portals**: Let customers see what is `Planned`, `In Progress`, or `Shipped`, upvote existing requests, and post follow-up comments.
- **Internal roadmap prioritization**: Give engineering and product teams one surface to rank incoming proposals by `Top voted`, `Trending`, or `Newest` and record scoping notes inline.
- **Lightweight idea intake**: Open the collapsible `"Suggest feature"` drawer at the top of the board to append a new proposal directly into the `Planned` list with an automatic author upvote.

## When not to use

- **Compact multi-option voting polls**: Use [Feature voting](/arc/feature-voting) when you only need a lightweight poll without detail panes or nested comments.
- **Standalone threaded discussions**: Use [Comment thread](/arc/comment-thread) when embedding replies directly beneath an existing article, task, or pull request.
- **Private one-to-one customer support**: Use [Support conversation](/arc/support-conversation) or [Help center](/arc/help-center) for private troubleshooting and knowledge-base lookup.

## Usage

Install `AwAUI.Arc.Blocks.App` and register Arc theme tokens and app blocks once during application startup:

```bash
dotnet add package AwAUI.Arc.Blocks.App
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksAppControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc.Blocks

<FeedbackBoard Class="max-w-6xl" />
```

### Programmatic C# usage

```csharp
using AwA.Arc.Blocks;

var board = new FeedbackBoard
{
    Class = "max-w-6xl",
};
```

## Anatomy and states

### Header, proposal drawer, filter/sort bar, and master-detail split

1. **Header bar**: Uses `BlockParts.HeaderBar` with `ArcIcons.Lightbulb`, displaying `"Feature requests"`, `"Vote on roadmap priorities or propose an improvement"`, and a `"Suggest feature"` / `"Close"` `Button` (`ArcIcons.Plus` / `ArcIcons.X`).
2. **Collapsible proposal form**: Opening `"Suggest feature"` reveals labeled `Input` fields for `"Feature title"` (`OnSubmit` triggers submission; empty submission marks the field `Invalid` and displays `"Enter a feature title before submitting."` until edited) and `"Details"`, plus a `"Submit proposal"` primary `Button`. Submitting a non-empty title prepends a new `FeedbackItem` (`Status = "Planned"`, `Author = "You"`, `Votes = 1`, `TrendScore = 99`), automatically selects and upvotes it, and collapses the form.
3. **Status filter & sort toolbar**:
   - **Status pills**: `BlockParts.PillButton` tabs for `"All"`, `"Planned"`, `"In Progress"`, and `"Shipped"` with live item counts.
   - **Sort selector**: An AwA.Arc `Select` (`ControlSize.Small`, `w-36`) offering `"Top voted"` (`top`), `"Trending"` (`trending`), and `"Newest"` (`newest`), breaking ties deterministically by `Id`.
4. **Master-detail grid (`grid-cols-1 lg:grid-cols-5`)**:
   - **Request list (`lg:col-span-3`)**: Each row renders a stateful upvote button (`ArcIcons.ChevronUp` + `AnimatedCounter`), request title, status `Badge` (`Shipped` -> `Success`, `In Progress` -> `Secondary`, `Planned` -> `Default`), description, and `"By {Author} · {count} comment(s)"`. Clicking the upvote button calls `e.StopPropagation()` so voting does not alter row selection.
   - **Detail & discussion panel (`lg:col-span-2`)**: Shows the selected request's status `Badge` (`ShowDot = true`), total vote count (`tabular-nums`), title, description, and an interactive AwA.Arc `CommentThread` (`Key = "ct-" + selected.Id`)—rendered even when a request has zero existing comments—where `OnReply` appends new `CommentItem` entries in place. If a filter leaves no matching requests, a dashed placeholder (`"Select a request to view discussion."`) is shown instead.

### Composition and shell properties

`FeedbackBoard` is wrapped in `BlockParts.Shell` (`data-slot="arc-block-feedback-board"`): `Class` merges Tailwind/Arc utility classes onto the root container, and `Rest` forwards unmatched attributes via `[CaptureUnmatchedAttributes]`.

### Design tokens

Tokens referenced by this block and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-focus-ring`, `--arc-foreground`, `--arc-scrim`, `--arc-success`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`, `--arc-text-muted`, `--arc-text-secondary`

## Motion

- Request cards use `.arc-app-row` (`140ms var(--ease-arc-standard)`) for background and border color transitions on hover and active selection.
- Vote counts animate through `AnimatedCounter`, rolling digits smoothly when toggling an upvote.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays row transitions and `AnimatedCounter` digit motion; **Reduced** simplifies `.arc-app-row` to a `120ms` opacity fade; **Off** updates counts and row highlights immediately.

## Accessibility and keyboard

- Status filter chips use `type="button"` and `aria-pressed` (`"true"` / `"false"`), and upvote triggers use `type="button"`, `aria-pressed`, and a dynamic `aria-label` (`"Upvote {Title}"` or `"Remove vote for {Title}"`) with clear focus rings.
- Status states (`Planned`, `In Progress`, `Shipped`) are always rendered as text labels inside `Badge` elements rather than communicated by color alone.
- The `Select` sort control, `Input` fields in the suggestion form, and the embedded `CommentThread` reply box remain keyboard-reachable in natural DOM tab order.

## API reference

Public properties on `FeedbackBoard`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `FeedbackBoard.FeedbackItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique identifier used for selection, voting state, and element keying. |
| `Title` | `string` | `—` | Concise feature request headline shown in both the list row and detail pane. |
| `Description` | `string` | `—` | Summary explaining the customer problem or requested capability. |
| `Status` | `string` | `—` | Roadmap stage label (`"Planned"`, `"In Progress"`, or `"Shipped"`). |
| `Author` | `string` | `—` | Display name of the person who submitted the request. |
| `Votes` | `int` | `—` | Current upvote total rendered inside `AnimatedCounter` and the detail summary. |
| `DaysAgo` | `int` | `—` | Age in days used when sorting requests by `"Newest"`. |
| `TrendScore` | `int` | `—` | Momentum score used when sorting requests by `"Trending"`. |
| `Comments` | `List<CommentItem>` | `—` | Discussion thread entries passed directly to AwA.Arc `CommentThread`. |

## Related

- [Feature voting](/arc/feature-voting): Compact multi-option voting card when you do not need comments or status filters.
- [Comment thread](/arc/comment-thread): Threaded discussion primitive embedded inside the feedback detail panel.
- [Animated counter](/arc/animated-counter): Rolling numeric counter powering live vote tally updates.
- [Help center](/arc/help-center): Self-service documentation hub for answering common questions before users file requests.

## Source

- `src/AwA.Arc.Blocks.App/Blocks/Projects/FeedbackBoard.cs`
- NuGet package: `AwAUI.Arc.Blocks.App`
