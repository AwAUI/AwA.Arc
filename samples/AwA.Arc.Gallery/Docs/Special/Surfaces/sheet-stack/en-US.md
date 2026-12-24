---
title: "Sheet stack"
summary: "Layered depth-scaled stacked modal sheets."
---

<Demo name="SheetStack" />

## When to use

`SheetStack` — Layered depth-scaled stacked modal sheets.

- Use when you need layered depth-scaled stacked modal sheets.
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

`SheetStack` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Interaction states

- **Open / Closed** (`Open` / `DefaultOpen`): supports both controlled and uncontrolled disclosure lifecycles.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- **Semantic roles**: `dialog`.
- **ARIA attributes**: `aria-disabled`, `aria-hidden`, `aria-label`, `aria-modal`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |
| `Tab` / `Shift+Tab` | Moves keyboard focus forward or backward through focusable controls. |

## Responsive and performance notes

- **Responsive**: Below Breakpoint levels are bottom sheets with a grabber that can be dragged or flicked down to close with iOS rubber-band overshoot; at or above it they become 440 px centered dialogs.

## API reference

Public properties and callbacks on `SheetStack`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Breakpoint` | `double` | `640` | Width at or above which Auto presents centered dialogs (default 640 px). |
| `CornerRadius` | `double?` | `null` | Optional container corner radius in pixels (defaults to RadiusSurface). |
| `IsContained` | `bool` | `false` | When true, the sheets and scrim cover only this control (clipped to its corner radius); when false (default when Content is supplied), they cover the whole window via Portal. |
| `Labels` | `SheetStackLabels` | `SheetStackLabels` | Label and localization strings consumed by the component. |
| `MinHeight` | `double?` | `null` | Optional minimum height for the container stage. |
| `Mode` | `SheetStackMode` | `SheetStackMode.Auto` | Sheets, dialogs, or width-responsive (Auto, default). |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Optional per-instance motion level override (defaults to MotionLevel). |
| `DefaultStack` | `IReadOnlyList<string>?` | `null` | Initial open sheet ids for uncontrolled mode. |
| `Sheets` | `IReadOnlyList<SheetStackSheet>?` | `null` | The declared levels the stack can open, bottom to top in any order; each needs a unique Id. |
| `Stack` | `IReadOnlyList<string>?` | `null` | Controlled open sheet ids, bottom first. When null, the stack manages its own open list. |
| `Content` | `Node?` | `null` | Page content displayed underneath the modal sheet layer. |
| `OnReady` | `Action<SheetStack>?` | `null` | Invoked when the component mounts so callers can hold a reference to call Push/Pop/PopTo/Close. |
| `OnStackChanged` | `Action<IReadOnlyList<string>>?` | `null` | Legacy callback invoked whenever the open stack changes. |
| `Pushing` | `Action<SheetStackPushingEventArgs>?` | `null` | Cancelable event invoked before pushing a sheet id; set Cancel to keep it closed. |
| `StackChanged` | `Action<SheetStackChangedEventArgs>?` | `null` | Rich event invoked whenever the open stack changes, including old stack, new stack, and change reason. |
| `Children` | `NodeList?` | `null` | Optional child nodes displayed underneath the modal sheet layer when Content is null. |
| `Class` | `string?` | `null` | Additional CSS classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActualMode` | `SheetStackMode` | `not extracted` | Read-only actual mode state exposed by the component. |
| `CurrentStack` | `IReadOnlyList<string>` | `not extracted` | Read-only current stack state exposed by the component. |
| `IsDragging` | `bool` | `not extracted` | Read-only is dragging state exposed by the component. |
| `IsOpen` | `bool` | `not extracted` | Read-only is open state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `SheetStackChangeReason` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Push` | `0` | A sheet was pushed (a trigger or Push). |
| `Back` | `1` | The top sheet's back button. |
| `Close` | `2` | The close button while one sheet is open. |
| `CloseAll` | `3` | The close button while more than one sheet is open: it closes them all. |
| `Escape` | `4` | The Escape key closed the top sheet. |
| `ScrimPress` | `5` | A press on the scrim (or on the edge of a sheet below) closed the top sheet. |
| `Drag` | `6` | The top sheet was dragged or flicked down. |
| `Programmatic` | `7` | Pop, PopTo, Close, Clear, or a new Stack value. |

### `SheetStackChangedEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `OldStack` | `IReadOnlyList<string>` | `—` | The open sheet ids before the change, bottom first. |
| `NewStack` | `IReadOnlyList<string>` | `—` | The open sheet ids after the change, bottom first. |
| `Reason` | `SheetStackChangeReason` | `—` | What caused the change. |

### `SheetStackContext` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `SheetId` | `string` | `—` | Id of the sheet currently being built. |
| `Depth` | `int` | `—` | Depth below the top sheet (0 for the top sheet). |
| `IsTop` | `bool` | `—` | True when this sheet is at the top of the stack. |
| `ActualMode` | `SheetStackMode` | `—` | Current presentation mode (Sheet or Dialog). |

### `SheetStackLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Close` | `string` | `—` | The close button while one sheet is open. |
| `CloseAll` | `string` | `—` | The close button while more than one sheet is open: it closes them all. |
| `BackName` | `Func<string, string>` | `—` | The back button's accessible name from the label it shows (the sheet below's BackLabel or title). The default is the label itself, so the button reads exactly what it says. |

### `SheetStackMode` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Auto` | `0` | Bottom sheets while the layer is narrower than Breakpoint, centered dialogs at or above it. |
| `Dialog` | `1` | Always centered dialogs, 440 wide. |
| `Sheet` | `2` | Always bottom sheets: anchored to the bottom edge, at most 560 wide, with a grabber. |

### `SheetStackPushingEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | The id of the sheet about to open. |
| `Trigger` | `object?` | `—` | The trigger element that asked for it, or null for programmatic Push. |

### `SheetStackSheet` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | The id of the sheet about to open. |
| `Title` | `string` | `—` | Display title shown in the UI. |
| `Subtitle` | `string` | `—` | Text data supplied by the consuming application. |
| `NextSheetId` | `string?` | `—` | Text data supplied by the consuming application. |
| `NextActionLabel` | `string?` | `—` | Text data supplied by the consuming application. |
| `Description` | `string?` | `—` | Optional centered line under the header that describes the panel (accessible help text). |
| `BackLabel` | `string?` | `—` | What the back button of a level opened from this one shows; null shows this level's Title. |
| `IsDismissible` | `bool` | `—` | Whether dragging or flicking the panel down closes it (default true). When false, the panel still follows a drag with rubber-band resistance and springs back; back/close buttons, Escape, and scrim still close it. |
| `Content` | `Node?` | `—` | Static body content rendered inside the scrolling body area. |
| `ContentBuilder` | `Func<SheetStackContext, Node>?` | `—` | Dynamic body builder receiving SheetStackContext. |
| `Footer` | `Node?` | `—` | Static footer content pinned under the scrolling body, right-aligned. |
| `FooterBuilder` | `Func<SheetStackContext, Node>?` | `—` | Dynamic footer builder receiving SheetStackContext. |

## Related

- [Holo card](/arc/holo-card): Pointer-tilting 5:7 rainbow holographic foil collector pass with parallax glitter.
- [Card mirror form](/arc/card-mirror-form): Payment form mirroring live onto a realistic card that flips to show the CVV on focus, with animated brand detection.
- [Card to article](/arc/card-to-article): Summary card expanding smoothly into a full editorial article.
- [Control center](/arc/control-center): Compact quick-settings tile grid inspired by OS control centers.
- [Link unfurl](/arc/link-unfurl): Rich URL preview unfurl card with metadata and favicon.

## Source

- `src/AwA.Arc.Special.Surfaces/Surfaces/SheetStack.cs`
- NuGet package: `AwAUI.Arc.Special`
