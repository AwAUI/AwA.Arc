---
title: "Card stack"
summary: "Layered swipeable card deck with Pass/Keep stamps, Undo history and Reset."
---

<Demo name="Shortlist" />

## When to use

`CardStack` turns an ordered list of `CardStackItem` records into an interactive deck reviewed one card at a time. Users can drag or flick the top card left or right, click the action buttons, or press keyboard arrow keys—while cards behind rise, scale, and brighten continuously, Pass/Keep stamp pills reveal proportionally, and `Undo` or `Reset` fly cards back into place.

- **Merchandising and listing approvals**: let catalog reviewers inspect product photos, prices, and suppliers one card at a time with Reject / Undo / Approve controls.
- **Candidate screening in recruiting**: focus reviewers on one applicant summary per card rather than scanning ten dense table rows at once.
- **Workspace onboarding shortlists**: allow admins to Pass or Keep suggested integrations or templates, ending in an `"All cards reviewed"` summary state.
- **Flagged payment or risk triage**: inspect one alert at a time with polite screen-reader announcements (`LastAnnouncement`) and one-step undo before finalizing.

## When not to use

- **Comparing multiple records side by side** or sorting columns: use [Table](/arc/table) or [Data grid](/arc/data-grid).
- **Browsing slides or photos passively** without making binary Keep/Pass decisions: use [Carousel](/arc/carousel).
- **Quick actions on visible list rows** such as archive, pin, or delete: use [Swipe actions](/arc/swipe-actions).
- **Reordering items in a user-owned list**: use [Reorderable list](/arc/reorderable-list).
- **A single boolean preference inside a form**: use [Checkbox](/arc/checkbox) or [Switch](/arc/switch).

## Usage

Install `AwAUI.Arc` and register Arc theme tokens and extras controls once during application startup:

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

<CardStack Label="Destinations"
           LeftLabel="Pass"
           RightLabel="Keep"
           LeftOutcome="skipped"
           RightOutcome="shortlisted"
           Items="@_items"
           OnDecided="@HandleDecided"
           OnDecisionUndone="@HandleUndone"
           OnReset="@HandleReset" />
```

### Programmatic C# usage

```csharp
@using AwA.Arc

CardStackItem[] items =
[
    new("lisbon", "Lisbon", "Portugal · Tiled streets, trams and late dinners.", Badge: "Europe"),
    new("kyoto", "Kyoto", "Japan · Temples, gardens and quiet mornings.", Badge: "Asia"),
    new("oaxaca", "Oaxaca", "Mexico · Markets, mezcal and mountain light.", Badge: "Americas"),
];

new CardStack
{
    Label = "Destinations",
    LeftLabel = "Pass",
    RightLabel = "Keep",
    LeftOutcome = "skipped",
    RightOutcome = "shortlisted",
    Items = items,
    OnDecided = (item, decision) => Console.WriteLine($"{item.Title}: {decision}"),
    OnDecisionUndone = (item, _) => Console.WriteLine($"{item.Title}: restored"),
    OnReset = () => Console.WriteLine("Deck reset"),
};
```

## Examples

### Custom actions & empty state

Tailor `LeftLabel` and `RightLabel` to domain verbs such as `"Not now"` and `"Interview"`, and provide `EmptyContentBuilder` (receiving the stack's `Reset` callback) to wire a custom post-review screen back to the first card.

<Demo name="Custom actions & empty state" />

### Product listing review

Fixed-height product cards using `ItemTemplate` with `"Reject"` / `"Undo"` / `"Approve"` buttons and past-tense `LeftOutcome="rejected"` / `RightOutcome="approved"` announcements.

<Demo name="Product listing review" />

### Compact & narrow responsive deck

`CardStack` measures its own container width: below `416 px` it enters compact mode (`280 px` cards instead of `304 px`), and below `360 px` it enters narrow mode, collapsing the `Undo` button to a `44 px` icon-only control so all three actions fit on one row.

<Demo name="Compact & narrow responsive deck" />

## Anatomy and states

### Anatomy

1. **Stage** (`data-slot="arc-card-stack-stage"`, `role="group"`, `tabindex="0"`): reserves `320 px` max width and `cardHeight + 24 px` height (`328 px` default, `304 px` compact) so the peeking stack behind never shifts layout as cards fly off.
2. **Card slots** (`data-slot="arc-card-stack-card"`): realizes at most 4 stacked cards plus any cards currently flying out; background cards scale down `5%` per depth step, offset `12 px` downward, and carry an adaptive dark shade.
3. **Card face** (`data-slot="arc-card-stack-face"`): renders custom `ItemTemplate(item)`, `item.Content` alone when metadata is omitted, or the built-in `Badge` / `Title` / `Subtitle` / `Content` layout.
4. **Stamp pills** (`arc-card-stack-keep-stamp`, `arc-card-stack-pass-stamp`): `32 px` tall pills in the top corners displaying `RightLabel` (with `Check` icon and OKLCH-mixed success surface) and `LeftLabel` (with `X` icon), fading in smoothly with horizontal drag distance.
5. **Controls row** (`data-slot="arc-card-stack-controls"`): optional `LeftLabel`, `Undo`, and `RightLabel` buttons (`ShowControls="true"`) with `44 px` touch targets and `aria-disabled` state tracking.
6. **Empty state** (`data-slot="arc-card-stack-empty"`): shows `EmptyTitle` (`"All cards reviewed"`) with a `"Start over"` reset button, or custom `EmptyContent` / `EmptyContentBuilder(Reset)`.

### Imperative API and item updates

- Call `Decide(CardDecision)`, `Undo()`, or `Reset()` directly from host toolbars or keyboard shortcuts, and inspect `CurrentIndex`, `CanUndo`, `IsMotionRunning`, and `LastAnnouncement`.
- `CardStack` tracks the `Id` sequence of `Items`: changing item IDs resets the stack cleanly to index `0`.

### Best practices

- Set `LeftOutcome` and `RightOutcome` in past tense (`"skipped"`, `"shortlisted"`, `"rejected"`, `"approved"`) so `LastAnnouncement` and the live region read as clear completed results.
- Keep card face content sized to `320 × 304 px` (`280 px` height in compact columns) so titles and metadata never clip.
- Provide an `EmptyContentBuilder` reset path whenever users should be able to review or adjust their decisions again.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Grabbing the top half of the active card tilts toward the drag while grabbing the bottom half tilts opposite; short releases snap home on `ArcMotionPresets.Morph` preserving release velocity, whereas threshold or fast-flick throws launch off-screen with continuous lift/scale interpolation on underneath cards.
- `Undo()` flies the last card back along its exact saved exit vector, `Reset()` deals cards back deepest-first with staggered delays, and every frame updates imperatively via `SetStyleOverride` with zero per-frame DOM rebuilds.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays velocity-preserving throws, tilts, and spring returns via AwAUI's `UIClock`, **Reduced** crossfades cards in place without spatial travel, and **Off** snaps immediately.

## Accessibility and keyboard

- The focusable stage exposes `role="group"`, `aria-label="{Label}"`, and `aria-roledescription="card stack"`; the active top card exposes `aria-label="{LabelFor(item)}, {idx + 1} of {count}"` while underlying cards mark `aria-hidden="true"`.
- Decisions, undos, and resets update a visually hidden `aria-live="polite"` `aria-atomic="true"` announcer (`data-slot="arc-card-stack-announcer"`).
- Control buttons mirror every gesture with `aria-disabled` instead of removing disabled buttons from the tab order, and the `Undo` button preserves `aria-label="Undo"` even in narrow icon-only mode.

| Key | Action |
| --- | --- |
| `ArrowLeft` / `ArrowRight` | Decides the top card Left (Pass) or Right (Keep) when the stage has focus (ignored with Ctrl/Cmd) |
| `Backspace` / `Z` / `Ctrl+Z` / `Cmd+Z` | Undoes the most recent decision when `CanUndo` is `true` |
| `Tab` / `Shift+Tab` | Moves focus between the card stage and the Left / Undo / Right buttons |
| `Enter` / `Space` | Activates the focused Left, Undo, Right, or Start over button |

## API reference

Public properties, methods, and callbacks on `CardStack`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `CardHeight` | `double?` | `null` (`304`, `280` compact) | Optional explicit card height in logical pixels; stage reserves `+24 px` for peeking cards behind. |
| `EmptyTitle` | `string` | `"All cards reviewed"` | Default heading shown once every card has been decided. |
| `Label` | `string` | `"Cards"` | Accessible group name of the focusable card-stack stage. |
| `LeftLabel` | `string` | `"Pass"` | Label for the left/pass button and drag stamp. |
| `LeftOutcome` | `string?` | `null` | Past-tense outcome word for left decisions in announcements (e.g. `"skipped"`). |
| `RightLabel` | `string` | `"Keep"` | Label for the right/keep button and drag stamp. |
| `RightOutcome` | `string?` | `null` | Past-tense outcome word for right decisions in announcements (e.g. `"shortlisted"`). |
| `ShowControls` | `bool` | `true` | Renders the Left, Undo, and Right button row beneath the stage. |
| `Items` | `IReadOnlyList<CardStackItem>` | `[]` | Ordered deck of cards; changing the `Id` sequence resets the stack cleanly. |
| `EmptyContent` | `Node?` | `null` | Optional custom node replacing the default empty state once every card is decided. |
| `EmptyContentBuilder` | `Func<Action, Node>?` | `null` | Optional factory receiving the stack's `Reset` callback to build custom empty-state content. |
| `ItemTemplate` | `Func<CardStackItem, Node>?` | `null` | Custom card face renderer; falls back to `Title` / `Subtitle` / `Badge` / `Content`. |
| `LabelSelector` | `Func<CardStackItem, string>?` | `null` | Returns the short card name used in accessible labels and live announcements. |
| `OnDecided` | `Action<CardStackItem, CardDecision>?` | `null` | Invoked when a card is decided left or right. |
| `OnDecisionUndone` | `Action<CardStackItem, CardDecision>?` | `null` | Invoked when the last decision is undone. |
| `OnReset` | `Action?` | `null` | Invoked when the stack is reset back to the first card. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `CanUndo` | `bool` | `false` | Read-only property indicating whether at least one decision can be undone. |
| `CurrentIndex` | `int` | `0` | Read-only index of the current top card (equals `Items.Count` when reviewed). |
| `IsMotionRunning` | `bool` | `false` | Read-only flag indicating whether any spring or tween animation is actively ticking. |
| `LastAnnouncement` | `string?` | `null` | Read-only text of the latest polite screen-reader announcement. |

## Supporting types

### `CardDecision` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Left` | `0` | Rejects or skips the top card (matches `LeftLabel`, default `"Pass"`). |
| `Right` | `1` | Keeps or approves the top card (matches `RightLabel`, default `"Keep"`). |

### `CardStackItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable card identifier used for keying and detecting deck resets. |
| `Title` | `string` | `—` | Primary heading rendered on the default card face. |
| `Subtitle` | `string?` | `null` | Optional secondary description line rendered below `Title`. |
| `Badge` | `string?` | `null` | Optional pill badge rendered at the top of the default card face. |
| `Content` | `Node?` | `null` | Optional custom node rendered inside the card face. |

## Related

- [Swipe actions](/arc/swipe-actions): Coordinated swipeable rows revealing leading and trailing contextual action trays.
- [Hold to confirm](/arc/hold-to-confirm): Press-and-hold destructive trigger with a smooth progress sweep that cancels on early release.
- [Reactions](/arc/reactions): Pill reaction counters that toggle active accent state and update counts interactively.
- [Carousel](/arc/carousel): Browse slides or media galleries sequentially without Pass/Keep decisions.
- [Table](/arc/table): Compare and sort many records side by side across aligned columns.

## Source

- `src/AwA.Arc.Extras/Media/CardStack.cs`
- NuGet package: `AwAUI.Arc`
