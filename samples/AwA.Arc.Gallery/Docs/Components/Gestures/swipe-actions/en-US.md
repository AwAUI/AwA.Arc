---
title: "Swipe actions"
summary: "Coordinated swipeable rows revealing leading and trailing contextual action trays."
---

<Demo name="Inbox" />

## When to use

`SwipeActions` — Coordinated swipeable rows revealing leading and trailing contextual action trays.

- Use when you need coordinated swipeable rows revealing leading and trailing contextual action trays.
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
AwA.Arc.ArcControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Examples

### Rows with their own actions

Individual SwipeActionsRow elements can declare their own leading and trailing actions and override IsFullSwipeEnabled (for example disabling full swipe on a review row so destructive actions require a deliberate tap).

<Demo name="Rows with their own actions" />

### Resting open

Set DefaultOpenSide = SwipeActionSide.Trailing (or call row.Open(SwipeActionSide.Trailing)) to reveal a row's actions immediately at 76 px per action. Tapping outside, pressing Escape, or swiping a sibling row smoothly puts it away.

<Demo name="Resting open" />

## Anatomy and states

Use SwipeActions for short, touch-first triage lists such as mail, notifications, or tasks. Place destructive actions outermost with Tone = Danger, keep at most two actions per side, mark state toggles with KeepsRow = true, and offer an Undo path for removing actions.

`SwipeActions` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- **ARIA attributes**: `aria-expanded`, `aria-haspopup`, `aria-hidden`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` | Moves focus or selection to the next item, row, or step. |
| `ArrowUp` | Moves focus or selection to the previous item, row, or step. |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |

## Responsive and performance notes

- **Responsive**: Use SwipeActions for short, touch-first triage lists such as mail, notifications, or tasks.

## API reference

Public properties and callbacks on `SwipeActions`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `DeferInvokeUntilCollapsed` | `bool` | `false / null` | When true, removing actions wait for the slide-away + 120 ms height collapse + 340 ms fade before invoking callbacks. |
| `Group` | `SwipeActionsGroup?` | `null` | Optional external coordinator synchronizing single-open behavior across rows or lists. |
| `HideWhenEmpty` | `bool` | `false` | Hides the outer surface frame when all rows have been removed. |
| `IsFullSwipeEnabled` | `bool` | `true / null` | Allows a long swipe past max(openWidth + 48 px, 56% width) to commit the outermost action. |
| `Label` | `string` | `"Swipe actions list"` | Accessible name of the list (e.g. "Inbox", "Tasks", "Notifications"). |
| `MoreActionsFormat` | `string` | `"More actions for {0}"` | Format string for the More actions button accessible name; `{0}` is Label. |
| `MoreButtonOpensMenu` | `bool` | `false / null` | When true, clicking the 32 px ellipsis button opens the Arc floating More actions menu (176 px min-width, 6 px gap). |
| `Items` | `IReadOnlyList<SwipeActionsItem>` | `[]` | Data-driven rows coordinated so at most one row stays open at a time. |
| `LeadingActions` | `IReadOnlyList<SwipeAction>` | `[]` | Actions revealed when swiping right (leading edge); index 0 is outermost and commits on full swipe. |
| `TrailingActions` | `IReadOnlyList<SwipeAction>` | `[]` | Actions revealed when swiping left (trailing edge); last index is outermost and commits on full swipe. |
| `ActionInvoked` | `Action<SwipeActionInvokedEventArgs>?` | `null` | Rich event callback raised with action, side, row, and row id. |
| `OnActionInvoked` | `Action<string, SwipeAction>?` | `null` | Invoked when any leading or trailing action is triggered. |
| `Children` | `NodeList?` | `null` | Inline SwipeActionsRow children inheriting the list's SwipeActionsGroup and default actions. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the row container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveGroup` | `SwipeActionsGroup` | `not extracted` | Read-only active group state exposed by the component. |
| `OpenRow` | `SwipeActionsRow?` | `not extracted` | Read-only open row state exposed by the component. |

## Supporting types

### `SwipeAction` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Label` | `string` | `—` | Accessible row label (used in the More actions button's accessible name). |
| `Icon` | `SvgDocument?` | `—` | Structured data supplied by the consuming application. |
| `Tone` | `SwipeActionTone` | `—` | Structured data supplied by the consuming application. |
| `KeepsRowOpen` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `OnInvoke` | `Action?` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `KeepsRow` | `bool` | `—` | When true, the action runs immediately and the row springs back to rest instead of sliding away and collapsing (matches `AwA.Arc.SwipeAction.KeepsRow`). |

### `SwipeActionInvokedEventArgs` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Action` | `SwipeAction` | `—` | Structured data supplied by the consuming application. |
| `Side` | `SwipeActionSide` | `—` | Structured data supplied by the consuming application. |
| `Row` | `SwipeActionsRow` | `—` | Structured data supplied by the consuming application. |
| `RowId` | `string?` | `—` | Optional row identifier used by SwipeActionsGroup and SwipeActions. |

### `SwipeActionSide` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `None` | `0` |  |
| `Leading` | `1` |  |
| `Trailing` | `2` |  |

### `SwipeActionsGroup` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `OpenRow` | `SwipeActionsRow?` | `—` | Structured data supplied by the consuming application. |
| `OpenRowId` | `string?` | `—` | Text data supplied by the consuming application. |
| `AreAllRowsLeaving` | `bool` | `—` | True when at least one row is registered and every registered row is currently leaving. |

### `SwipeActionsItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Label` | `string` | `—` | Accessible row label (used in the More actions button's accessible name). |
| `Content` | `Node` | `—` | Primary row content. |
| `LeadingActions` | `IReadOnlyList<SwipeAction>?` | `—` | Actions revealed when swiping right (leading edge); index 0 is outermost and commits on full swipe. |
| `TrailingActions` | `IReadOnlyList<SwipeAction>?` | `—` | Actions revealed when swiping left (trailing edge); last index is outermost and commits on full swipe. |
| `IsFullSwipeEnabled` | `bool?` | `—` | Per-row full-swipe override; null inherits from the parent SwipeActions. |
| `SeparatorInset` | `double?` | `—` | Optional left inset (px) for the row's bottom hairline separator. |

### `SwipeActionsRow` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `RowId` | `string?` | `—` | Optional row identifier used by SwipeActionsGroup and SwipeActions. |
| `Label` | `string` | `—` | Accessible row label (used in the More actions button's accessible name). |
| `LeadingActions` | `IReadOnlyList<SwipeAction>` | `—` | Actions revealed when swiping right (leading edge); index 0 is outermost and commits on full swipe. |
| `TrailingActions` | `IReadOnlyList<SwipeAction>` | `—` | Actions revealed when swiping left (trailing edge); last index is outermost and commits on full swipe. |
| `OpenSide` | `SwipeActionSide?` | `—` | Controlled currently revealed side. |
| `DefaultOpenSide` | `SwipeActionSide` | `—` | Initial uncontrolled open side. |
| `OpenSideChanged` | `Action<SwipeActionSide>?` | `—` | Invoked when the revealed side changes. |
| `OnActionInvoked` | `Action<SwipeAction>?` | `—` | Invoked when any leading or trailing action is triggered. |
| `ActionInvoked` | `Action<SwipeActionInvokedEventArgs>?` | `—` | Rich event callback raised with action, side, row, and row id. |
| `IsFullSwipeEnabled` | `bool?` | `—` | Per-row full-swipe override; null inherits from the parent SwipeActions. |
| `SeparatorInset` | `double` | `—` | Optional left inset (px) for the row's bottom hairline separator. |
| `ActionExtent` | `double` | `—` | Width of one revealed action at rest (Arc default: 76 px). |
| `ShowMoreButton` | `bool` | `—` | Shows a 32x32 More actions button on the row for keyboard & mouse users (default true). |
| `MoreButtonOpensMenu` | `bool?` | `—` | When true, clicking the More actions button opens the floating Arc More actions dropdown menu (1:1 AwA.Arc); when false (default for backwards compatibility), clicking it toggles the swipe tray open and ArrowDown/ArrowUp opens the menu. Null inherits from parent SwipeActions. |
| `DeferInvokeUntilCollapsed` | `bool?` | `—` | When true, removing actions (KeepsRow == false) defer invoking OnActionInvoked until the slide-away + collapse + fade animation completes (1:1 AwA.Arc). Null inherits from parent SwipeActions. |
| `MoreActionsFormat` | `string?` | `—` | Format string for the More actions button accessible name; `{0}` is Label. |
| `Group` | `SwipeActionsGroup?` | `—` | Optional external group coordinator; automatically inherited when placed inside SwipeActions. |
| `Content` | `Node?` | `—` | Primary row content. |
| `Children` | `NodeList?` | `—` | Alternative child nodes when Content is null. |
| `Class` | `string?` | `—` | Additional Tailwind classes merged onto the row container. |

## Related

- [Hold to confirm](/arc/hold-to-confirm): Press-and-hold destructive trigger with a smooth progress sweep that cancels on early release.
- [Reactions](/arc/reactions): Pill reaction counters that toggle active accent state and update counts interactively.
- [Card stack](/arc/card-stack): Layered swipeable card deck with Pass/Keep stamps, Undo history and Reset.

## Source

- `src/AwA.Arc.Primitives/Gestures/SwipeActions.cs`
- NuGet package: `AwAUI.Arc`
