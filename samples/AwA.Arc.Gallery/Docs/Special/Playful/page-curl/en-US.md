---
title: "Page curl"
summary: "Interactive corner-peeling page curl preview card."
---

<Demo name="PageCurl" />

## When to use

`PageCurl` — Interactive corner-peeling page curl preview card.

- Use when you need interactive corner-peeling page curl preview card.
- **Signature brand interactions**: add tactile glass, dock magnification, physics particles, or kinetic surfaces sparingly to hero flows.
- **High-craft product showcases**: elevate marketing pages, onboarding moments, or interactive explorers without breaking dark/light tokens.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc.Special` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialMotionControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Anatomy and states

`PageCurl` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- A page count with previous and next buttons sits underneath, and keyboard arrows / PageUp / PageDown navigate spreads.
- **ARIA attributes**: `aria-hidden`, `aria-label`, `aria-live`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowLeft` | Moves left, decrements the value, or collapses an expanded item. |
| `ArrowRight` | Moves right, increments the value, or expands a collapsed item. |
| `PageDown` | Moves selection or viewport forward by one page. |
| `PageUp` | Moves selection or viewport backward by one page. |

## Responsive and performance notes

- **Responsive**: Tap the right page to turn forward and the left page to turn back, or drag any corner/edge: the sheet folds along the perpendicular bisector between corner and pointer, showing its unmirrored back face via live CaptureSubtreeSnapshot bitmaps, a cylindrical lit curl, an uncovered-page fold shadow, and a 7-pass downward cast shadow.

## API reference

Public properties and callbacks on `PageCurl`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Hint` | `string?` | `"Drag the corner"` | Hint text shown under the lower outer corner until first interaction. Set to `null` to hide and collapse its area. |
| `Label` | `string` | `"Book"` | Accessible name of the book. |
| `MaxWidth` | `float?` | `null` | Optional maximum book width in px when Width is not set (default `520`). |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Optional per-instance motion level override (defaults to MotionLevel). |
| `PageAspect` | `double` | `0.72` | A single page's width divided by its height (official default `0.72`). |
| `ShowControls` | `bool` | `true` | Whether the page count readout with previous and next buttons shows beneath the book. |
| `Spread` | `int?` | `null` | Controlled spread index (0 is the closed cover, spread `n` shows pages `2n` and `2n + 1`). |
| `Tease` | `bool` | `true` | Whether the cover corner curls once on mount and subtly on hover until the first interaction. |
| `Width` | `float?` | `null` | Optional explicit book width in px (holds two pages side by side). |
| `Items` | `IReadOnlyList<object>?` | `null` | Plain data items rendered into pages via PageTemplate. |
| `Pages` | `IReadOnlyList<PageCurlPage>?` | `null` | Structured booklet pages (backwards-compatible with existing `AwA.Arc.Special.PageCurl` callers). |
| `Back` | `Node?` | `null` | Optional two-page back face (convenience for single-sheet Front/Back usage). |
| `Front` | `Node?` | `null` | Optional two-page front face (convenience for single-sheet Front/Back usage). |
| `HintNode` | `Node?` | `null` | Optional custom hint node replacing the default text + arrow hint. |
| `PageNodes` | `IReadOnlyList<Node>?` | `null` | Alternative list of arbitrary AwAUI page nodes in reading order. |
| `OnReady` | `Action<PageCurl>?` | `null` | Invoked after mount so callers can hold a reference for imperative navigation (NextSpread, PreviousSpread, PlayTease). |
| `OnSpreadChanged` | `Action<int>?` | `null` | Invoked when a page turns to a new spread (by button, key, tap, or completed drag). |
| `PageTemplate` | `Func<object, Node>?` | `null` | Template that builds a page node from each item in Items. |
| `Children` | `NodeList?` | `null` | Arbitrary AwAUI child nodes in reading order. Page 1 is the cover (sits alone on the right). |
| `Class` | `string?` | `null` | Additional CSS classes merged onto the root element. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `Chevron` | `ValueTuple<double, int>` | `not extracted` | Read-only chevron state exposed by the component. |
| `CurrentSpread` | `int` | `not extracted` | Read-only current spread state exposed by the component. |
| `IsDragging` | `bool` | `not extracted` | Read-only is dragging state exposed by the component. |
| `IsHintDismissed` | `bool` | `not extracted` | Read-only is hint dismissed state exposed by the component. |
| `IsTurning` | `bool` | `not extracted` | Read-only is turning state exposed by the component. |
| `PageCount` | `int` | `not extracted` | Read-only page count state exposed by the component. |
| `PageSize` | `Size` | `not extracted` | Read-only page size state exposed by the component. |
| `PeekAmount` | `double` | `not extracted` | Read-only peek amount state exposed by the component. |
| `PeekDirection` | `int` | `not extracted` | Read-only peek direction state exposed by the component. |
| `ShownSpread` | `int` | `not extracted` | Read-only shown spread state exposed by the component. |
| `SpreadCount` | `int` | `not extracted` | Read-only spread count state exposed by the component. |
| `TeaseCount` | `int` | `not extracted` | Number of tease animations started so far. |
| `TurnProgress` | `double` | `not extracted` | Read-only turn progress state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `PageCurlPage` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `—` | Display title shown in the UI. |
| `Subtitle` | `string` | `—` | Text data supplied by the consuming application. |
| `Body` | `string` | `—` | Text data supplied by the consuming application. |
| `Folio` | `string` | `—` | Text data supplied by the consuming application. |

## Related

- [Orbit logos](/arc/orbit-logos): Concentric rotating brand emblem rings with interactive detail card.
- [Prize wheel](/arc/prize-wheel): Spinnable segmented reward wheel with pointer deceleration.
- [Spoiler dust](/arc/spoiler-dust): Particle-masked spoiler reveal clearing on click.
- [Sticker peel](/arc/sticker-peel): Peelable glossy vinyl sticker with curl shadow.
- [Ticket tear](/arc/ticket-tear): Perforated event ticket that tears cleanly along its seam.

## Source

- `src/AwA.Arc.Special.Motion/Playful/PageCurl.cs`
- NuGet package: `AwAUI.Arc.Special`
