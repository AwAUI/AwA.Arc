---
title: "Feature voting"
summary: "A compact card for voting on a short list of proposed features: picking one rolls its count and glides the share bars, and sending the vote turns the card into a thank-you with the results."
---

<Demo name="Feature voting" />

## When to use

`FeatureVoting` is a compact single-choice poll card (`max-w-lg`) for gathering quick community prioritization on three to six proposed features. Selecting any `ProposalOption` immediately adds `+1` to that option's `AnimatedCounter` vote tally, recalculates all share percentages, and highlights its share bar in accent color. Clicking `"Submit vote"` transitions the header and footer into a recorded confirmation state (`"Thanks for voting!"`, `"Your vote has been recorded."`) while keeping the live tally visible and offering a `"Change vote"` action to revise the pick.

- **Changelog and release-note polls**: ask signed-in users which upcoming capability should ship next at the end of release notes.
- **In-app roadmap prioritization**: embed a focused 3–5 item poll in settings pages, sidebars, or onboarding checklists without building a full portal.
- **Community preference checks**: collect quick directional signal with immediate visual share feedback.

## When not to use

- **Open-ended feature requests with comments and status tags**: use [Feedback board](/arc/feedback-board) when users need to submit new ideas, filter statuses, or discuss proposals.
- **Satisfaction scores or star ratings**: use [Rating](/arc/rating) or [Slider](/arc/slider) for numeric ratings.
- **Tamper-resistant public polls**: the card manages interactive client selection and display; persistent deduplication and counting belong on your backend.

## Usage

Install `AwAUI.Arc.Blocks.App` and register Arc theme tokens and app block controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Blocks.App
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksAppControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui`

```xml
@using AwA.Arc.Blocks

<FeatureVoting PollTitle="What should we ship next?"
               PollSubtitle="Cast your vote to help prioritize Q3 engineering work." />
```

### C#

```csharp
using AwA.Arc.Blocks;

var voting = new FeatureVoting
{
    PollTitle = "Q4 developer tooling poll",
    PollSubtitle = "Pick one workflow improvement to prioritize next.",
    Options =
    [
        new("offline", "Offline sync & conflict resolver", "Keep editing while disconnected with automatic CRDT merges", 148),
        new("debugger", "Visual workflow debugger", "Step through webhook and agent runs frame by frame", 112),
        new("rbac", "Custom role templates", "Save and share RBAC presets across workspaces", 74),
    ],
};
```

### Anatomy and states

1. **Header bar**: Displays `ArcIcons.ThumbsUp`, `PollTitle` (or `"Thanks for voting!"` once submitted), `PollSubtitle` (or `"Live community tally (N votes)"`), and a total votes `Badge` switching from `BadgeVariant.Secondary` to `BadgeVariant.Success` upon submission.
2. **Proposal option rows**: Each `ProposalOption` renders as a full-width `<button type="button">` with `aria-pressed="true"|"false"`, showing `Title`, `Subtitle`, an `AnimatedCounter` for `BaseVotes + (selected ? 1 : 0)`, the rounded share percentage `(pct%)`, and a horizontal share `ProgressBar` (`bg-accent` when selected, `bg-foreground/30` otherwise). Clicking options is locked once submitted until `"Change vote"` is clicked.
3. **Footer action bar**: Shows `"Select an option above"` and a primary `"Submit vote"` button (disabled when no option is selected) before submission, transitioning to `"Your vote has been recorded."` and a ghost `"Change vote"` button afterward.
4. **Announcer**: Includes a `BlockAnnouncer` (`role="status"`, `aria-live="polite"`) emitting `"Vote submitted"` when submitted.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-success`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`

## Motion

- Selecting an option animates its `AnimatedCounter` vote tally in `tabular-nums` while `BlockParts.ProgressBar` updates the proportional share bars across all rows.
- Row borders and action buttons follow `ArcThemeManager.MotionLevel` (**Full**, **Reduced**, or **Off**).

## Accessibility and keyboard

- **Toggle state (`aria-pressed`)**: Every option button sets `type="button"` and `aria-pressed="true"` or `"false"`, clearly exposing the active selection to assistive technologies.
- **Submission feedback**: Submitting writes `"Vote submitted"` to `BlockAnnouncer` (`role="status"`, `aria-live="polite"`), while visual header/footer copy and the `BadgeVariant.Success` badge reinforce confirmation without relying on color alone.
- **Keyboard flow**: `Tab` / `Shift+Tab` moves through each proposal option button and the footer action button (`"Submit vote"` or `"Change vote"`); `Enter` or `Space` selects an option or activates the focused button.

## Responsive behavior

- Constrained to `max-w-lg w-full` (`512px` max width) so it fits naturally inside cards, modals, changelogs, or narrow side columns, while option titles and subtitles wrap cleanly beside the `shrink-0` vote readout.

## API reference

Public properties on `FeatureVoting` (inherits `AwAUI.UI.Component`):

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `PollTitle` | `string` | `"What should we ship next?"` | Primary poll question displayed in the header bar before submission. |
| `PollSubtitle` | `string` | `"Cast your vote to help prioritize Q3 engineering work."` | Explanatory subtitle displayed beneath `PollTitle`. |
| `Options` | `IReadOnlyList<ProposalOption>` | `DefaultOptions (4)` | List of selectable feature proposals rendered inside the poll card. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `FeatureVoting.ProposalOption` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique identifier tracking the selected proposal option. |
| `Title` | `string` | `—` | Primary feature name displayed at the top-left of the option row. |
| `Subtitle` | `string` | `—` | One-line summary describing the proposed feature's value. |
| `BaseVotes` | `int` | `—` | Baseline vote count before adding `+1` when the user selects this option. |

## Related

- [Feedback board](/arc/feedback-board): Full multi-status feature request board with sorting and submission workflow.
- [Reactions](/arc/reactions): Lightweight emoji/reaction counter row beneath posts or changelogs.
- [Activity feed](/arc/activity-feed): Day-grouped workspace activity stream with category and actor filters.
- [Support widget](/arc/support-widget): Floating help launcher with article search, live chat, and ticket history.

## Source

- `src/AwA.Arc.Blocks.App/Blocks/Support/FeatureVoting.cs`
- NuGet package: `AwAUI.Arc.Blocks.App`
