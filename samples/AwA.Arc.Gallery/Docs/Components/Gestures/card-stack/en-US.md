---
title: "Card stack"
summary: "Layered swipeable card deck with Pass/Keep stamps, Undo history and Reset."
---

<Demo name="Shortlist" />

## When to use

`CardStack` — Layered swipeable card deck with Pass/Keep stamps, Undo history and Reset.

- Use when you need layered swipeable card deck with Pass/Keep stamps, Undo history and Reset.
- **High-stakes confirmations**: prevent accidental destructive taps by requiring deliberate gesture intent.
- **Touch-friendly triage**: expose contextual row or card actions on narrow viewports without crowding every surface with buttons.
- **Interactive feedback rows**: let users react, dismiss, or advance through items fluidly with direct manipulation.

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

## Examples

### Custom actions & empty state

Tailor LeftLabel and RightLabel to domain verbs such as "Not now" and "Interview", and provide EmptyContentBuilder to wire a custom post-review screen back to Reset.

<Demo name="Custom actions & empty state" />

### Product listing review

Official merchandising approval layout: fixed-height product cards with Reject / Undo / Approve controls and past-tense announcements.

<Demo name="Product listing review" />

### Compact & narrow responsive deck

CardStack adapts to its own column width: below 416px cards shorten to 280px, and below 360px the Undo button collapses to an icon-only control so all three actions stay on one row.

<Demo name="Compact & narrow responsive deck" />

## Anatomy and states

Use CardStack for focused one-by-one triage where each item deserves deliberate attention—shortlisting destinations, screening candidates, or approving product listings. Pair clear action verbs (Reject / Approve) with past-tense outcomes so screen-reader announcements read naturally.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- The top card tilts from its grab point (top half follows drag, bottom half opposes), shows Pass/Keep stamp pills scaling smoothly with drag distance, lifts cards behind as it moves away, projects velocity-preserving fly-off throws vs snappy Morph spring snap-backs, flies undone cards back from their exact exit vector, deals Reset cards back deepest-first, and animates every frame imperatively via SetStyleOverride with zero per-frame DOM rebuilds.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- Use CardStack for focused one-by-one triage where each item deserves deliberate attention—shortlisting destinations, screening candidates, or approving product listings.
- **ARIA attributes**: `aria-atomic`, `aria-disabled`, `aria-hidden`, `aria-label`, `aria-live`, `aria-roledescription`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowLeft` | Moves left, decrements the value, or collapses an expanded item. |
| `ArrowRight` | Moves right, increments the value, or expands a collapsed item. |
| `Backspace` | Deletes the preceding character, token, or chip. |

## API reference

Public properties and callbacks on `CardStack`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `CardHeight` | `double?` | `304 (280 compact)` | Optional explicit card height in logical pixels; stage reserves +24px for peeking cards behind. |
| `EmptyTitle` | `string` | `"All cards reviewed"` | Default heading shown once every card has been decided. |
| `Label` | `string` | `"Cards"` | Accessible group name of the focusable card-stack stage. |
| `LeftLabel` | `string` | `"Pass"` | Label for the left/pass button and drag stamp (default "Pass"). |
| `LeftOutcome` | `string?` | `null` | Past tense of the left action for announcements (e.g. "skipped"). |
| `RightLabel` | `string` | `"Keep"` | Label for the right/keep button and drag stamp (default "Keep"). |
| `RightOutcome` | `string?` | `null` | Past tense of the right action for announcements (e.g. "shortlisted"). |
| `ShowControls` | `bool` | `true` | Renders the Neutral Left, Quiet Undo, and Primary Right button row beneath the stage. |
| `Items` | `IReadOnlyList<CardStackItem>` | `[]` | Ordered deck of cards. Changing the item ID sequence restarts the stack cleanly. |
| `EmptyContent` | `Node?` | `null` | Optional custom node replacing the default empty state once every card is decided. |
| `EmptyContentBuilder` | `Func<Action, Node>?` | `null` | Optional factory receiving the stack's Reset callback to build custom empty-state content. |
| `ItemTemplate` | `Func<CardStackItem, Node>?` | `null` | Custom card face renderer filling the 320×304 card surface; falls back to Title/Subtitle/Badge/Content. |
| `LabelSelector` | `Func<CardStackItem, string>?` | `null` | Returns the short card name for accessible labels and announcements. |
| `OnDecided` | `Action<CardStackItem, CardDecision>?` | `null` | Invoked when a card is decided left or right. |
| `OnDecisionUndone` | `Action<CardStackItem, CardDecision>?` | `null` | Invoked when the last decision is undone. |
| `OnReset` | `Action?` | `null` | Invoked when the stack is reset back to the first card. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `CanUndo` | `bool` | `not extracted` | Read-only can undo state exposed by the component. |
| `CurrentIndex` | `int` | `not extracted` | Read-only current index state exposed by the component. |
| `IsMotionRunning` | `bool` | `not extracted` | Read-only is motion running state exposed by the component. |
| `LastAnnouncement` | `string?` | `not extracted` | Read-only last announcement state exposed by the component. |

## Supporting types

### `CardDecision` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Left` | `0` |  |
| `Right` | `1` |  |

### `CardStackItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Title` | `string` | `—` | Display title shown in the UI. |
| `Subtitle` | `string?` | `—` | Text data supplied by the consuming application. |
| `Badge` | `string?` | `—` | Text data supplied by the consuming application. |
| `Content` | `Node?` | `—` | Structured data supplied by the consuming application. |

## Related

- [Hold to confirm](/arc/hold-to-confirm): Press-and-hold destructive trigger with a smooth progress sweep that cancels on early release.
- [Reactions](/arc/reactions): Pill reaction counters that toggle active accent state and update counts interactively.
- [Swipe actions](/arc/swipe-actions): Coordinated swipeable rows revealing leading and trailing contextual action trays.

## Source

- `src/AwA.Arc.Extras/Media/CardStack.cs`
- NuGet package: `AwAUI.Arc`
