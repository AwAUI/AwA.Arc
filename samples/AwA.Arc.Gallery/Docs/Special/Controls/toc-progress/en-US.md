---
title: "ToC progress"
summary: "Scroll-linked reading progress table-of-contents rail."
---

<Demo name="TocProgress" />

## When to use

`TocProgress` — Scroll-linked reading progress table-of-contents rail.

- Use when you need scroll-linked reading progress table-of-contents rail.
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
AwA.Arc.Special.ArcSpecialSurfacesControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Anatomy and states

`TocProgress` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Choosing a heading glides the article there while the line traces every section.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- **ARIA attributes**: `aria-controls`, `aria-current`, `aria-expanded`, `aria-haspopup`, `aria-hidden`, `aria-label`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` | Moves focus or selection to the next item, row, or step. |
| `ArrowUp` | Moves focus or selection to the previous item, row, or step. |
| `End` | Jumps to the last item, maximum value, or end of the view. |
| `Enter` | Activates the focused control or confirms the current selection. |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |
| `Home` | Jumps to the first item, minimum value, or start of the view. |

## API reference

Public properties and callbacks on `TocProgress`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `ActivationRatio` | `double` | `0.25` | Where the reading line sits as a fraction of viewport height from the top (0..1); used when ReadingOffset is NaN. |
| `ActiveIndex` | `int?` | `null` | Optional controlled active section index (standalone mode when Target is not set). |
| `DisplayMode` | `TocProgressDisplayMode` | `TocProgressDisplayMode.Auto` | Presentation mode: Auto, List/Sidebar, or Compact. |
| `Labels` | `TocProgressLabels` | `TocProgressLabels` | Label and localization strings consumed by the component. |
| `Progress` | `double?` | `null` | Optional controlled overall progress 0..1 (standalone mode when Target is not set). |
| `ReadingOffset` | `double` | `NaN` | Where the reading line sits in pixels below the viewport top (NaN uses ActivationRatio). |
| `ReadingTime` | `double` | `NaN` | Reading time of the whole article in minutes. NaN estimates from article words at 230 wpm (or 5 min standalone). |
| `ScrollMargin` | `double` | `16` | Room left above a heading when jumping to it while ReadingOffset is NaN (default 16px). |
| `ShowsPercent` | `bool` | `true` | Whether the percentage read shows beside the title when ShowsTimeLeft is false. |
| `ShowsTimeLeft` | `bool` | `true` | Whether the rolling minutes-left readout shows beside the title (ending on Finished with a check). |
| `Target` | `ScrollController?` | `null` | Optional Ref{T} to the heading element inside a scrolled article. |
| `Title` | `string` | `"On this page"` | The heading over the list, and the navigation landmark's accessible name. |
| `Entries` | `IReadOnlyList<TocProgressEntry>?` | `null` | Explicit sections in article order. Leave null/empty to auto-collect headings marked with Heading{T} inside Target. |
| `OnActiveChanged` | `Action<int, TocProgressEntry>?` | `null` | Backwards-compatible active section change callback. |
| `OnActiveIndexChanged` | `Action<TocProgressActiveChangedArgs>?` | `null` | Full active section change callback including old index and nullable entry (mirrors `AwA.Arc.TocProgress.ActiveChanged`). |
| `OnReady` | `Action<TocProgress>?` | `null` | Called once mounted so callers/tests can invoke ScrollTo, Refresh, or inspect state. |
| `Class` | `string?` | `null` | Additional CSS classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `CurrentActiveIndex` | `int` | `not extracted` | Read-only current active index state exposed by the component. |
| `CurrentProgress` | `double` | `not extracted` | Read-only current progress state exposed by the component. |
| `CurrentReading` | `double` | `not extracted` | Read-only current reading state exposed by the component. |
| `DisplayedHeaderText` | `string` | `not extracted` | Read-only displayed header text state exposed by the component. |
| `IsCompact` | `bool` | `not extracted` | Read-only is compact state exposed by the component. |
| `IsFinished` | `bool` | `not extracted` | Read-only is finished state exposed by the component. |
| `IsPopupOpen` | `bool` | `not extracted` | Read-only is popup open state exposed by the component. |
| `LineLength` | `double` | `not extracted` | Read-only line length state exposed by the component. |
| `MarkerDistance` | `double` | `not extracted` | Read-only marker distance state exposed by the component. |
| `MarkerPoint` | `Point` | `not extracted` | Read-only marker point state exposed by the component. |
| `Sections` | `IReadOnlyList<TocProgressEntry>` | `not extracted` | Read-only sections state exposed by the component. |
| `TotalMinutes` | `double` | `not extracted` | Effective total reading time in minutes (ReadingTime or article word-count estimate). |

## Supporting types

### `TocProgressActiveChangedArgs` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `OldIndex` | `int` | `—` | Numeric value supplied by the consuming application. |
| `NewIndex` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Entry` | `TocProgressEntry?` | `—` | Structured data supplied by the consuming application. |

### `TocProgressDisplayMode` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Auto` | `0` | The full list in wide viewports, the compact pill button in narrow ones (below 640px). |
| `List` | `1` | Always the full list with its stepped S-bend rail. |
| `Compact` | `2` | Always one compact pill button with a 20px progress ring and the current section; opens the list in a popup. |
| `Sidebar` | `1` | Backwards-compatible alias for List. |

### `TocProgressEntry` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Title` | `string` | `—` | The heading over the list, and the navigation landmark's accessible name. |
| `Level` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Position` | `double` | `—` | Numeric value supplied by the consuming application. |
| `Target` | `Ref<Element>?` | `—` | Optional Ref{T} to the heading element inside a scrolled article. |
| `TargetId` | `string?` | `—` | Optional DOM `id` of the heading element inside a scrolled article. |
| `ClampedLevel` | `int` | `—` | Numeric value supplied by the consuming application. |

### `TocProgressLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `—` | The heading over the list, and the navigation landmark's accessible name. |
| `Percent` | `Func<int, string>` | `—` | The percentage beside the heading when ShowsTimeLeft is false. |
| `Current` | `string` | `—` | Announced for the active section row. |
| `Read` | `string` | `—` | Announced for already-read section rows. |
| `CompactName` | `Func<string, int, string>` | `—` | Compact button accessible name: "Contents, Setup, 42% read". |
| `CompactIdle` | `string` | `—` | Compact button label before the first section is reached. |
| `TimeLeft` | `Func<int, string>` | `—` | Time left beside the heading from whole minutes left: "4 min left". |
| `Finished` | `string` | `—` | Shown with a green checkmark beside the heading once the whole article is read. |

## Related

- [Undo toast](/arc/undo-toast): Actionable countdown undo toast bar with vector ring sweep.
- [Confirm popover](/arc/confirm-popover): Compact anchored destructive confirmation popover.
- [Window range](/arc/window-range): Sliding time-window range selector with live area chart.

## Source

- `src/AwA.Arc.Special.Surfaces/Navigation/TocProgress.cs`
- NuGet package: `AwAUI.Arc.Special`
